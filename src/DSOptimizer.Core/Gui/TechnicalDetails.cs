using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DSOptimizer.Core.Localization;
using DSOptimizer.Core.Model;

namespace DSOptimizer.Core.Gui;

/// <summary>
/// Tabela „Szczegółów technicznych” z samej definicji, bez czytania systemu: „Gdzie”, „Zmiana”, „Cofnięcie”, „Identyfikator”.
/// Pierwsze trzy tylko wtedy, gdy opisują całą zmianę; inaczej zostaje sam identyfikator, a resztę mówi opis pozycji.
/// </summary>
public static class TechnicalDetails
{
    /// <summary>Najwięcej różnych kluczy rejestru, które tabela jeszcze pokazuje.</summary>
    private const int MaxPaths = 3;

    internal static string UndoName => L.T("Cofnięcie");

    public static IReadOnlyList<SeriesFact> For(TweakDefinition item)
    {
        if (item is null)
        {
            throw new ArgumentNullException(nameof(item));
        }

        var facts = new List<SeriesFact>();
        var keys = item.Registry
            .Where(entry => !entry.DetectOnly)
            .GroupBy(entry => entry.Path, StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (keys.Count + item.Services.Count > 0 && keys.Count <= MaxPaths && IsWholeChange(item))
        {
            foreach (var key in keys)
            {
                AddPlace(facts, key.Key, string.Join("; ", key.Select(ValueText)));
            }

            foreach (var service in item.Services)
            {
                var change = L.T("typ startu: Wyłączony");
                AddPlace(facts, L.F("usługa {0}", service.Name), service.Stop ? change + "; " + L.T("usługa zatrzymana") : change);
            }

            if (item.Reversible)
            {
                facts.Add(new SeriesFact(UndoName, UndoText(keys.Count > 0, item.Services.Count > 0)));
            }
        }

        facts.Add(new SeriesFact(L.T("Identyfikator"), item.Id));
        return facts;
    }

    /// <summary>
    /// Skrypt zmienia coś poza wpisami z definicji, dla typu startu innego niż „Wyłączony” nie ma nazwy, a tekst <c>localized</c> zależy
    /// od języka z chwili zapisu, więc tabela byłaby niepełna albo nieprawdziwa. Skrypt, który tylko odczytuje stan (detect), nie przeszkadza.
    /// </summary>
    private static bool IsWholeChange(TweakDefinition item)
        => item.Script?.Apply is null
            && item.Script?.Undo is null
            && !item.Registry.Any(entry => entry.Localized)
            && item.Services.All(service => service.StartType == ServiceStartType.Disabled);

    private static void AddPlace(List<SeriesFact> facts, string place, string change)
    {
        facts.Add(new SeriesFact(L.T("Gdzie"), place));
        facts.Add(new SeriesFact(L.T("Zmiana"), change));
    }

    private static string UndoText(bool registry, bool services)
    {
        var parts = new List<string>();
        if (registry)
        {
            parts.Add(L.T("przywraca stan sprzed zmiany"));
        }

        if (services)
        {
            parts.Add(L.T("przywraca poprzedni typ startu i uruchamia usługę, jeśli działała"));
        }

        return string.Join("; ", parts);
    }

    private static string ValueText(RegistryEntry entry)
    {
        var name = entry.Name.Length == 0 ? L.T("(wartość domyślna)") : entry.Name;
        return entry.Value.Exists ? name + " = " + DataText(entry.Value) : L.F("{0}: usunięta", name);
    }

    /// <summary>Liczby dziesiętnie, teksty w cudzysłowie (pusty tekst też jest wartością).</summary>
    private static string DataText(RegValue value) => value.Data switch
    {
        uint number => number.ToString(CultureInfo.InvariantCulture),
        ulong number => number.ToString(CultureInfo.InvariantCulture),
        string text => Quote(text),
        string[] texts => string.Join(", ", texts.Select(Quote)),
        byte[] bytes => BitConverter.ToString(bytes),
        _ => value.ToDisplayString(),
    };

    private static string Quote(string text) => "\"" + text + "\"";
}
