using System;
using System.Collections.Generic;
using DSOptimizer.Core.Abstractions;

namespace DSOptimizer.Core.Model;

/// <summary>
/// Reguła „kto jest zalogowany”: jedyny właściciel <c>explorer.exe</c> w sesji Windows, w której działa program – także przez Pulpit
/// zdalny i przy przełączonych użytkownikach. Od niej zależy, do czyjego profilu trafiają zmiany, więc brak pewności = <c>null</c>.
/// </summary>
public static class InteractiveSessionOwner
{
    /// <summary>
    /// SID jedynego właściciela explorer.exe w sesji użytkownika; null = nie da się ustalić (także gdy choć jeden
    /// Eksplorator tej sesji ma nieznanego właściciela).
    /// Sesja użytkownika to sesja procesu, bez zapasu z konsoli (tam może siedzieć ktoś inny). Tylko sesja 0 (usługa, PowerShell Direct)
    /// nie ma pulpitu, więc bierze sesję konsoli; <paramref name="consoleSessionId"/> null = konsoli nie ma.
    /// </summary>
    public static string? Resolve(IEnumerable<ExplorerProcessInfo> explorers, int processSessionId, int? consoleSessionId)
    {
        if (explorers is null)
        {
            throw new ArgumentNullException(nameof(explorers));
        }

        var session = processSessionId != 0 ? processSessionId : consoleSessionId;
        if (session is null)
        {
            return null;
        }

        string? owner = null;
        foreach (var explorer in explorers)
        {
            if (explorer.SessionId != session)
            {
                continue;
            }

            // Nieznany właściciel może być inną osobą, więc „jedyny” to wtedy zgadywanie.
            if (explorer.OwnerSid is null)
            {
                return null;
            }

            if (owner is not null && !string.Equals(owner, explorer.OwnerSid, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            owner ??= explorer.OwnerSid;
        }

        return owner;
    }
}
