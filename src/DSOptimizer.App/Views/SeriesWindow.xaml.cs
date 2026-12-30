using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Shell;
using System.Windows.Threading;
using DSOptimizer.App.Gui;
using DSOptimizer.App.ViewModels;
using DSOptimizer.Core.Abstractions;
using DSOptimizer.Core.Gui;

namespace DSOptimizer.App.Views;

/// <summary>
/// Okno serii (makiety 1–3): potwierdzenie, postęp i wynik w jednym oknie. Szerokość <see cref="DialogWidth"/>, wysokość
/// wg treści, najwyżej <see cref="WorkAreaHeightShare"/> obszaru roboczego monitora, na którym stoi (treść przewijana, stopka zawsze widoczna).
/// W trakcie postępu X, Esc i Alt+F4 nic nie robią (<see cref="SeriesWindowViewModel.CanClose"/>).
/// </summary>
public partial class SeriesWindow
{
    /// <summary>Szerokość okna (DIP).</summary>
    internal const double DialogWidth = 600;

    /// <summary>Część wysokości obszaru roboczego, której okno nie przekracza.</summary>
    internal const double WorkAreaHeightShare = 0.9;

    /// <summary>Wysokość paska tytułu (obszar podpisu WindowChrome).</summary>
    private const double HeadHeight = 44;

    private readonly SeriesWindowViewModel _viewModel;

    private readonly Func<Window, LayoutRect> _readWorkArea;

    /// <param name="workArea">Obszar roboczy monitora, na którym okno się otworzy (DIP).</param>
    /// <param name="readWorkArea">Obszar roboczy monitora, na którym okno stoi teraz.</param>
    public SeriesWindow(SeriesWindowViewModel viewModel, LayoutRect workArea, Func<Window, LayoutRect> readWorkArea)
    {
        _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        _readWorkArea = readWorkArea ?? throw new ArgumentNullException(nameof(readWorkArea));
        InitializeComponent();
        DataContext = viewModel;
        if (workArea.Height > 0)
        {
            MaxHeight = workArea.Height * WorkAreaHeightShare;
        }

        if (workArea.Width > 0)
        {
            Width = Math.Min(DialogWidth, workArea.Width * 0.95);
        }

        viewModel.CloseRequested += (_, _) => Close();
        viewModel.PropertyChanged += OnViewModelPropertyChanged;
        viewModel.StepsUpdated += OnStepsUpdated;
        Loaded += (_, _) => KeepInWorkArea(ActualHeight, ActualHeight);
        SizeChanged += OnSizeChanged;
        foreach (var item in viewModel.Items)
        {
            item.PropertyChanged += OnItemPropertyChanged;
        }
    }

    /// <summary>
    /// Pokazuje okno modalnie nad <paramref name="owner"/> (gdy jest załadowane; inaczej na środku ekranu). Wysokość ogranicza monitor
    /// okna programu, nie główny: na mniejszym drugim monitorze przyciski wypadałyby poza ekran, a treść by się nie przewijała.
    /// </summary>
    /// <param name="log">Dziennik na wypadek nieudanego odczytu monitora.</param>
    public static void ShowFor(Window? owner, SeriesWindowViewModel viewModel, ILog log)
    {
        var area = owner is { IsLoaded: true } ? MonitorWorkArea.Read(owner, log) : MonitorWorkArea.Primary();
        var window = new SeriesWindow(viewModel, area, shown => MonitorWorkArea.Read(shown, log));
        if (owner is { IsLoaded: true })
        {
            window.Owner = owner;
        }
        else
        {
            window.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }

        window.ShowDialog();
    }

    /// <summary>
    /// FluentWindow ustawia WindowChrome w OnSourceInitialized (CaptionHeight = 0, bo zwykle podpis robi ui:TitleBar).
    /// Własny pasek tytułu staje się obszarem podpisu (jak pasek marki okna głównego); krzyżyk ma IsHitTestVisibleInChrome.
    /// Okno rysuje się programowo: na maszynach wirtualnych Hyper-V (karta wideo bez GPU) przy rysowaniu sprzętowym
    /// co trzecie otwarcie zostawało białe, choć treść i przyciski działały.
    /// </summary>
    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        if (PresentationSource.FromVisual(this) is HwndSource { CompositionTarget: { } target })
        {
            target.RenderMode = RenderMode.SoftwareOnly;
        }

        var chrome = WindowChrome.GetWindowChrome(this);
        if (chrome is null)
        {
            return;
        }

        if (chrome.IsFrozen)
        {
            chrome = (WindowChrome)chrome.Clone();
        }

        chrome.CaptionHeight = HeadHeight;
        WindowChrome.SetWindowChrome(this, chrome);
    }

    /// <summary>Po zmianie stanu albo rozwinięciu pozycji wysokość się zmienia (SizeToContent): środek okna zostaje w miejscu.</summary>
    private void OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (!e.HeightChanged || e.PreviousSize.Height <= 0 || !IsLoaded)
        {
            return;
        }

        KeepInWorkArea(e.PreviousSize.Height, e.NewSize.Height);
    }

    /// <summary>Limit wysokości i położenie z monitora, na którym okno stoi teraz (mogło zostać przeciągnięte): stopka zostaje na ekranie.</summary>
    private void KeepInWorkArea(double previousHeight, double height)
    {
        var area = _readWorkArea(this);
        if (!(area.Height > 0))
        {
            return;
        }

        MaxHeight = area.Height * WorkAreaHeightShare;
        Top = GuiLayout.DialogTop(Top, previousHeight, height, area);
    }

    /// <summary>
    /// W postępie krok „W toku” zawsze w widoku: przy długiej serii (dziesiątki kroków) treść się przewija. Po aktualizacji
    /// kroków czeka na ułożenie (priorytet Loaded), potem BringIntoView kontenera kroku.
    /// </summary>
    private void OnStepsUpdated(object? sender, EventArgs e)
    {
        if (_viewModel.IsRunning)
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(BringRunningStepIntoView));
        }
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        // Pytanie o kontynuację bez punktu przywracania: fokus na domyślnym „Nie” (Enter = „Nie”), pytanie w widoku.
        if (e.PropertyName == nameof(SeriesWindowViewModel.IsAsking) && _viewModel.IsAsking)
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
            {
                Activate();
                DeclineButton.Focus();
                QuestionPanel.BringIntoView();
            }));
        }
    }

    /// <summary>
    /// Okno rośnie razem z rozwiniętą pozycją, ale tylko do <see cref="WorkAreaHeightShare"/>; dalej rozwinięcie przy dolnej krawędzi
    /// zostałoby pod nią. Po ułożeniu pozycja przewija się minimalnie do widoku.
    /// </summary>
    private void OnItemPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(SeriesItemViewModel.IsExpanded) || sender is not SeriesItemViewModel { IsExpanded: true } item || !_viewModel.ShowsSections)
        {
            return;
        }

        var list = item.ReadFirst ? ReadFirstList : OtherList;
        Dispatcher.BeginInvoke(
            DispatcherPriority.Loaded,
            new Action(() => (list.ItemContainerGenerator.ContainerFromItem(item) as FrameworkElement)?.BringIntoView()));
    }

    private void BringRunningStepIntoView()
    {
        if (!_viewModel.IsRunning)
        {
            return;
        }

        var steps = _viewModel.Steps;
        for (var i = 0; i < steps.Count; i++)
        {
            if (steps[i].State == BatchStepState.Running)
            {
                (StepList.ItemContainerGenerator.ContainerFromIndex(i) as FrameworkElement)?.BringIntoView();
                return;
            }
        }
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (!_viewModel.CanClose)
        {
            e.Cancel = true;
        }
    }

    /// <summary>Esc: Anuluj w potwierdzeniu, „Nie” przy pytaniu o punkt przywracania, Zamknij w wyniku, w trakcie postępu ignorowany.</summary>
    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            _viewModel.HandleEscape();
        }
    }

    /// <summary>Krzyżyk: zamknięcie przez Closing (w potwierdzeniu = Anuluj, bo zgoda jest tylko po przycisku głównym).</summary>
    private void OnCloseClick(object sender, RoutedEventArgs e) => SystemCommands.CloseWindow(this);
}
