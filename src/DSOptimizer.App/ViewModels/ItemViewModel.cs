using System;
using System.Collections.Generic;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DSOptimizer.Core.Catalog;
using DSOptimizer.Core.Gui;
using DSOptimizer.Core.Localization;
using DSOptimizer.Core.Model;

namespace DSOptimizer.App.ViewModels;

/// <summary>
/// Jedna pozycja katalogu: teksty wiersza i panelu szczegółów, stan z detekcji, zaznaczenie do operacji zbiorczej
/// (<see cref="IsSelected"/> – to NIE jest stan) i polecenia aktywne wg <see cref="GuiRules"/> i braku operacji w toku.
/// </summary>
public sealed class ItemViewModel : ObservableObject
{
    public static string CheckingText => L.T("Sprawdzanie…");

    public static string SettingsSection => L.T("Ustawienia");

    public static string ActionsSection => L.T("Akcje");

    private readonly MainViewModel _owner;
    private DetectionState? _state;
    private DetectionState? _knownState;
    private bool _isChecking;
    private RebootPendingKind? _pendingReboot;
    private bool _isSelected;

    public ItemViewModel(TweakDefinition definition, MainViewModel owner)
    {
        Definition = definition;
        _owner = owner;
        _isChecking = definition.Kind == TweakKind.Tweak;
        ExecuteCommand = new AsyncRelayCommand(() => _owner.RunAsync(this, GuiOperation.Execute), () => !_owner.IsBusy && GuiRules.CanExecute(Definition));
    }

    public TweakDefinition Definition { get; }

    public string Id => Definition.Id;

    public string Title => Definition.Title;

    public string Description => Definition.Description;

    /// <summary>Jedyny opis pozycji: pole pod faktami w panelu szczegółów, podpowiedź tytułu wiersza i opis wiersza dla czytnika ekranu.</summary>
    public string Summary => Definition.Summary;

    /// <summary>Nazwa kategorii pozycji (nagłówek sekcji akcji i paneli na stronie „Naprawy i narzędzia”).</summary>
    public string CategoryName => GuiText.CategoryName(Definition.Category);

    /// <summary>Nazwa grupy tematycznej z katalogu; null, gdy pozycja nie ma grupy albo grupa jest nieznana w jej kategorii.</summary>
    public string? GroupName => Definition.Group is { } group && CatalogGroups.IsKnown(Definition.Category, group)
        ? GuiText.GroupName(Definition.Category, group)
        : null;

    /// <summary>Nagłówek grupy w wynikach wyszukiwania: „Kategoria · grupa”, a bez grupy sama kategoria.</summary>
    public string ResultsHeader => GroupName is { } group ? $"{CategoryName} · {group}" : CategoryName;

    /// <summary>Grupa tematyczna w liście kategorii (ustawia <see cref="CategoryViewModel"/> przy <see cref="CategoryListGrouping.CatalogGroups"/>); inaczej null.</summary>
    public ListGroupViewModel? ListGroup { get; internal set; }

    /// <summary>Tylko realna szkoda (trójkąt w panelu); reszta jest w <see cref="Notes"/>.</summary>
    public IReadOnlyList<string> Warnings => Definition.Warnings;

    /// <summary>Uwagi zwykłym tekstem pod ostrzeżeniami.</summary>
    public IReadOnlyList<string> Notes => ItemFacts.Notes(Definition);

    /// <summary>Tabela „Szczegółów technicznych”: „Gdzie”, „Zmiana”, „Cofnięcie”, „Identyfikator”.</summary>
    public IReadOnlyList<SeriesFact> TechnicalFacts => TechnicalDetails.For(Definition);

    public RiskLevel Risk => Definition.Risk;

    public string RiskName => GuiText.RiskName(Definition.Risk);

    /// <summary>Podpowiedź i nazwa dla czytnika ekranu wskaźnika ryzyka w wierszu i w panelu: „Ryzyko: bezpieczne”.</summary>
    public string RiskToolTip => GuiText.RiskToolTip(Definition.Risk);

    /// <summary>Pozycja z <c>suggested</c> w katalogu: tylko oznaczenie; zaznacza ją dopiero przycisk „Zaznacz sugerowane”; nic nie zaznacza się samo.</summary>
    public bool IsSuggested => Definition.Suggested;

    /// <summary>Sugerowana i obsługiwana w tym systemie: słowo „Sugerowane” z podpowiedzią w wierszu i dopisek w <see cref="AutomationName"/>.</summary>
    public bool ShowsSuggested => IsSuggested && KnownState != DetectionState.NotSupported;

    /// <summary>Słowa w wierszu przed kreskami ryzyka: „Sugerowane · Ostrożnie”.</summary>
    public string RowWords => ItemFacts.RowWords(ShowsSuggested, Risk);

    /// <summary><see cref="RowWords"/> w wąskiej liście: przy sugerowanej bez słowa ryzyka, które mówią też kreski obok.</summary>
    public string RowWordsNarrow => ShowsSuggested ? ItemFacts.RowWords(suggested: true, RiskLevel.Safe) : RowWords;

    public bool HasEditions => EditionsText is not null;

    /// <summary>Linia „Działa w edycjach: …” w panelu szczegółów; null, gdy pozycja nie ma ograniczenia <c>editions</c>.</summary>
    public string? EditionsText => Definition.Editions is { } editions ? GuiText.EditionsLine(editions) : null;

    public bool IsTweak => Definition.Kind == TweakKind.Tweak;

    /// <summary>
    /// Pozycję da się zaznaczyć do serii: tweak, którego ten system nie odrzucił. Bez pola wyboru jest też „Nieobsługiwane w tym systemie”,
    /// tak jak w Aplikacjach, Autostarcie i Instalacji.
    /// </summary>
    public bool CanSelect => IsTweak && KnownState != DetectionState.NotSupported;

    public bool IsExecutable => Definition.Kind is TweakKind.Action or TweakKind.Panel;

    /// <summary>Sekcja na stronie kategorii bez grup tematycznych: tweaki w „Ustawieniach”, akcje i panele w „Akcjach”.</summary>
    public ListSection Section => new(IsTweak ? SettingsSection : ActionsSection, SectionNote);

    /// <summary>Sekcja na stronie „Naprawy i narzędzia”: tweaki na górze bez nagłówka, akcje i panele pod nazwą swojej kategorii.</summary>
    public ListSection ServiceSection => IsTweak ? ListSection.Untitled : new(CategoryName, SectionNote);

    /// <summary>Brak cofania akcji mówi raz nagłówek sekcji, a nie każdy wiersz; panele tylko otwierają okna, więc ich sekcja dopisku nie ma.</summary>
    private string? SectionNote => Definition.Kind == TweakKind.Action ? GuiText.ActionSectionNote : null;

    public DetectionState? State => _state;

    /// <summary>
    /// Ostatni stan z detekcji; w trakcie ponownego sprawdzania („Sprawdzanie…”, <see cref="State"/> = null) zostaje
    /// poprzedni. Na nim liczą się wygląd wiersza i fakty w panelu, widoczność przy filtrze ryzyka, „Ukryte przez filtr” i licznik w menu – inaczej
    /// „Odśwież” chowałby na chwilę pozycje zastosowane na tym komputerze, przestawiał bieżącą pozycję i zmieniał wysokość wierszy.
    /// </summary>
    public DetectionState? KnownState => _knownState;

    public string StateText => _isChecking ? CheckingText : GuiText.StateName(_state);

    /// <summary>
    /// Drugi wiersz pozycji na liście; widoczny tylko przy <see cref="HasRowSubtitle"/>. „Sprawdzanie…” tylko przed pierwszym wynikiem,
    /// przy ponownym sprawdzaniu zostaje poprzedni podpis.
    /// </summary>
    public string RowSubtitle
    {
        get
        {
            if (Definition.Kind == TweakKind.Panel)
            {
                return L.T("Otwiera okno systemowe");
            }

            if (Definition.Kind == TweakKind.Action)
            {
                return _pendingReboot is null ? string.Empty : L.T("Czeka na restart");
            }

            if (Id == GuiNav.SystemProtectionId && _pendingReboot is null && _knownState == DetectionState.NotApplied)
            {
                return L.T("Wyłączona – punkty przywracania nie powstają");
            }

            return _knownState is null ? StateText : GuiText.ItemRowSubtitle(GuiText.StateName(_knownState), _pendingReboot);
        }
    }

    /// <summary>
    /// Podpis pod tytułem tylko wtedy, gdy mówi coś ponad domyślne „Niezastosowane”: inny stan, pierwsze sprawdzanie, czekanie na restart,
    /// wyłączona „Ochrona systemu” i rodzaj panelu. Akcja bez czekania na restart go nie ma.
    /// </summary>
    public bool HasRowSubtitle => Definition.Kind switch
    {
        TweakKind.Panel => true,
        TweakKind.Action => _pendingReboot is not null,
        _ => _pendingReboot is not null || _knownState != DetectionState.NotApplied || Id == GuiNav.SystemProtectionId,
    };

    /// <summary>Co z journala czeka na restart dla tej pozycji (null: nic); ustawia <see cref="MainViewModel"/> po każdym odczycie oczekiwania.</summary>
    public RebootPendingKind? PendingReboot
    {
        get => _pendingReboot;
        set
        {
            if (SetProperty(ref _pendingReboot, value))
            {
                OnPropertyChanged(nameof(RowSubtitle));
                OnPropertyChanged(nameof(HasRowSubtitle));
                OnPropertyChanged(nameof(AutomationName));
                OnPropertyChanged(nameof(FactsText));
                OnPropertyChanged(nameof(SelectHint));
                if (_isSelected)
                {
                    _owner.RefreshSelection();
                }
            }
        }
    }

    /// <summary>
    /// Nazwa wiersza listy dla czytnika ekranu (kontener wiersza; bez niej czytnik przeczytałby nazwę typu). Stan jest w niej zawsze, także
    /// „Niezastosowane”, którego na liście nie widać, i „Sprawdzanie…” przy każdym sprawdzaniu.
    /// </summary>
    public string AutomationName => GuiText.ItemRowName(
        Title,
        Definition.Kind == TweakKind.Action
            ? _pendingReboot is null ? L.T("Bez cofania") : $"{L.T("Bez cofania")}, {RowSubtitle}"
            : _isChecking ? StateText : RowSubtitle,
        ShowsSuggested);

    /// <summary>Opis wiersza dla czytnika ekranu (<c>AutomationProperties.HelpText</c> kontenera): to samo co podpowiedź tytułu.</summary>
    public string AutomationHelpText => Summary;

    /// <summary>Nazwa ryzyka z <see cref="GuiText.RiskName"/> wielką literą: początek wiersza faktów pod tytułem panelu.</summary>
    public string DetailRiskText => GuiText.RiskLabel(Risk);

    /// <summary>
    /// Fakty niedomyślne po ryzyku i kreskach: „ · Zaznaczona · Wymaga restartu”; pusty, gdy ryzyko jest jedynym faktem. Przed kropką stoi
    /// twarda spacja, żeby zawinięty wiersz nie zaczynał się od kropki.
    /// </summary>
    public string FactsText
    {
        get
        {
            var toUndo = GuiRules.CanUndo(Definition, KnownState, PendingReboot) && !GuiRules.CanApply(Definition, KnownState);
            var line = ItemFacts.PanelLine(Definition, IsSelected, toUndo, KnownState, PendingReboot);
            return line.Length == 0 ? string.Empty : (" · " + line).Replace(" · ", "\u00A0· ");
        }
    }

    /// <summary>Zaznaczenie do serii (dwuklik wiersza tweaka, Spacja albo pole wyboru; krawędź w kolorze akcentu). Przeżywa zmianę kategorii, a znika, gdy pozycji nie da się zaznaczyć (<see cref="CanSelect"/>).</summary>
    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (SetProperty(ref _isSelected, value && CanSelect))
            {
                OnPropertyChanged(nameof(FactsText));
                _owner.RefreshSelection();
            }
        }
    }

    /// <summary>Podpowiedź pola wyboru: co da zaznaczenie przy bieżącym stanie.</summary>
    public string SelectHint => GuiText.SelectHint(CanApplyNow, CanUndoNow);

    private bool CanApplyNow => IsTweak && GuiRules.CanApply(Definition, State);

    private bool CanUndoNow => IsTweak && GuiRules.CanUndo(Definition, State, PendingReboot);

    public IAsyncRelayCommand ExecuteCommand { get; }

    /// <summary>Nazwa ▶ w wierszu dla czytnika ekranu: sam trójkąt nie mówi, co uruchamia.</summary>
    public string RunButtonName => L.F("Uruchom: {0}", Title);

    public void SetChecking()
    {
        if (!IsTweak)
        {
            return;
        }

        _isChecking = true;
        _state = null;
        Changed();
    }

    public void SetState(DetectionState state)
    {
        _isChecking = false;
        _state = state;
        _knownState = state;
        if (!CanSelect)
        {
            IsSelected = false;
        }

        Changed();
    }

    /// <summary>Pozycja, której stan nie dotarł (np. błąd detekcji) – nie zostaje na zawsze w „Sprawdzanie…”.</summary>
    public void SettleIfChecking()
    {
        if (_isChecking)
        {
            SetState(DetectionState.Unknown);
        }
    }

    public void RefreshCommands()
    {
        ExecuteCommand.NotifyCanExecuteChanged();
    }

    private void Changed()
    {
        OnPropertyChanged(nameof(State));
        OnPropertyChanged(nameof(KnownState));
        OnPropertyChanged(nameof(StateText));
        OnPropertyChanged(nameof(CanSelect));
        OnPropertyChanged(nameof(RowSubtitle));
        OnPropertyChanged(nameof(HasRowSubtitle));
        OnPropertyChanged(nameof(ShowsSuggested));
        OnPropertyChanged(nameof(RowWords));
        OnPropertyChanged(nameof(RowWordsNarrow));
        OnPropertyChanged(nameof(AutomationName));
        OnPropertyChanged(nameof(FactsText));
        OnPropertyChanged(nameof(SelectHint));
        RefreshCommands();
        if (_isSelected)
        {
            _owner.RefreshSelection();
        }

        // „Sprawdzanie…” nie zmienia KnownState, więc widoczność i liczniki zostają do nadejścia prawdziwego stanu.
        if (_state is not null)
        {
            _owner.OnItemStateChanged(this);
        }
    }
}
