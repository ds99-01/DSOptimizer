using System;
using System.Collections.Generic;
using System.Linq;
using DSOptimizer.Core.Localization;
using DSOptimizer.Core.Model;

namespace DSOptimizer.Core.Catalog;

/// <summary>
/// Pozycje usunięte z katalogu, które mogły zastosować wydane wersje. Służą tylko do cofnięcia: Historia zmian oraz <c>--undo</c>
/// i <c>--detect</c>. Nie ma ich na liście, w seriach ani w <c>--apply</c>. <c>Summary</c> = zdanie pod wpisem w Historii zmian.
/// </summary>
public static class RetiredTweaks
{
    /// <summary>Liczone przy każdym odczycie, bo teksty zależą od języka.</summary>
    public static IReadOnlyList<TweakDefinition> All => new[] { GameDvrPolicy() };

    /// <summary>Id bez rozróżniania wielkości liter albo dawny alias; null = nie ma takiej wycofanej pozycji.</summary>
    public static TweakDefinition? Find(string id)
        => All.FirstOrDefault(tweak => string.Equals(tweak.Id, id, StringComparison.OrdinalIgnoreCase)
            || tweak.Aliases.Contains(id, StringComparer.OrdinalIgnoreCase));

    /// <summary>
    /// W wydaniach 4.0.0–4.0.9. Ścieżka, nazwa i wartości muszą zostać takie jak tam, bo po nich cofanie rozpoznaje wpis w journalu.
    /// Ryzyko „ostrożnie” wymusza okno potwierdzenia przed cofnięciem.
    /// </summary>
    private static TweakDefinition GameDvrPolicy() => new()
    {
        Id = "ux.game-dvr-policy",
        Aliases = new[] { "ux_gamedvr" },
        Category = "ux",
        Kind = TweakKind.Tweak,
        Title = L.T("Zablokuj nagrywanie i transmisję gier na całym komputerze"),
        Summary = L.T("Tej pozycji nie ma już w programie, bo według Microsoftu działa tylko w Windows 10. Zastosowaną zmianę nadal możesz cofnąć."),
        Risk = RiskLevel.Caution,
        Scope = TweakScope.Machine,
        Registry = new[]
        {
            new RegistryEntry
            {
                Path = @"HKLM\SOFTWARE\Policies\Microsoft\Windows\GameDVR",
                Name = "AllowGameDVR",
                Value = RegValue.FromDWord(0),
                Original = RegValue.Absent,
            },
        },
    };
}
