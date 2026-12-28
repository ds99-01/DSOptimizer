using System;
using System.Collections.Generic;

namespace DSOptimizer.Core.Repair;

/// <summary>Stan składnika Windows z <c>dism.exe /Online /English /Get-FeatureInfo</c>.</summary>
public enum DismFeatureState
{
    Enabled,

    /// <summary>Włączony, dokończy się po restarcie.</summary>
    EnablePending,

    /// <summary>Wyłączony, także „Disabled with Payload Removed” (pliki trzeba pobrać).</summary>
    Disabled,

    /// <summary>Wyłączany, dokończy się po restarcie.</summary>
    DisablePending,

    /// <summary>Brak linii stanu albo stan spoza listy; nigdy nie znaczy „włączony”.</summary>
    Unknown,
}

public static class DismFeatureInfo
{
    private const string StateLabel = "State";

    /// <summary>
    /// Stan z linii <c>State : …</c>. Etykiety i nazwy stanów są stałe tylko z <c>/English</c>, dlatego porównanie jest dosłowne,
    /// a każda inna treść to <see cref="DismFeatureState.Unknown"/>.
    /// </summary>
    public static DismFeatureState ParseState(IReadOnlyList<string> lines)
    {
        if (lines is null)
        {
            throw new ArgumentNullException(nameof(lines));
        }

        foreach (var line in lines)
        {
            var colon = line.IndexOf(':');
            if (colon < 0 || line.Substring(0, colon).Trim() != StateLabel)
            {
                continue;
            }

            return line.Substring(colon + 1).Trim() switch
            {
                "Enabled" => DismFeatureState.Enabled,
                "Enable Pending" => DismFeatureState.EnablePending,
                "Disabled" or "Disabled with Payload Removed" => DismFeatureState.Disabled,
                "Disable Pending" => DismFeatureState.DisablePending,
                _ => DismFeatureState.Unknown,
            };
        }

        return DismFeatureState.Unknown;
    }
}