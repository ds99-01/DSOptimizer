using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DSOptimizer.Core.Abstractions;
using DSOptimizer.Core.Apps;
using DSOptimizer.Core.Engine;
using DSOptimizer.Core.Gui;
using DSOptimizer.Core.Install;
using DSOptimizer.Core.Localization;
using DSOptimizer.Core.Model;

namespace DSOptimizer.App.ViewModels;

/// <summary>Stan okna serii: potwierdzenie → postęp → wynik (zawsze w tej kolejności, bez powrotu).</summary>
public enum SeriesWindowPhase
{
    Confirm,
    Running,
    Result,
}

/// <summary>
/// Okno serii (<c>Views/SeriesWindow</c>): potwierdzenie z <see cref="SeriesConfirmation"/>, po zgodzie postęp i wynik
/// z <see cref="BatchRun"/>. Każdy tekst kroku i nagłówka wyniku pochodzi z <see cref="BatchRun"/> (wynik silnika).
/// Wołać wyłącznie na wątku UI: postęp silnika przychodzi przez <see cref="Progress{T}"/> utworzony na wątku UI.
/// W trakcie postępu okna nie da się zamknąć (<see cref="CanClose"/>), „Zatrzymaj” tylko ustawia sygnał między krokami.
/// Tryb długiej naprawy (<see cref="ForAction"/>): zamiast kroków serii blok postępu z <see cref="ActionRun"/> (procent, etap,
/// „Krok N z M”), „Zatrzymaj po tym kroku” = anulowanie tokenu handlera, a wynik z <see cref="TweakResult"/>.
/// </summary>
public sealed class SeriesWindowViewModel : ObservableObject
{
    public static string StopText => L.T("Zatrzymaj");

    public static string StoppingText => L.T("Zatrzymywanie…");

    public static string StopNote => L.T("Kończy bieżący krok i nie zaczyna następnych. Zrobione zmiany zostają.");

    private readonly SeriesConfirmation? _confirmation;
    private readonly Func<IProgress<BatchStepEvent>, BatchStop, Task<GuiOperationReport>>? _run;
    private readonly Action<string>? _copyResult;
    private readonly Func<Task<bool>>? _confirmRestart;
    private readonly IClock _clock;
    private readonly bool _offerExplorerRestart;
    private readonly BatchStop _stop = new();
    private Func<IProgress<ActionProgress>, CancellationToken, Task<GuiOperationReport>>? _runAction;
    private ActionRun? _action;
    private CancellationTokenSource? _actionStop;
    private SeriesWindowPhase _phase = SeriesWindowPhase.Confirm;
    private TaskCompletionSource<bool>? _question;
    private BatchRun? _batch;
    private IReadOnlyList<SeriesStepItem> _steps = Array.Empty<SeriesStepItem>();
    private bool _isStopping;

    /// <param name="confirmation">Treść potwierdzenia; po zgodzie także kroki postępu.</param>
    /// <param name="run">Seria do wykonania po zgodzie; null = samo potwierdzenie (okno zamyka się po zgodzie).</param>
    /// <param name="copyResult">„Kopiuj wynik”: tekst wyniku do schowka i linia w dzienniku.</param>
    /// <param name="confirmRestart">„Uruchom ponownie teraz” w wyniku; null = przycisku nie ma.</param>
    /// <param name="offerExplorerRestart">„Uruchom ponownie Eksplorator” w wyniku, gdy jakaś zmiana na to czeka.</param>
    public SeriesWindowViewModel(
        SeriesConfirmation confirmation,
        Func<IProgress<BatchStepEvent>, BatchStop, Task<GuiOperationReport>>? run,
        Action<string>? copyResult,
        Func<Task<bool>>? confirmRestart,
        IClock clock,
        bool offerExplorerRestart = false)
        : this(
            confirmation?.Title ?? throw new ArgumentNullException(nameof(confirmation)),
            confirmation.Subtitle,
            null,
            confirmation.Facts,
            confirmation.Items.Select(item => new SeriesItemViewModel(item, confirmation.Operation is not (GuiOperation.RemoveApps or GuiOperation.InstallApps))).ToList(),
            confirmation.PrimaryText,
            clock)
    {
        _confirmation = confirmation;
        ConfirmWarnings = confirmation.Warnings;
        ShowsSections = confirmation.HasSections;
        if (ShowsSections)
        {
            ReadFirstItems = Items.Where(item => item.ReadFirst).ToList();
            OtherItems = Items.Where(item => !item.ReadFirst).ToList();
        }

        _run = run;
        _copyResult = copyResult;
        _confirmRestart = confirmRestart;
        _offerExplorerRestart = offerExplorerRestart;
    }

    private SeriesWindowViewModel(
        string title,
        string subtitle,
        string? message,
        IReadOnlyList<SeriesFact> facts,
        IReadOnlyList<SeriesItemViewModel> items,
        string primaryText,
        IClock clock)
    {
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        ConfirmTitle = title;
        ConfirmSubtitle = subtitle;
        Message = message;
        Facts = facts;
        Items = items;
        PrimaryText = primaryText;

        PrimaryCommand = new AsyncRelayCommand(ConfirmAsync, () => Phase == SeriesWindowPhase.Confirm);
        CancelCommand = new RelayCommand(Cancel, () => Phase == SeriesWindowPhase.Confirm);
        StopCommand = new RelayCommand(Stop, () => Phase == SeriesWindowPhase.Running && !IsStopping && (_action is null || _action.CanStop));
        CopyResultCommand = new RelayCommand(CopyResult, () => Phase == SeriesWindowPhase.Result);
        CloseCommand = new RelayCommand(RequestClose, () => Phase == SeriesWindowPhase.Result);
        RestartCommand = new AsyncRelayCommand(RestartAsync, () => ShowRestartButton);
        RestartExplorerCommand = new RelayCommand(RestartExplorer, () => ShowExplorerRestartButton);
        ContinueCommand = new RelayCommand(() => Answer(true), () => IsAsking);
        DeclineCommand = new RelayCommand(() => Answer(false), () => IsAsking);
    }

    /// <summary>
    /// Okno długiej naprawy (<see cref="GuiRules.UsesProgressWindow"/>): to samo potwierdzenie, potem postęp w procentach z
    /// <see cref="ActionRun"/> (wariant B: duży procent obok etapu, pasek, „Krok N z M”) i wynik z <see cref="TweakResult"/>.
    /// <paramref name="run"/> dostaje postęp utworzony na wątku UI i token „Zatrzymaj po tym kroku”.
    /// </summary>
    public static SeriesWindowViewModel ForAction(
        SeriesConfirmation confirmation,
        Func<IProgress<ActionProgress>, CancellationToken, Task<GuiOperationReport>> run,
        Action<string>? copyResult,
        Func<Task<bool>>? confirmRestart,
        IClock clock)
    {
        if (confirmation is null)
        {
            throw new ArgumentNullException(nameof(confirmation));
        }

        // Ten sam warunek co ActionRun – błędne potwierdzenie wychodzi przy otwarciu okna, nie po zgodzie.
        if (confirmation.Operation != GuiOperation.Execute || confirmation.Items.Count != 1)
        {
            throw new ArgumentException("Okno postępu akcji dotyczy dokładnie jednej pozycji uruchamianej przez Execute.", nameof(confirmation));
        }

        return new SeriesWindowViewModel(confirmation, null, copyResult, confirmRestart, clock)
        {
            _runAction = run ?? throw new ArgumentNullException(nameof(run)),
        };
    }

    /// <summary>Prośba o zamknięcie okna (zgoda bez serii, anulowanie, „Zamknij”, restart).</summary>
    public event EventHandler? CloseRequested;

    /// <summary>Po każdej aktualizacji wierszy <see cref="Steps"/> (okno trzyma krok „W toku” w widoku).</summary>
    public event EventHandler? StepsUpdated;

    /// <summary>Potwierdzenie ponownego uruchomienia: tytuł „Uruchom ponownie”, treść <see cref="GuiText.RestartConfirmText"/>.</summary>
    public static SeriesWindowViewModel ForRestart(IClock clock)
        => new(L.T("Uruchom ponownie"), string.Empty, GuiText.RestartConfirmText, Array.Empty<SeriesFact>(), Array.Empty<SeriesItemViewModel>(), L.T("Uruchom ponownie"), clock);

    public SeriesWindowPhase Phase
    {
        get => _phase;
        private set
        {
            if (SetProperty(ref _phase, value))
            {
                OnPropertyChanged(nameof(IsConfirm));
                OnPropertyChanged(nameof(IsRunning));
                OnPropertyChanged(nameof(IsResult));
                OnPropertyChanged(nameof(ShowStopFooter));
                OnPropertyChanged(nameof(CanClose));
                OnPropertyChanged(nameof(ShowSeriesProgressLine));
                OnPropertyChanged(nameof(ShowActionPanel));
                OnHeaderChanged();
                OnActionChanged();
                OnResultChanged();
                PrimaryCommand.NotifyCanExecuteChanged();
                CancelCommand.NotifyCanExecuteChanged();
                StopCommand.NotifyCanExecuteChanged();
                CopyResultCommand.NotifyCanExecuteChanged();
                CloseCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public bool IsConfirm => Phase == SeriesWindowPhase.Confirm;

    public bool IsRunning => Phase == SeriesWindowPhase.Running;

    public bool IsResult => Phase == SeriesWindowPhase.Result;

    /// <summary>X, Esc i Alt+F4 działają poza postępem; w trakcie serii okna nie da się zamknąć.</summary>
    public bool CanClose => Phase != SeriesWindowPhase.Running;

    public string ConfirmTitle { get; }

    public string ConfirmSubtitle { get; }

    /// <summary>Pasek tytułu: w potwierdzeniu tytuł okna, potem tytuł postępu albo wyniku z <see cref="ActionRun"/>/<see cref="BatchRun"/>.</summary>
    public string HeaderTitle => _action?.Title ?? _batch?.Title ?? ConfirmTitle;

    public string HeaderSubtitle => _action?.Subtitle ?? _batch?.Subtitle ?? ConfirmSubtitle;

    /// <summary>Okno długiej naprawy (<see cref="ForAction"/>) zamiast serii kroków.</summary>
    public bool IsActionMode => _runAction is not null;

    /// <summary>Blok postępu akcji (procent, etap, pasek) w postępie i wyniku.</summary>
    public bool ShowActionPanel => IsActionMode && !IsConfirm;

    /// <summary>Cienka linia 3 px pod paskiem tytułu – tylko seria; okno akcji ma pasek w treści.</summary>
    public bool ShowSeriesProgressLine => IsRunning && !IsActionMode;

    /// <summary>Procent jest znany; przy nieokreślonym okno pokazuje sam etap, bez liczby i bez paska.</summary>
    public bool HasActionPercent => _action?.Percent is not null;

    public string? ActionPercentText
        => _action?.Percent is { } percent ? percent.ToString(CultureInfo.InvariantCulture) + "%" : null;

    /// <summary>Etap w trakcie, tytuł pozycji w wyniku.</summary>
    public string? ActionStage => _action?.Stage;

    /// <summary>„Krok 1 z 2” w trakcie; pusty przed pierwszym zdarzeniem i w wyniku.</summary>
    public string? ActionStepText => _action?.StepText;

    public bool HasActionStepText => !string.IsNullOrEmpty(ActionStepText);

    /// <summary>„Dalej: …” obok kroku (wariant B); null na ostatnim kroku i w wyniku.</summary>
    public string? ActionNextStageText => _action?.NextStageText;

    public bool HasActionNextStage => ActionNextStageText is not null;

    /// <summary>Podpowiedź pod paskiem – tylko w trakcie.</summary>
    public string? ActionHint => IsActionMode && IsRunning ? GuiText.ActionProgressHint : null;

    /// <summary>Pasek postępu akcji (6 px): procent jako proporcje kolumn.</summary>
    public GridLength ActionBarDone => new((_action?.Percent ?? 0) / 100.0, GridUnitType.Star);

    public GridLength ActionBarRest => new(1 - ((_action?.Percent ?? 0) / 100.0), GridUnitType.Star);

    /// <summary>Treść wyniku akcji (komunikat <see cref="TweakResult.Message"/> linia po linii); w trakcie pusta.</summary>
    public IReadOnlyList<string> ActionResultLines => IsResult && _action is not null ? _action.ResultLines : Array.Empty<string>();

    public bool HasActionResultLines => ActionResultLines.Count > 0;

    /// <summary>Treść zwykłego potwierdzenia (restart); null w potwierdzeniu serii.</summary>
    public string? Message { get; }

    public bool HasMessage => !string.IsNullOrEmpty(Message);

    public IReadOnlyList<SeriesFact> Facts { get; }

    public bool HasFacts => Facts.Count > 0;

    public IReadOnlyList<SeriesItemViewModel> Items { get; }

    public bool HasItems => Items.Count > 0;

    /// <summary>Seria ustawień: <see cref="ReadFirstItems"/> i <see cref="OtherItems"/> zamiast jednej listy <see cref="Items"/>.</summary>
    public bool ShowsSections { get; }

    public bool ShowsItemList => HasItems && !ShowsSections;

    /// <summary>Pozycje ryzykowne, z ostrzeżeniem albo bez cofania (<see cref="SeriesItem.ReadFirst"/>); puste poza serią ustawień.</summary>
    public IReadOnlyList<SeriesItemViewModel> ReadFirstItems { get; } = Array.Empty<SeriesItemViewModel>();

    public IReadOnlyList<SeriesItemViewModel> OtherItems { get; } = Array.Empty<SeriesItemViewModel>();

    /// <summary>Nagłówek sekcji; null = pusta sekcja, bez nagłówka.</summary>
    public string? ReadFirstTitle => ReadFirstItems.Count == 0
        ? null
        : _confirmation?.Operation == GuiOperation.Undo
            ? L.F("Przeczytaj przed cofnięciem ({0})", ReadFirstItems.Count)
            : L.F("Przeczytaj przed zastosowaniem ({0})", ReadFirstItems.Count);

    /// <summary>Nagłówek „Pozostałe”; null także bez „Przeczytaj…”, bo nie ma do czego się odnosić, a liczba stoi w tytule okna.</summary>
    public string? OthersTitle => OtherItems.Count == 0 || ReadFirstItems.Count == 0 ? null : L.F("Pozostałe ({0})", OtherItems.Count);

    /// <summary>Nazwa listy pozostałych dla czytnika ekranu: nagłówek, a bez niego tytuł okna („Cofnij zaznaczone, 13 pozycji”).</summary>
    public string OthersName => OthersTitle ?? ConfirmTitle + ", " + ConfirmSubtitle;

    /// <summary>Ostrzeżenia całej serii pod faktami (np. brak cofania usunięcia, inne konto procesu).</summary>
    public IReadOnlyList<string> ConfirmWarnings { get; } = Array.Empty<string>();

    public bool HasConfirmWarnings => ConfirmWarnings.Count > 0;

    /// <summary>
    /// Pytanie „Kontynuować bez punktu przywracania?” w trakcie postępu (seria usuwania): pod krokami treść pytania, w stopce
    /// „Tak, kontynuuj” i domyślne „Nie”; „Zatrzymaj” schowane do odpowiedzi.
    /// </summary>
    public bool IsAsking => _question is not null;

    /// <summary>Stopka postępu („Zatrzymaj”) – poza pytaniem.</summary>
    public bool ShowStopFooter => IsRunning && !IsAsking && (!IsActionMode || (_action?.IsStoppable ?? true));

    public string AskTitle { get; } = AppsText.ContinueWithoutRestorePoint;

    public string AskBody { get; } = AppsPageText.ContinueWithoutRestorePointBody;

    public string AskNote { get; } = AppsPageText.ContinueWithoutRestorePointNote;

    public string ContinueText { get; } = AppsPageText.ContinueButton;

    public string DeclineText { get; } = AppsPageText.DeclineButton;

    public IRelayCommand ContinueCommand { get; }

    public IRelayCommand DeclineCommand { get; }

    public string PrimaryText { get; }

    /// <summary>
    /// Kroki postępu i wyniku: lista powstaje raz przy starcie serii, a wiersze są aktualizowane na miejscu po każdej zmianie
    /// <see cref="BatchRun"/>. Nowa lista odtwarzałaby kontenery, a z nimi animację nieokreślonego paska instalacji od początku.
    /// </summary>
    public IReadOnlyList<SeriesStepItem> Steps
    {
        get => _steps;
        private set => SetProperty(ref _steps, value);
    }

    /// <summary>Linia postępu: część ukończona i reszta jako proporcje kolumn.</summary>
    public GridLength ProgressDone => new(Math.Max(0, _batch?.Progress ?? 0), GridUnitType.Star);

    public GridLength ProgressRest => new(Math.Max(0, 1 - (_batch?.Progress ?? 0)), GridUnitType.Star);

    public bool IsStopping
    {
        get => _isStopping;
        private set
        {
            if (SetProperty(ref _isStopping, value))
            {
                OnPropertyChanged(nameof(StopButtonText));
                StopCommand.NotifyCanExecuteChanged();
            }
        }
    }

    /// <summary>
    /// Seria: „Zatrzymaj”; akcja: „Zatrzymaj po tym kroku”, po kliknięciu „Zatrzymam po bieżącym kroku…”; instalacja (spec 5.2):
    /// „Zatrzymaj po tej aplikacji”, po kliknięciu „Zatrzymam po bieżącej aplikacji…”.
    /// </summary>
    public string StopButtonText => IsActionMode
        ? (IsStopping ? GuiText.ActionStoppingText : GuiText.ActionStopText)
        : IsInstallMode
            ? (IsStopping ? InstallText.StoppingText : InstallText.StopText)
            : (IsStopping ? StoppingText : StopText);

    /// <summary>Seria instalacji aplikacji (<see cref="GuiOperation.InstallApps"/>): kroki to aplikacje, bez miernika ryzyka.</summary>
    public bool IsInstallMode => _confirmation?.Operation == GuiOperation.InstallApps;

    /// <summary>Notatka obok „Zatrzymaj” w stopce postępu (instalacja: bieżąca zawsze się kończy).</summary>
    public string StopNoteText => IsInstallMode ? InstallText.StopNote : StopNote;

    public IReadOnlyList<string> Warnings => !IsResult ? Array.Empty<string>() : _action?.Warnings ?? _batch?.Warnings ?? Array.Empty<string>();

    public bool HasWarnings => Warnings.Count > 0;

    public string? RebootText => IsResult ? _action?.RebootText ?? _batch?.RebootText : null;

    public bool HasReboot => RebootText is not null;

    /// <summary>Tytuł bloku „N zmian czeka na restart Eksploratora” w stałej stopce wyniku; null przy restarcie komputera, bo ten go obejmuje.</summary>
    public string? ExplorerTitle => IsResult ? _batch?.ExplorerTitle : null;

    /// <summary>Co restart Eksploratora przerwie: ostrzeżenie obok przycisku.</summary>
    public string? ExplorerText => IsResult ? _batch?.ExplorerText : null;

    public bool HasExplorer => ExplorerText is not null;

    /// <summary>Blok „Efekt będzie widać po ponownym zalogowaniu” w wyniku; null przy restarcie komputera.</summary>
    public string? SignInText => IsResult ? _batch?.SignInText : null;

    public bool HasSignIn => SignInText is not null;

    /// <summary>Linia oddzielająca kroki od ostrzeżeń i bloków restartu komputera albo ponownego logowania (Eksplorator jest w stopce).</summary>
    public bool HasResultNotes => HasWarnings || HasReboot || HasSignIn;

    /// <summary>„Uruchom ponownie teraz”: tylko w wyniku z restartem i tylko gdy okno dostało potwierdzenie restartu.</summary>
    public bool ShowRestartButton => IsResult && _confirmRestart is not null && ((_batch?.RebootCount ?? 0) > 0 || _action?.RequiresReboot == true);

    /// <summary>„Uruchom ponownie Eksplorator” jako przycisk główny wyniku („Zamknij” jest wtedy drugorzędne); nigdy razem z restartem komputera.</summary>
    public bool ShowExplorerRestartButton => _offerExplorerRestart && HasExplorer;

    public IAsyncRelayCommand PrimaryCommand { get; }

    public IRelayCommand CancelCommand { get; }

    public IRelayCommand StopCommand { get; }

    public IRelayCommand CopyResultCommand { get; }

    public IRelayCommand CloseCommand { get; }

    public IAsyncRelayCommand RestartCommand { get; }

    public IRelayCommand RestartExplorerCommand { get; }

    /// <summary>True po kliknięciu przycisku głównego potwierdzenia.</summary>
    public bool Confirmed { get; private set; }

    /// <summary>Raport serii (także syntetyczny po wyjątku); null, dopóki seria nie ruszyła.</summary>
    public GuiOperationReport? Report { get; private set; }

    public bool RestartRequested { get; private set; }

    /// <summary>True po kliknięciu „Uruchom ponownie Eksplorator”; sam restart robi wywołujący po zamknięciu okna.</summary>
    public bool ExplorerRestartRequested { get; private set; }

    /// <summary>
    /// Pyta w tym oknie, czy kontynuować serię bez punktu przywracania (wołać na wątku UI w trakcie postępu). Wynik: true =
    /// „Tak, kontynuuj”, false = „Nie” (domyślny przycisk, także Esc). Poza postępem albo przy pytaniu już otwartym = false.
    /// </summary>
    public Task<bool> AskContinueWithoutRestorePointAsync()
    {
        if (Phase != SeriesWindowPhase.Running || _question is not null)
        {
            return Task.FromResult(false);
        }

        _question = new TaskCompletionSource<bool>();
        OnQuestionChanged();
        return _question.Task;
    }

    /// <summary>Esc: w potwierdzeniu Anuluj, przy pytaniu „Nie”, w wyniku Zamknij, w trakcie postępu nic.</summary>
    public void HandleEscape()
    {
        if (IsAsking)
        {
            Answer(false);
        }
        else if (Phase == SeriesWindowPhase.Confirm)
        {
            Cancel();
        }
        else if (Phase == SeriesWindowPhase.Result)
        {
            RequestClose();
        }
    }

    private async Task ConfirmAsync()
    {
        if (Phase != SeriesWindowPhase.Confirm)
        {
            return;
        }

        Confirmed = true;
        if (_runAction is not null && _confirmation is not null)
        {
            await RunActionAsync(_runAction, _confirmation).ConfigureAwait(true);
            return;
        }

        if (_run is null || _confirmation is null)
        {
            RequestClose();
            return;
        }

        var batch = new BatchRun(_confirmation);
        _batch = batch;
        batch.Changed += (_, _) => OnBatchChanged();

        // Progress utworzony tutaj, na wątku UI: zdarzenia silnika z wątku roboczego wracają przez asynchroniczny Post.
        var progress = new Progress<BatchStepEvent>(batch.OnStep);
        try
        {
            // W try: wyjątek przy przejściu w postęp też kończy w wyniku (inaczej okno zostałoby w postępie z nieaktywnym X).
            Phase = SeriesWindowPhase.Running;
            OnBatchChanged();
            var report = await _run(progress, _stop).ConfigureAwait(true);
            Report = report;
            batch.Complete(report);
        }
        catch (Exception ex)
        {
            var message = L.F("Nieoczekiwany błąd: {0}: {1}", ex.GetType().Name, ex.Message);
            batch.Fail(message);
            Report = FailureReport(message);
        }

        // Pytanie bez odpowiedzi (silnik przestał czekać – limit albo zamykanie) nie zostaje w wyniku.
        Answer(false);
        Phase = SeriesWindowPhase.Result;
        OnBatchChanged();
    }

    /// <summary>
    /// Długa naprawa po zgodzie: postęp z <see cref="ActionRun"/> (Progress utworzony na wątku UI), „Zatrzymaj po tym kroku” =
    /// anulowanie tokenu, a po końcu wynik w tym samym oknie. Wyjątek z <paramref name="run"/> kończy w wyniku z błędem.
    /// </summary>
    private async Task RunActionAsync(
        Func<IProgress<ActionProgress>, CancellationToken, Task<GuiOperationReport>> run,
        SeriesConfirmation confirmation)
    {
        var action = new ActionRun(confirmation);
        _action = action;
        action.Changed += (_, _) => OnActionChanged();
        var progress = new Progress<ActionProgress>(action.OnProgress);
        using (var stop = new CancellationTokenSource())
        {
            _actionStop = stop;
            try
            {
                Phase = SeriesWindowPhase.Running;
                var report = await run(progress, stop.Token).ConfigureAwait(true);
                Report = report;
                action.Complete(report);
            }
            catch (Exception ex)
            {
                var message = L.F("Nieoczekiwany błąd: {0}: {1}", ex.GetType().Name, ex.Message);
                action.Fail(message);
                Report = FailureReport(message);
            }
            finally
            {
                _actionStop = null;
            }
        }

        Phase = SeriesWindowPhase.Result;
    }

    /// <summary>Raport zastępczy po wyjątku: jedna linia Error, bez odświeżonych stanów (MainViewModel dopisuje ją do dziennika).</summary>
    private GuiOperationReport FailureReport(string message) => new()
    {
        TweakId = _action is not null ? _confirmation!.Items[0].Id : "seria",
        Operation = _confirmation!.Operation,
        Lines = new[] { new GuiLogLine(_clock.UtcNow, GuiLogLevel.Error, message) },
    };

    private void Cancel()
    {
        if (Phase == SeriesWindowPhase.Confirm)
        {
            Confirmed = false;
            RequestClose();
        }
    }

    private void Stop()
    {
        if (Phase != SeriesWindowPhase.Running || IsStopping)
        {
            return;
        }

        if (_action is not null)
        {
            // Tylko przed ostatnim krokiem (ActionRun.CanStop); handler sprawdza token wyłącznie między krokami.
            if (!_action.RequestStop())
            {
                return;
            }

            _actionStop?.Cancel();
        }
        else
        {
            _stop.Request();
        }

        IsStopping = true;
    }

    private void CopyResult()
    {
        if (Phase != SeriesWindowPhase.Result)
        {
            return;
        }

        var text = _action?.ResultText() ?? _batch?.ResultText();
        if (text is not null)
        {
            _copyResult?.Invoke(text);
        }
    }

    private async Task RestartAsync()
    {
        if (!ShowRestartButton || _confirmRestart is null)
        {
            return;
        }

        if (await _confirmRestart().ConfigureAwait(true))
        {
            RestartRequested = true;
            RequestClose();
        }
    }

    /// <summary>Bez drugiego pytania: tekst nad przyciskiem, w tej samej stopce, mówi, co restart zamknie i przerwie.</summary>
    private void RestartExplorer()
    {
        if (ShowExplorerRestartButton)
        {
            ExplorerRestartRequested = true;
            RequestClose();
        }
    }

    private void RequestClose() => CloseRequested?.Invoke(this, EventArgs.Empty);

    private void Answer(bool proceed)
    {
        var question = _question;
        if (question is null)
        {
            return;
        }

        _question = null;
        OnQuestionChanged();
        question.TrySetResult(proceed);
    }

    private void OnQuestionChanged()
    {
        OnPropertyChanged(nameof(IsAsking));
        OnPropertyChanged(nameof(ShowStopFooter));
        ContinueCommand.NotifyCanExecuteChanged();
        DeclineCommand.NotifyCanExecuteChanged();
        OnBatchChanged();
    }

    private void OnBatchChanged()
    {
        if (_batch is null)
        {
            return;
        }

        // Szczegóły kroków w wyniku i przy pytaniu o punkt przywracania (powód, dla którego punkt nie powstał).
        var details = Phase == SeriesWindowPhase.Result || IsAsking;
        var steps = _batch.Steps;
        if (_steps.Count != steps.Count)
        {
            Steps = steps.Select(step => new SeriesStepItem(step.Title)).ToList();
        }

        for (var i = 0; i < steps.Count; i++)
        {
            _steps[i].Update(steps[i], details, i == steps.Count - 1);
        }

        StepsUpdated?.Invoke(this, EventArgs.Empty);
        OnPropertyChanged(nameof(ProgressDone));
        OnPropertyChanged(nameof(ProgressRest));
        OnHeaderChanged();
        OnResultChanged();
    }

    private void OnActionChanged()
    {
        if (_action is null)
        {
            return;
        }

        OnPropertyChanged(nameof(HasActionPercent));
        OnPropertyChanged(nameof(ActionPercentText));
        OnPropertyChanged(nameof(ActionStage));
        OnPropertyChanged(nameof(ActionStepText));
        OnPropertyChanged(nameof(HasActionStepText));
        OnPropertyChanged(nameof(ActionNextStageText));
        OnPropertyChanged(nameof(HasActionNextStage));
        OnPropertyChanged(nameof(ActionHint));
        OnPropertyChanged(nameof(ActionBarDone));
        OnPropertyChanged(nameof(ActionBarRest));
        OnPropertyChanged(nameof(ActionResultLines));
        OnPropertyChanged(nameof(HasActionResultLines));
        StopCommand.NotifyCanExecuteChanged();
        OnHeaderChanged();
        OnResultChanged();
    }

    private void OnHeaderChanged()
    {
        OnPropertyChanged(nameof(HeaderTitle));
        OnPropertyChanged(nameof(HeaderSubtitle));
    }

    private void OnResultChanged()
    {
        OnPropertyChanged(nameof(Warnings));
        OnPropertyChanged(nameof(HasWarnings));
        OnPropertyChanged(nameof(RebootText));
        OnPropertyChanged(nameof(HasReboot));
        OnPropertyChanged(nameof(ExplorerTitle));
        OnPropertyChanged(nameof(ExplorerText));
        OnPropertyChanged(nameof(HasExplorer));
        OnPropertyChanged(nameof(SignInText));
        OnPropertyChanged(nameof(HasSignIn));
        OnPropertyChanged(nameof(HasResultNotes));
        OnPropertyChanged(nameof(ShowRestartButton));
        OnPropertyChanged(nameof(ShowExplorerRestartButton));
        RestartCommand.NotifyCanExecuteChanged();
        RestartExplorerCommand.NotifyCanExecuteChanged();
    }
}

/// <summary>Pozycja potwierdzenia serii z rozwijanymi „Szczegółami technicznymi”.</summary>
public sealed class SeriesItemViewModel : ObservableObject
{
    private bool _isExpanded;

    /// <param name="showRisk">Miernik ryzyka przed tytułem (tweaki); usuwanie aplikacji go nie ma.</param>
    public SeriesItemViewModel(SeriesItem item, bool showRisk = true)
    {
        if (item is null)
        {
            throw new ArgumentNullException(nameof(item));
        }

        Title = item.Title;
        Risk = item.Risk;
        Summary = item.Summary;
        Notes = item.Notes;
        Warnings = item.Warnings;
        Technical = item.Technical;
        ReadFirst = item.ReadFirst;
        VisibleNotes = item.ReadFirst && item.Warnings.Count == 0 ? item.Notes : Array.Empty<string>();
        HiddenNotes = (VisibleNotes.Count == 0 ? item.Notes : Array.Empty<string>()).Concat(item.OwnFacts).ToList();
        VisibleSummary = item.DescriptionFirst ? item.Summary : string.Empty;
        HiddenSummary = item.DescriptionFirst ? string.Empty : item.Summary;
        RiskColumnWidth = new GridLength(showRisk ? 30 : 0);
        ShowRisk = showRisk;
        ToggleCommand = new RelayCommand(() => IsExpanded = !IsExpanded);
    }

    public string Title { get; }

    public RiskLevel Risk { get; }

    public bool ShowRisk { get; }

    /// <summary>Kolumna miernika ryzyka: 30 px albo 0 (usuwanie aplikacji).</summary>
    public GridLength RiskColumnWidth { get; }

    public string Summary { get; }

    public IReadOnlyList<string> Notes { get; }

    public IReadOnlyList<string> Warnings { get; }

    public IReadOnlyList<SeriesFact> Technical { get; }

    public bool HasTechnical => Technical.Count > 0;

    /// <summary>Pozycja sekcji „Przeczytaj przed…”; inaczej „Pozostałe”.</summary>
    public bool ReadFirst { get; }

    /// <summary>Ryzyko słowem za tytułem w sekcji „Przeczytaj przed…”.</summary>
    public string RiskText => GuiText.RiskLabel(Risk);

    /// <summary>Uwagi widoczne od razu: tylko w „Przeczytaj przed…” i tylko, gdy pozycja nie ma ostrzeżeń.</summary>
    public IReadOnlyList<string> VisibleNotes { get; }

    /// <summary>Rozwinięcie: uwagi, których nie widać od razu, i zdania o pozycji, które fakty serii tylko liczą (<see cref="SeriesItem.OwnFacts"/>).</summary>
    public IReadOnlyList<string> HiddenNotes { get; }

    /// <summary>Opis widoczny od razu (<see cref="SeriesItem.DescriptionFirst"/>); inaczej pusty, a opis stoi w <see cref="HiddenSummary"/>.</summary>
    public string VisibleSummary { get; }

    public string HiddenSummary { get; }

    /// <summary>
    /// Opis szewronu dla czytnika ekranu: ryzyko i wszystko, co widać przy tytule. Kto idzie samym Tabem, inaczej minąłby ostrzeżenia.
    /// Ryzykowna pozycja w „Pozostałych” zdarza się tylko przy cofaniu: jej ryzyko mówi o zastosowaniu i okno go nie pokazuje.
    /// </summary>
    public string ToggleHelp
        => string.Join(" ", new[] { ReadFirst || Risk == RiskLevel.Safe ? GuiText.RiskToolTip(Risk) + "." : string.Empty }
            .Concat(Warnings).Concat(VisibleNotes).Append(VisibleSummary).Where(text => text.Length > 0));

    /// <summary>Nazwa szewronu dla czytnika ekranu.</summary>
    public string ToggleName => L.F("Szczegóły techniczne: {0}", Title);

    public bool IsExpanded
    {
        get => _isExpanded;
        set
        {
            if (SetProperty(ref _isExpanded, value))
            {
                OnPropertyChanged(nameof(ToggleText));
            }
        }
    }

    public string ToggleText => IsExpanded ? L.T("Ukryj szczegóły techniczne") : L.T("Szczegóły techniczne");

    public IRelayCommand ToggleCommand { get; }
}

/// <summary>
/// Wiersz kroku w postępie i wyniku (stan z <see cref="BatchRunStep"/>, aktualizowany na miejscu); szczegóły tylko w wyniku.
/// Pasek postępu (3 px pod tytułem) tylko przy pozycji instalacji w toku: nieokreślony bez procentu, inaczej proporcje kolumn.
/// </summary>
public sealed class SeriesStepItem : ObservableObject
{
    private BatchStepState _state;
    private string _statusText = string.Empty;
    private IReadOnlyList<string> _details = Array.Empty<string>();
    private bool _showDetails;
    private bool _isLast;
    private bool _showProgress;
    private int? _percent;

    public SeriesStepItem(string title)
    {
        Title = title ?? throw new ArgumentNullException(nameof(title));
    }

    public string Title { get; }

    public BatchStepState State
    {
        get => _state;
        private set => SetProperty(ref _state, value);
    }

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public IReadOnlyList<string> Details
    {
        get => _details;
        private set => SetProperty(ref _details, value);
    }

    public bool ShowDetails
    {
        get => _showDetails;
        private set => SetProperty(ref _showDetails, value);
    }

    public bool IsLast
    {
        get => _isLast;
        private set => SetProperty(ref _isLast, value);
    }

    public bool ShowProgress
    {
        get => _showProgress;
        private set
        {
            if (SetProperty(ref _showProgress, value))
            {
                OnPropertyChanged(nameof(IsIndeterminate));
                OnPropertyChanged(nameof(IsDeterminate));
            }
        }
    }

    /// <summary>Procent paska z <see cref="BatchRunStep.ProgressPercent"/>; null = pasek nieokreślony.</summary>
    public int? Percent
    {
        get => _percent;
        private set
        {
            if (SetProperty(ref _percent, value))
            {
                OnPropertyChanged(nameof(IsIndeterminate));
                OnPropertyChanged(nameof(IsDeterminate));
                OnPropertyChanged(nameof(ProgressDone));
                OnPropertyChanged(nameof(ProgressRest));
            }
        }
    }

    public bool IsIndeterminate => ShowProgress && Percent is null;

    public bool IsDeterminate => ShowProgress && Percent is not null;

    /// <summary>Pasek określony: procent jako proporcje kolumn (jak <see cref="SeriesWindowViewModel.ActionBarDone"/>).</summary>
    public GridLength ProgressDone => new((Percent ?? 0) / 100.0, GridUnitType.Star);

    public GridLength ProgressRest => new(1 - ((Percent ?? 0) / 100.0), GridUnitType.Star);

    internal void Update(BatchRunStep step, bool details, bool isLast)
    {
        State = step.State;
        StatusText = step.StatusText;
        Details = step.Details;
        ShowDetails = details && step.Details.Count > 0;
        IsLast = isLast;
        Percent = step.ShowsProgress ? step.ProgressPercent : null;
        ShowProgress = step.ShowsProgress;
    }
}
