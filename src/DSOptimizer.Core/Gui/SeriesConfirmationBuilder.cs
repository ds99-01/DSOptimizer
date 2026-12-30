using System;
using System.Collections.Generic;
using System.Linq;
using DSOptimizer.Core.Abstractions;
using DSOptimizer.Core.Apps;
using DSOptimizer.Core.Autostart;
using DSOptimizer.Core.Localization;
using DSOptimizer.Core.Model;
using DSOptimizer.Core.Operations;

namespace DSOptimizer.Core.Gui;

/// <summary>Składa <see cref="SeriesConfirmation"/> z definicji pozycji i podglądu zmian (teksty przez <see cref="L"/>, bez WPF).</summary>
internal static class SeriesConfirmationBuilder
{
    private const string Component = "Gui";

    /// <param name="operation">Apply, Undo albo Execute (Execute tylko dla pojedynczej pozycji).</param>
    /// <param name="tweaks">Pozycje okna (dla pojedynczej dokładnie jedna).</param>
    /// <param name="isSeries">True = nagłówki serii („Zastosuj zaznaczone”), false = pojedyncza pozycja.</param>
    /// <param name="restorePointEnabled">Ustawienie „Utwórz punkt przywracania” (liczy się tylko dla Apply).</param>
    /// <param name="protectionEnabled">Ochrona systemu włączona; null = nie wiadomo (liczy się tylko dla Apply z włączonym punktem).</param>
    /// <param name="userName">Nazwa konta dla pozycji scope=user; null/biały znak = „bieżące konto”.</param>
    /// <param name="preview">Podgląd zmian pozycji (czyta rejestr i usługi); wyjątek daje wiersz „Szczegóły”.</param>
    /// <param name="log">Dziennik, do którego trafia ostrzeżenie o niedostępnym podglądzie.</param>
    public static SeriesConfirmation Build(
        GuiOperation operation,
        IReadOnlyList<TweakDefinition> tweaks,
        bool isSeries,
        bool restorePointEnabled,
        bool? protectionEnabled,
        string? userName,
        Func<TweakDefinition, IReadOnlyList<PlannedChange>> preview,
        ILog log)
    {
        var createsRestorePoint = operation == GuiOperation.Apply && restorePointEnabled;
        var operationName = GuiText.OperationName(operation);
        var title = isSeries ? (operation == GuiOperation.Apply ? L.T("Zastosuj zaznaczone") : L.T("Cofnij zaznaczone")) : operationName;
        var subtitle = isSeries ? L.P("{0} pozycja", "{0} pozycje", "{0} pozycji", tweaks.Count) : tweaks[0].Title;
        var primary = isSeries ? $"{operationName} ({tweaks.Count})" : operationName;
        var mixedScope = isSeries && tweaks.Any(tweak => tweak.Scope == TweakScope.User) && tweaks.Any(tweak => tweak.Scope != TweakScope.User);
        var items = tweaks.Select(tweak => BuildItem(tweak, operation, isSeries, mixedScope ? AccountNote(tweak, userName) : null, preview, log)).ToList();
        var facts = BuildFacts(operation, tweaks, isSeries, restorePointEnabled, protectionEnabled, userName);
        return new SeriesConfirmation(operation, title, subtitle, facts, items, primary, createsRestorePoint) { HasSections = isSeries };
    }

    /// <summary>
    /// Czy przed serią powstanie punkt przywracania. Liczy się ochrona systemu sprzed serii: punkt powstaje przed pierwszą zmianą, więc
    /// zaznaczona pozycja „Ochrona systemu” niczego tu nie zmienia.
    /// </summary>
    private static SeriesFact RestorePointFact(bool restorePointEnabled, bool? protectionEnabled)
    {
        var name = L.T("Punkt przywracania");
        if (!restorePointEnabled)
        {
            return new SeriesFact(name, L.T("Nie – wyłączony w Ustawieniach"));
        }

        return protectionEnabled switch
        {
            false => new SeriesFact(name, L.T("Nie powstanie – ochrona systemu jest wyłączona")) { Hint = GuiText.TurnOnProtectionHint },
            null => new SeriesFact(name, AppsPageText.RestorePointUnknown),
            _ => new SeriesFact(name, L.T("Program spróbuje go utworzyć przed pierwszą zmianą")),
        };
    }

    private static List<SeriesFact> BuildFacts(
        GuiOperation operation,
        IReadOnlyList<TweakDefinition> tweaks,
        bool isSeries,
        bool restorePointEnabled,
        bool? protectionEnabled,
        string? userName)
    {
        var facts = new List<SeriesFact>();
        if (operation == GuiOperation.Apply)
        {
            facts.Add(RestorePointFact(restorePointEnabled, protectionEnabled));
        }
        else if (operation == GuiOperation.Undo)
        {
            facts.Add(new SeriesFact(L.T("Punkt przywracania"), L.T("Nie – cofanie go nie tworzy")));
        }

        if (operation != GuiOperation.Execute)
        {
            facts.Add(new SeriesFact(L.T("Restart"), RestartText(tweaks, isSeries)));
        }

        if (operation == GuiOperation.Execute)
        {
            facts.Add(new SeriesFact(L.T("Cofanie"), L.T("Niemożliwe – akcji nie da się cofnąć")));
        }
        else if (operation == GuiOperation.Apply)
        {
            var irreversible = tweaks.Where(tweak => !tweak.Reversible).Select(tweak => tweak.Title).ToList();
            facts.Add(new SeriesFact(
                L.T("Cofanie"),
                irreversible.Count == 0 ? L.T("Możliwe dla wszystkich, z historii zmian") : L.F("Niemożliwe dla: {0}", string.Join("; ", irreversible))));
        }

        // Akcja całego komputera nie potrzebuje zakresu; akcja konta (dziś takiej nie ma) musi powiedzieć, czyjego.
        if (operation != GuiOperation.Execute || tweaks.Any(tweak => tweak.Scope == TweakScope.User))
        {
            facts.Add(new SeriesFact(L.T("Zakres"), ScopeText(tweaks, userName)));
        }

        // Cofnięcie zdejmuje napis o organizacji, a jedna pozycja mówi o nim sama (OwnFacts).
        if (operation == GuiOperation.Apply && isSeries)
        {
            var settings = tweaks.Count(tweak => tweak.OrganizationNotice == OrganizationNotice.Settings);
            if (settings > 0)
            {
                facts.Add(new SeriesFact(L.T("Ustawienia Windows"), L.F("pojawi się napis o zarządzaniu przez organizację ({0})", ChangeCount(settings))));
            }

            var edge = tweaks.Count(tweak => tweak.OrganizationNotice == OrganizationNotice.Edge);
            if (edge > 0)
            {
                facts.Add(new SeriesFact(
                    "Microsoft Edge", L.F("traktuje zmienione ustawienia jako narzucone przez organizację i nie pozwala ich zmienić ({0})", ChangeCount(edge))));
            }
        }

        return facts;
    }

    private static string ChangeCount(int count) => L.P("{0} zmiana", "{0} zmiany", "{0} zmian", count);

    /// <summary>
    /// Czy trzeba uruchomić komputer ponownie, a gdy nie, ile zmian serii widać dopiero po restarcie Eksploratora albo ponownym zalogowaniu.
    /// Restart komputera obejmuje oba, więc przy nim dopisku nie ma. Dla jednej pozycji mówi to jej uwaga (<see cref="OwnFacts"/>).
    /// </summary>
    private static string RestartText(IReadOnlyList<TweakDefinition> tweaks, bool isSeries)
    {
        var reboots = tweaks.Count(tweak => tweak.RequiresReboot);
        if (reboots > 0)
        {
            // Polski tekst dla 1 i dla 2+ jest ten sam („pozycji”), więc 1 ma własny klucz – po angielsku „1 item”, nie „1 items”.
            return reboots == 1
                ? L.T("Wymagany dla 1 pozycji")
                : L.P("Wymagany dla {0} pozycji", "Wymagany dla {0} pozycji", "Wymagany dla {0} pozycji", reboots);
        }

        var parts = new List<string> { L.T("Niepotrzebny") };
        var explorer = tweaks.Count(tweak => tweak.EffectAfter == EffectAfter.ExplorerRestart);
        if (isSeries && explorer > 0)
        {
            parts.Add(L.P("{0} zmianę widać po restarcie Eksploratora", "{0} zmiany widać po restarcie Eksploratora", "{0} zmian widać po restarcie Eksploratora", explorer));
        }

        var signIn = tweaks.Count(tweak => tweak.EffectAfter == EffectAfter.SignIn);
        if (isSeries && signIn > 0)
        {
            parts.Add(L.P("{0} zmianę widać po ponownym zalogowaniu", "{0} zmiany widać po ponownym zalogowaniu", "{0} zmian widać po ponownym zalogowaniu", signIn));
        }

        return string.Join("; ", parts);
    }

    private static string ScopeText(IReadOnlyList<TweakDefinition> tweaks, string? userName)
    {
        var user = tweaks.Count(tweak => tweak.Scope == TweakScope.User);
        var machine = tweaks.Count - user;
        if (user == 0)
        {
            return L.T("tylko cały komputer");
        }

        if (string.IsNullOrWhiteSpace(userName))
        {
            return machine == 0 ? L.T("bieżące konto") : L.F("{0} dla bieżącego konta, {1} dla całego komputera", user, machine);
        }

        return machine == 0 ? L.F("konto {0}", userName) : L.F("{0} dla konta {1}, {2} dla całego komputera", user, userName, machine);
    }

    /// <summary>
    /// Opis, uwagi i ostrzeżenia mówią o zastosowaniu, więc przy cofaniu zostają tylko ostrzeżenia z <see cref="TweakDefinition.UndoWarnings"/>
    /// i zdania prawdziwe w obie strony (<see cref="OwnFacts"/>).
    /// </summary>
    /// <param name="accountNote">Czyja jest pozycja; null, gdy cała seria ma jeden zakres i wystarcza fakt „Zakres”.</param>
    private static SeriesItem BuildItem(
        TweakDefinition tweak,
        GuiOperation operation,
        bool isSeries,
        string? accountNote,
        Func<TweakDefinition, IReadOnlyList<PlannedChange>> preview,
        ILog log)
    {
        var undo = operation == GuiOperation.Undo;
        var warnings = undo ? tweak.Warnings.Where((_, index) => tweak.UndoWarnings.Contains(index + 1)).ToList() : tweak.Warnings.ToList();
        var notes = undo ? Array.Empty<string>() : tweak.Notes;
        var readFirst = undo ? warnings.Count > 0 : tweak.Risk != RiskLevel.Safe || warnings.Count > 0 || (operation == GuiOperation.Apply && !tweak.Reversible);
        var ownFacts = OwnFacts(tweak, operation, accountNote);
        return new SeriesItem(
            tweak.Id,
            tweak.Title,
            tweak.Risk,
            undo ? string.Empty : tweak.Summary,
            isSeries ? notes : notes.Concat(ownFacts).ToList(),
            warnings,
            BuildTechnical(tweak, operation, preview, log))
        {
            ReadFirst = readFirst,
            OwnFacts = isSeries ? ownFacts : Array.Empty<string>(),
            DescriptionFirst = isSeries && readFirst && operation == GuiOperation.Apply && warnings.Count == 0 && notes.Count == 0,
        };
    }

    /// <summary>
    /// Zdania o jednej pozycji, które fakty serii tylko liczą. Jedyna pozycja okna ma je wśród uwag. Napis o organizacji tylko przy
    /// zastosowaniu, bo cofnięcie go zdejmuje.
    /// </summary>
    private static List<string> OwnFacts(TweakDefinition tweak, GuiOperation operation, string? accountNote)
    {
        var facts = new List<string>();
        if (accountNote is not null)
        {
            facts.Add(accountNote);
        }

        if (operation == GuiOperation.Apply && tweak.OrganizationNotice is { } notice)
        {
            facts.Add(ItemFacts.OrganizationNote(notice));
        }

        if (tweak.RequiresReboot)
        {
            facts.Add(L.T("Zadziała po ponownym uruchomieniu."));
        }
        else if (tweak.EffectAfter is { } effect)
        {
            facts.Add(GuiText.EffectNote(effect));
        }

        return facts;
    }

    private static string AccountNote(TweakDefinition tweak, string? userName)
        => tweak.Scope != TweakScope.User
            ? AutostartText.AllAccountsWarning
            : string.IsNullOrWhiteSpace(userName) ? L.T("Dotyczy bieżącego konta.") : L.F("Dotyczy konta {0}.", userName);

    private static List<SeriesFact> BuildTechnical(
        TweakDefinition tweak,
        GuiOperation operation,
        Func<TweakDefinition, IReadOnlyList<PlannedChange>> preview,
        ILog log)
    {
        var technical = new List<SeriesFact>();
        try
        {
            foreach (var change in preview(tweak))
            {
                switch (operation)
                {
                    case GuiOperation.Execute:
                        technical.Add(new SeriesFact(L.T("Polecenie"), change.Description));
                        break;
                    case GuiOperation.Undo:
                        technical.Add(new SeriesFact(L.T("Gdzie"), change.Description));
                        technical.Add(new SeriesFact(L.T("Zmiana"), L.T("przywrócenie stanu sprzed zmiany z historii")));
                        break;
                    default:
                        technical.Add(new SeriesFact(L.T("Gdzie"), change.Description));
                        technical.Add(new SeriesFact(L.T("Zmiana"), L.F("{0} na {1}", change.Current, change.Target)));
                        break;
                }
            }
        }
        catch (Exception ex)
        {
            log.Warn(Component, L.F("Podgląd zmian {0} niedostępny: {1}", tweak.Id, ex.Message));
            return new List<SeriesFact> { new(L.T("Szczegóły"), L.F("niedostępne: {0}", ex.Message)) };
        }

        return technical;
    }
}
