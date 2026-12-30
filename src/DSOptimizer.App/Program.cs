using System;
using System.IO;
using System.Linq;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using DSOptimizer.App.Gui;
using DSOptimizer.App.ViewModels;
using DSOptimizer.App.Views;
using DSOptimizer.Catalog;
using DSOptimizer.Core;
using DSOptimizer.Core.Abstractions;
using DSOptimizer.Core.Apps;
using DSOptimizer.Core.Autostart;
using DSOptimizer.Core.Catalog;
using DSOptimizer.Core.Cli;
using DSOptimizer.Core.Gui;
using DSOptimizer.Core.Hardware;
using DSOptimizer.Core.Install;
using DSOptimizer.Core.Localization;
using DSOptimizer.Core.Prep;
using DSOptimizer.Core.Settings;
using DSOptimizer.Core.Updates;
using DSOptimizer.Windows;
using DSOptimizer.Windows.Apps;
using DSOptimizer.Windows.Autostart;
using DSOptimizer.Windows.Hardware;
using DSOptimizer.Windows.Prep;

namespace DSOptimizer.App;

internal static class Program
{
    private const string Component = "Gui";
    private static int _windowErrorShown;
    private static readonly WindowExceptionGate WindowGate = new();

    [STAThread]
    public static int Main(string[] args)
    {
        var relaunched = SingleInstanceGuard.IsRelaunch(args);
        if (args.Length > 0 && !relaunched)
        {
            // Domyślny język procesu = język CLI: wątki bez przepływu AsyncLocal (np. odczyt potoku) nie widzą L.Use z CliHost.Run.
            L.SetDefault(CliHost.ResolveLanguage(args, SecureRoot.ProgramData));
            // Polecenia zmieniające system biorą mutex programu na wątku Main (host jest synchroniczny); tylko do odczytu jedynie
            // otwierają jego nazwę (bez czekania), żeby instalator i deinstalator widziały trwające polecenie.
            return CliHost.Run(
                args, SecureRoot.ProgramData, FileLog.DefaultMirrorDirectory,
                () => SingleInstanceGuard.TryEnter(SingleInstanceGuard.ProgramMutexName, SingleInstanceGuard.StartWait),
                () => SingleInstanceGuard.OpenPresence(SingleInstanceGuard.ProgramMutexName));
        }

        // Komunikaty sprzed okna wyboru (katalog, korzeń, journal, ustawienia) w zapisanym języku, a bez niego w języku systemu.
        // PeekLanguage tylko czyta (nie tworzy korzenia, nie rzuca); ostateczny język (zapisany albo wybrany) ustawia się niżej.
        var detected = LanguageDetector.DetectCurrent();
        L.SetDefault(new JsonFileSettingsStore(SecureRoot.ProgramData, new SystemClock()).PeekLanguage() ?? detected);

        // Jedna kopia okna (instalowana i przenośna dzielą dane). Mutex przed AppComposition.Create: druga kopia nie tworzy katalogu,
        // nie zabezpiecza korzenia i nie pisze do logu. Po --relaunched (zmiana języka) czeka do 30 s, aż stara instancja go zwolni.
        // using var obejmuje cały app.Run na tym samym wątku STA: uchwyt nie ma finalizatora, a zwolnienie musi iść z wątku właściciela.
        using var instance = SingleInstanceGuard.TryEnter(
            SingleInstanceGuard.ProgramMutexName,
            relaunched ? SingleInstanceGuard.RelaunchWait : SingleInstanceGuard.StartWait);
        if (instance is null)
        {
            MessageBox.Show(StartupText.AlreadyRunning, "DSOptimizer", MessageBoxButton.OK, MessageBoxImage.Information);
            return (int)CliExitCode.OperationFailed;
        }

        var sink = new UiLogSink(Dispatcher.CurrentDispatcher, new SystemClock());
        // Katalog wczytany po polsku (polski tekst = klucz tłumaczenia); teksty pozycji tłumaczy dopiero CatalogTranslation.Translate
        // przy tworzeniu GuiSession, po ostatecznym wyborze języka (okno wyboru może zmienić język ustawiony wyżej).
        var catalog = CliCatalog.Load(null, path => File.ReadAllText(path, Encoding.UTF8), BuiltInCatalog.Sources);
        if (catalog.Catalog is null)
        {
            MessageBox.Show(StartupText.CatalogInvalid(catalog.Errors), "DSOptimizer", MessageBoxButton.OK, MessageBoxImage.Error);
            return (int)CliExitCode.CatalogError;
        }

        AppComposition composition;
        try
        {
            composition = AppComposition.Create(SecureRoot.ProgramData, FileLog.DefaultMirrorDirectory, sink);
        }
        catch (Exception ex)
        {
            MessageBox.Show(StartupText.WorkingFolderFailed(ex.Message), "DSOptimizer", MessageBoxButton.OK, MessageBoxImage.Error);
            return (int)CliExitCode.InternalError;
        }

        var log = composition.Log;
        AppDomain.CurrentDomain.UnhandledException += (_, e) => OnFatalException(log, e.ExceptionObject as Exception, e.IsTerminating);

        if (composition.StartupWarnings.Count > 0)
        {
            MessageBox.Show(string.Join(Environment.NewLine + Environment.NewLine, composition.StartupWarnings), StartupText.WarningTitle, MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        // Ustawienia po AppComposition.Create (korzeń już zabezpieczony). Load z założenia nie rzuca, ale niespodziewany wyjątek też daje domyślne; ostrzeżenie tylko do dziennika.
        var settingsStore = new JsonFileSettingsStore(SecureRoot.ProgramData, composition.Services.Clock);
        SettingsLoadResult settings;
        try
        {
            settings = settingsStore.Load();
        }
        catch (Exception ex)
        {
            settings = new SettingsLoadResult(AppSettings.Default, StartupText.SettingsReadFailed(ex.Message));
        }

        if (settings.Warning is { } settingsWarning)
        {
            log.Warn(L.T("Ustawienia"), settingsWarning);
        }

        var app = new App();
        app.DispatcherUnhandledException += (_, e) =>
        {
            OnWindowException(composition, sink, e.Exception);
            e.Handled = true;
        };
        app.InitializeComponent();
        var theme = new ThemeController(log);
        theme.ApplyAtStartup(settings.Settings.Theme);
        // Język: zapisany = bez pytania; brak = okno wyboru (motyw już zastosowany), zamknięte bez wyboru = język wykryty.
        var language = StartupLanguage.Choose(settings.Settings, detected, proposed => AskLanguage(log, proposed), settingsStore);
        L.SetDefault(language.Language);
        if (language.Warning is { } languageWarning)
        {
            log.Warn(L.T("Ustawienia"), languageWarning);
        }

        if (L.LoadWarning is { } translationsWarning)
        {
            log.Warn(L.T("Ustawienia"), translationsWarning);
        }

        // Teksty stylów jako zasoby dynamiczne: Themes/*.xaml nie mają tłumaczeń, bo powstają przed wyborem języka.
        ThemeTexts.Apply(app.Resources);

        // Od tego miejsca wszystko, co liczy teksty przy tworzeniu (nazwy kategorii w GuiSession, sesje stron „Aplikacje”
        // i „Instalacja” z komunikatami listy), powstaje już w ostatecznym języku.
        var protection = new SystemProtectionReader();
        var session = new GuiSession(CatalogTranslation.Translate(catalog.Catalog), composition.Services, protection) { CreateRestorePoint = settings.Settings.CreateRestorePoint };
        var accountNames = new CachedAccountNames(new WindowsAccountNames());
        AppsSession apps;
        try
        {
            apps = CreateApps(composition, session, protection, accountNames);
        }
        catch (AppsCatalogException ex)
        {
            MessageBox.Show(StartupText.AppsListInvalid(ex.Message), "DSOptimizer", MessageBoxButton.OK, MessageBoxImage.Error);
            return (int)CliExitCode.CatalogError;
        }

        AutostartSession autostart;
        try
        {
            autostart = CreateAutostart(composition, session);
        }
        catch (AutostartCatalogException ex)
        {
            MessageBox.Show(AutostartText.CatalogInvalid(ex.Message), "DSOptimizer", MessageBoxButton.OK, MessageBoxImage.Error);
            return (int)CliExitCode.CatalogError;
        }

        InstallSession install;
        try
        {
            install = CreateInstall(composition, session, accountNames);
        }
        catch (InstallCatalogException ex)
        {
            MessageBox.Show(StartupText.InstallListInvalid(ex.Message), "DSOptimizer", MessageBoxButton.OK, MessageBoxImage.Error);
            return (int)CliExitCode.CatalogError;
        }

        var machine = MachineSummary.Format(composition.Services.SystemInfo);
        var user = composition.Services.User;
        // Link w dzienniku: Eksplorator za strażnikiem powłoki. Ścieżek z katalogu programu dziennik nie otwiera ani nie podsuwa
        // do skopiowania; istniejący plik zapisuje w innym miejscu („Zapisz kopię…”, to samo okno zapisu co raport).
        var protectedRoot = SecureRoot.ProgramData.FullPath;
        var revealer = new ShellFileRevealer(new WindowsExplorerProcessQuery(), protectedRoot);
        var shell = new ShellActions(revealer, new ShellUrlOpener(new WindowsExplorerProcessQuery()), log);
        // Raport: okno „Zapisz jako”; korzeń programu tylko do odmowy zapisu w nim.
        var saveDialog = new WpfSaveFileDialog();
        var reportWriter = new ReportFileWriter(SecureRoot.ProgramData, FileLog.DefaultMirrorDirectory);
        var specification = CreateSpecification(composition, sink, shell, reportWriter, saveDialog);
        var prep = CreatePrep(composition, sink, shell);
        // Sprawdzanie wersji tylko na ścieżce okna; tryb wiersza poleceń niczego nie sprawdza.
        // Własny downloader z połączeniem bezpośrednim: bez proxy systemowego i poświadczeń Windows (start na obcym komputerze nie pyta WPAD ani proxy).
        var updateWeb = new WebDownloader(RustDeskSource.UserAgent, directConnection: true);
        var updates = new UpdatesViewModel(new UpdateChecker(updateWeb, ProductInfo.Version, log), shell);
        // „Uruchom ponownie teraz” (zmiana języka): najpierw nowa instancja, zamknięcie tej dopiero po udanym starcie.
        var settingsPage = new SettingsViewModel(
            new SettingsLoadResult(language.Settings, settings.Warning),
            settingsStore,
            session,
            theme,
            shell,
            log,
            language.Language,
            new ProgramRelauncher(log),
            () => Application.Current.Shutdown(),
            updates);
        var seriesDialogs = new SeriesDialogs(log, sink.Add, composition.Services.Clock);
        // Baner restartu: czas startu systemu z CIM (tylko odczyt); restart przez shutdown.exe – wyłącznie po potwierdzeniu w oknie,
        // ze śladem w pliku logu (zlecenie i przyczyna błędu).
        var lastBootTime = new WindowsLastBootTime(log);
        var restarter = new ShutdownRestarter(log);
        var viewModel = new MainViewModel(
            session,
            sink,
            seriesDialogs,
            composition.Services.Clock,
            lastBootTime,
            restarter,
            machine,
            () => MachineSummary.ResolveUserName(user),
            accountNames,
            apps,
            autostart,
            install,
            specification,
            prep,
            settingsPage);
        var copySaver = new LogCopySaver(saveDialog, reportWriter, log, sink.Add);
        var exitCode = app.Run(new MainWindow(viewModel, log, shell, theme, protectedRoot, copySaver));
        GC.KeepAlive(instance);
        return exitCode;
    }

    /// <summary>Okno wyboru języka; jego wyjątek nie blokuje startu: wpis w dzienniku i język wykryty (<c>null</c>).</summary>
    private static UiLanguage? AskLanguage(ILog log, UiLanguage detected)
    {
        try
        {
            return LanguageChoiceWindow.Ask(detected);
        }
        catch (Exception ex)
        {
            TryLog(log, L.T("Nie udało się pokazać okna wyboru języka. Program używa języka systemu."), ex);
            if (Application.Current is { } app)
            {
                // Pozostawione okno wyboru (np. wyjątek w trakcie pokazywania) nie może trzymać procesu przy OnLastWindowClose.
                foreach (var chooser in app.Windows.OfType<LanguageChoiceWindow>().ToList())
                {
                    try
                    {
                        chooser.Close();
                    }
                    catch (Exception closeEx)
                    {
                        TryLog(log, L.T("Nie udało się zamknąć okna wyboru języka."), closeEx);
                    }
                }

                // Okno wyboru nie może zostać MainWindow aplikacji – nim ma być okno główne programu.
                if (app.MainWindow is LanguageChoiceWindow)
                {
                    app.MainWindow = null;
                }
            }

            return null;
        }
    }

    /// <summary>
    /// Strona „Aplikacje”: odczyt (AppX przez runner skryptów, rejestr Uninstall), usuwanie (AppX przez skrypt, deinstalator przez
    /// CreateProcessW z pełnej ścieżki) i silnik serii z punktem przywracania, journalem i weryfikacją. Zakres AppX wg SID procesu
    /// i zalogowanego. Konstruktory niczego nie uruchamiają; lista śmieci i chronionych z zasobu Catalog.
    /// </summary>
    private static AppsSession CreateApps(AppComposition composition, GuiSession session, ISystemProtectionReader protection, IAccountNames accountNames)
    {
        var services = composition.Services;
        var processSid = WindowsIdentity.GetCurrent().User?.Value ?? services.User.Sid;
        var reader = new InstalledAppsReader(services.Scripts);
        var engine = new AppRemovalEngine(
            reader, new AppxRemover(services.Scripts), services.Journal, services.RestorePoints, services.User, processSid, composition.Log, services.Clock);
        return new AppsSession(
            session,
            reader,
            engine,
            AppsBloatCatalog.Load(BuiltInCatalog.AppsBloatSource.Json),
            protection,
            accountNames,
            services.User,
            processSid,
            File.Exists,
            Environment.SystemDirectory,
            services.Clock);
    }

    /// <summary>
    /// Strona „Autostart”: odczyt przez <see cref="AutostartComposition.CreateReader(AppComposition)"/> (tylko odczyt), silnik zmian na
    /// rejestrze i journalu programu, baza znanych pozycji z zasobu Catalog (uszkodzona = <see cref="AutostartCatalogException"/>). Konto
    /// zalogowanego użytkownika, SID procesu do reguły „inne konto”. Konstruktory niczego nie czytają ani nie uruchamiają.
    /// </summary>
    private static AutostartSession CreateAutostart(AppComposition composition, GuiSession session)
    {
        var services = composition.Services;
        var processSid = WindowsIdentity.GetCurrent().User?.Value ?? services.User.Sid;
        return new AutostartSession(
            session,
            AutostartComposition.CreateReader(composition),
            new AutostartEngine(services.Registry, services.Journal, composition.Log, services.Clock),
            AutostartComposition.LoadCatalog(),
            services.User,
            processSid,
            services.Registry,
            composition.Log,
            services.Clock);
    }

    /// <summary>
    /// Strona „Instalacja” (Etap 4c): lista <c>apps.json</c> z zasobu Catalog, odczyt zainstalowanych tym samym czytnikiem co
    /// „Aplikacje”, winget przez <see cref="AppComposition.Winget"/> (alias z profilu konta procesu, bez zabijania) i logi winget
    /// w <see cref="AppComposition.WingetLogs"/>. RustDesk z GitHuba przez <see cref="AppComposition.GitHub"/> (pobieranie, podpis,
    /// msiexec – jak w CLI). Konstruktory niczego nie uruchamiają – winget startuje dopiero przy odczycie strony, GitHub dopiero w serii.
    /// </summary>
    private static InstallSession CreateInstall(AppComposition composition, GuiSession session, IAccountNames accountNames)
    {
        var services = composition.Services;
        var processSid = WindowsIdentity.GetCurrent().User?.Value ?? services.User.Sid;
        var reader = new InstalledAppsReader(services.Scripts);
        var engine = new AppInstallEngine(
            composition.Winget,
            composition.WingetLogs,
            reader,
            services.Journal,
            services.User,
            processSid,
            accountNames.NameOf,
            composition.Log,
            services.Clock,
            gitHub: composition.GitHub);
        return new InstallSession(
            session,
            engine,
            AppsInstallCatalog.Load(BuiltInCatalog.AppsInstallSource.Json),
            reader,
            composition.Winget,
            services.User,
            processSid,
            accountNames,
            services.Clock);
    }

    /// <summary>
    /// Strona „Specyfikacja”: czytnik sprzętu (tylko odczyt), loader z limitem na część, zapis raportu w miejscu wybranym
    /// w oknie „Zapisz jako” (nigdy w folderze programu ani przez link) i kopia obok exe tylko poza dyskiem systemowym.
    /// Konstruktory niczego nie tworzą na dysku.
    /// </summary>
    private static SpecificationViewModel CreateSpecification(
        AppComposition composition, UiLogSink sink, ShellActions shell, ReportFileWriter writer, ISaveFileDialog saveDialog)
    {
        var services = composition.Services;
        var loader = new SpecificationLoader(new WindowsHardwareReader(), composition.Log, SpecificationLoader.DefaultTimeout);
        return new SpecificationViewModel(loader, writer, saveDialog, composition.Log, services.Clock, services.SystemInfo.MachineName, sink.Add, shell);
    }

    /// <summary>
    /// Strona „Przygotowanie”: odczyt płyty i BitLockera (<see cref="WindowsHardwareReader"/>) oraz produktu, aktywacji, grafiki
    /// i urządzeń z problemem (<see cref="WindowsPrepReader"/>) – wyłącznie odczyt, z limitem na część. Linki przez ten sam
    /// <see cref="ShellActions"/> co reszta okna. Dysk systemowy z <c>%SystemDrive%</c> (brak = „C:”).
    /// </summary>
    private static PrepViewModel CreatePrep(AppComposition composition, UiLogSink sink, ShellActions shell)
    {
        var loader = new PrepLoader(new WindowsHardwareReader(), new WindowsPrepReader(), composition.Log, PrepLoader.DefaultTimeout);
        var systemDrive = Environment.GetEnvironmentVariable("SystemDrive");
        return new PrepViewModel(loader, shell, string.IsNullOrEmpty(systemDrive) ? "C:" : systemDrive, (level, text) => sink.Add(level, text));
    }

    /// <summary>
    /// Nieobsłużony wyjątek wątku UI (np. z wiązania albo zdarzenia okna). Proces NIE jest zamykany: w tle może trwać operacja
    /// silnika, której przerwanie byłoby gorsze. Wyjątek idzie do pliku logu i (przez TeeLog) jako błąd do panelu, a za
    /// pierwszym razem komunikat zaleca zamknięcie programu po zakończeniu operacji – stan okna może być niepełny.
    /// </summary>
    private static void OnWindowException(AppComposition composition, UiLogSink sink, Exception exception)
    {
        // Lawina błędów okna nie zalewa panelu: po limicie tylko plik logu i jeden komunikat (bramka WindowExceptionGate).
        var route = WindowExceptionRoute.Panel;
        try
        {
            route = WindowGate.Next(composition.Services.Clock.UtcNow);
        }
        catch (Exception)
        {
            // Zegar niedostępny: zostaje domyślna ścieżka (panel).
        }

        TryLog(route == WindowExceptionRoute.Panel ? composition.Log : composition.FileLog, StartupText.WindowExceptionLog, exception);
        if (route == WindowExceptionRoute.FileOnlyWithNotice)
        {
            try
            {
                sink.Add(GuiLogLevel.Warning, GuiText.WindowErrorsMuted);
            }
            catch (Exception)
            {
                // Panel niedostępny: wyjątek i tak jest w pliku logu.
            }
        }

        if (Interlocked.Exchange(ref _windowErrorShown, 1) != 0)
        {
            return;
        }

        TryShow(StartupText.WindowError(exception.Message), MessageBoxImage.Error);
    }

    /// <summary>Wyjątek spoza wątku UI: .NET Framework i tak zamyka proces, więc tylko ślad w logu i (gdy się da) komunikat.</summary>
    private static void OnFatalException(ILog log, Exception? exception, bool isTerminating)
    {
        TryLog(log, StartupText.FatalExceptionLog(isTerminating), exception);
        if (isTerminating)
        {
            TryShow(StartupText.FatalError(exception?.Message), MessageBoxImage.Error);
        }
    }

    private static void TryLog(ILog log, string message, Exception? exception)
    {
        try
        {
            log.Fail(Component, message, exception);
        }
        catch (Exception)
        {
            // Log niedostępny (np. dysk): nic więcej nie da się zapisać; komunikat dla użytkownika nadal się pokaże.
        }
    }

    private static void TryShow(string text, MessageBoxImage image)
    {
        try
        {
            MessageBox.Show(text, StartupText.ErrorTitle, MessageBoxButton.OK, image);
        }
        catch (Exception)
        {
            // Bez okna komunikatu (np. dispatcher już zamknięty) zostaje ślad w pliku logu.
        }
    }
}
