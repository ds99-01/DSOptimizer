using System;
using System.Collections.Generic;
using DSOptimizer.Core.Localization;
using DSOptimizer.Core.Model;

namespace DSOptimizer.Core.Gui;

/// <summary>Krótkie fakty o pozycji liczone z danych: słowa w wierszu listy, wiersz pod tytułem panelu i uwagi. Domyślnych faktów nie ma wcale.</summary>
public static class ItemFacts
{
    private const string Separator = " · ";

    /// <summary>Słowa po prawej stronie wiersza: „Sugerowane · Ostrożnie”. Ryzyko „bezpieczne” jest domyślne, więc go nie ma.</summary>
    public static string RowWords(bool suggested, RiskLevel risk)
    {
        var parts = new List<string>();
        if (suggested)
        {
            parts.Add(L.T("Sugerowane"));
        }

        if (risk != RiskLevel.Safe)
        {
            parts.Add(GuiText.RiskLabel(risk));
        }

        return string.Join(Separator, parts);
    }

    /// <summary>
    /// Fakty niedomyślne pod tytułem panelu, bez ryzyka (to okno pokazuje osobno, z kreskami): stan, zaznaczenie, restart albo moment skutku, brak cofania.
    /// Pusty tekst = nie ma czego mówić.
    /// </summary>
    /// <param name="item">Pozycja katalogu.</param>
    /// <param name="selected">Zaznaczona do serii.</param>
    /// <param name="toUndo">Zaznaczona pozycja trafi do „Cofnij”; bez <paramref name="selected"/> nie ma znaczenia.</param>
    /// <param name="state">Stan z detekcji; null = jeszcze nieznany albo pozycja bez stanu.</param>
    /// <param name="pending">Co czeka na restart. Wtedy „Wymaga restartu” znika, bo wiersz mówi już „Czeka na restart”.</param>
    public static string PanelLine(TweakDefinition item, bool selected, bool toUndo, DetectionState? state, RebootPendingKind? pending)
    {
        if (item is null)
        {
            throw new ArgumentNullException(nameof(item));
        }

        var parts = new List<string>();
        if (pending == RebootPendingKind.Undone)
        {
            // Detekcja widzi jeszcze stare ustawienie, więc stan wprowadzałby w błąd (jak w GuiText.ItemRowSubtitle).
            parts.Add(L.T("Cofnięta, czeka na restart"));
        }
        else
        {
            if (state is not null and not DetectionState.NotApplied)
            {
                parts.Add(GuiText.StateName(state));
            }

            if (pending is not null)
            {
                parts.Add(L.T("Czeka na restart"));
            }
        }

        if (selected)
        {
            parts.Add(toUndo ? L.T("Zaznaczona do cofnięcia") : L.T("Zaznaczona"));
        }

        if (item.RequiresReboot && pending is null)
        {
            parts.Add(L.T("Wymaga restartu"));
        }

        if (item.EffectAfter is { } effect)
        {
            parts.Add(effect switch
            {
                EffectAfter.ExplorerRestart => L.T("Efekt po restarcie Eksploratora"),
                EffectAfter.SignIn => L.T("Efekt po ponownym zalogowaniu"),
                _ => throw new ArgumentOutOfRangeException(nameof(item), effect, null),
            });
        }

        if (item.Kind == TweakKind.Action || (item.Kind == TweakKind.Tweak && !item.Reversible))
        {
            parts.Add(L.T("Bez cofania"));
        }

        return string.Join(Separator, parts);
    }

    /// <summary>Uwagi pozycji, a na końcu stałe zdanie o organizacji, gdy pozycja ma <see cref="TweakDefinition.OrganizationNotice"/>.</summary>
    public static IReadOnlyList<string> Notes(TweakDefinition item)
    {
        if (item is null)
        {
            throw new ArgumentNullException(nameof(item));
        }

        return item.OrganizationNotice is { } notice ? new List<string>(item.Notes) { OrganizationNote(notice) } : item.Notes;
    }

    /// <summary>Stałe zdanie o organizacji przy jednej pozycji.</summary>
    public static string OrganizationNote(OrganizationNotice notice) => notice switch
    {
        OrganizationNotice.Settings => L.T("W Ustawieniach pojawi się napis, że niektórymi ustawieniami zarządza organizacja."),
        OrganizationNotice.Edge => L.T("Edge traktuje te ustawienia jako narzucone przez organizację i nie pozwala ich zmienić."),
        _ => throw new ArgumentOutOfRangeException(nameof(notice), notice, null),
    };
}
