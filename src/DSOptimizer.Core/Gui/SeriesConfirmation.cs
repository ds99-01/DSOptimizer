using System.Collections.Generic;
using DSOptimizer.Core.Model;

namespace DSOptimizer.Core.Gui;

/// <summary>Jeden wiersz „nazwa – wartość” okna potwierdzenia (fakty serii albo szczegóły techniczne pozycji).</summary>
public sealed record SeriesFact(string Name, string Value)
{
    /// <summary>Szary wiersz pod wartością: co z tym zrobić; null = bez niego.</summary>
    public string? Hint { get; init; }
}

/// <summary>Pozycja okna potwierdzenia: opis dla człowieka (pusty, gdy nie mówi nic ponad fakty okna), uwagi, ostrzeżenia z katalogu i szczegóły techniczne z podglądu zmian.</summary>
public sealed record SeriesItem(
    string Id,
    string Title,
    RiskLevel Risk,
    string Summary,
    IReadOnlyList<string> Notes,
    IReadOnlyList<string> Warnings,
    IReadOnlyList<SeriesFact> Technical)
{
    /// <summary>
    /// Pozycja do przeczytania przed zgodą: ryzyko inne niż „Bezpieczne”, jakiekolwiek ostrzeżenie albo zastosowanie bez możliwości cofnięcia.
    /// Przy cofaniu tylko pozycja z ostrzeżeniem o skutku cofnięcia (<see cref="TweakDefinition.UndoWarnings"/>).
    /// Okno z sekcjami (<see cref="SeriesConfirmation.HasSections"/>) nie może jej pokazać wśród „Pozostałych”.
    /// </summary>
    public bool ReadFirst { get; init; }

    /// <summary>
    /// Zdania o tej pozycji, które fakty serii tylko liczą: czyje konto, napis o organizacji, restart, Eksplorator, logowanie. Okno pokazuje je
    /// w rozwinięciu, osobno od <see cref="Notes"/>, żeby zwinięty wiersz nie urósł. Puste poza serią ustawień.
    /// </summary>
    public IReadOnlyList<string> OwnFacts { get; init; } = System.Array.Empty<string>();

    /// <summary>Pozycja <see cref="ReadFirst"/> przy zastosowaniu bez własnych ostrzeżeń i uwag: <see cref="Summary"/> widać od razu, a nie w rozwinięciu.</summary>
    public bool DescriptionFirst { get; init; }
}

/// <summary>
/// Model okna potwierdzenia serii albo pojedynczej pozycji (bez WPF): nagłówek, fakty wspólne dla całej operacji
/// i lista pozycji. <see cref="CreatesRestorePoint"/> = seria zaczyna się krokiem „Punkt przywracania” (Apply przy włączonym
/// punkcie, usuwanie wg reguły <c>AppRemovalEngine</c>).
/// </summary>
public sealed record SeriesConfirmation(
    GuiOperation Operation,
    string Title,
    string Subtitle,
    IReadOnlyList<SeriesFact> Facts,
    IReadOnlyList<SeriesItem> Items,
    string PrimaryText,
    bool CreatesRestorePoint)
{
    /// <summary>Ostrzeżenia całej serii pod faktami (trójkąt), np. brak cofania usunięcia; puste dla tweaków.</summary>
    public IReadOnlyList<string> Warnings { get; init; } = System.Array.Empty<string>();

    /// <summary>
    /// Punkt przywracania jest wymagany: bez niego seria pyta „Kontynuować bez punktu przywracania?” (usuwanie z programem Win32).
    /// Wtedy krok „Nie powstał” jest porażką (czerwony); w serii samych aplikacji ze Sklepu – ostrzeżeniem.
    /// </summary>
    public bool RestorePointRequired { get; init; }

    /// <summary>Seria ustawień: najpierw „Przeczytaj przed…” (<see cref="SeriesItem.ReadFirst"/>), potem „Pozostałe”. Bez tego jedna wspólna lista.</summary>
    public bool HasSections { get; init; }
}
