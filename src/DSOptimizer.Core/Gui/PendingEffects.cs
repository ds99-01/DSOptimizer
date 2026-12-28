using System;
using System.Collections.Generic;
using System.Linq;
using DSOptimizer.Core.Engine;
using DSOptimizer.Core.Model;

namespace DSOptimizer.Core.Gui;

/// <summary>
/// Zmiany z tego uruchomienia programu, których skutek czeka na restart Eksploratora albo ponowne zalogowanie (baner nad listą).
/// Dla pozycji pamięta kierunek pierwszej czekającej zmiany: ten sam kierunek niczego nie zmienia, przeciwny usuwa wpis,
/// bo zastosowanie i cofnięcie przed restartem się znoszą. Wyjątek: pozycja, która na początku była zastosowana częściowo. Ani pełne
/// zastosowanie, ani cofnięcie nie wraca wtedy do stanu sprzed zmian, więc wpis zostaje do restartu.
/// Restartu Eksploratora poza programem (np. z Menedżera zadań) klasa nie widzi: wpis zostaje, a późniejsze cofnięcie go usuwa,
/// choć samo też czeka na restart; mówi o tym wtedy tylko linia dziennika. Klasa nie jest bezpieczna wątkowo: wołać na wątku UI.
/// </summary>
public sealed class PendingEffects
{
    /// <summary>Akcja katalogu, która uruchamia ponownie Eksploratora.</summary>
    public const string RestartExplorerId = "tools.restart-explorer";

    // Kierunek pierwszej zmiany; null = zmiana od stanu częściowego, której przeciwny kierunek nie znosi.
    private readonly Dictionary<string, GuiOperation?> _explorer = new(StringComparer.Ordinal);
    private readonly Dictionary<string, GuiOperation?> _signIn = new(StringComparer.Ordinal);

    public int ExplorerCount => _explorer.Count;

    public int SignInCount => _signIn.Count;

    /// <summary>Nanosi wynik operacji; raport odmowy (bez wyniku silnika) niczego nie zmienia.</summary>
    public void Apply(GuiOperationReport report)
    {
        if (report is null)
        {
            throw new ArgumentNullException(nameof(report));
        }

        var results = report.Batch?.Results ?? (report.Result is { } single ? new[] { single } : Array.Empty<TweakResult>());
        foreach (var result in results.Where(result => result.IsSuccess))
        {
            if (result.Outcome == TweakOutcome.Executed && string.Equals(result.TweakId, RestartExplorerId, StringComparison.Ordinal))
            {
                _explorer.Clear();
            }
            else if (result.EffectAfter is { } effect)
            {
                var fromPartial = report.PartialBefore.Contains(result.TweakId, StringComparer.Ordinal);
                Track(effect == EffectAfter.ExplorerRestart ? _explorer : _signIn, result.TweakId, fromPartial ? null : report.Operation);
            }
        }
    }

    private static void Track(Dictionary<string, GuiOperation?> waiting, string id, GuiOperation? operation)
    {
        if (operation is null || !waiting.TryGetValue(id, out var first))
        {
            waiting[id] = operation;
        }
        else if (first is not null && first != operation)
        {
            waiting.Remove(id);
        }
    }
}
