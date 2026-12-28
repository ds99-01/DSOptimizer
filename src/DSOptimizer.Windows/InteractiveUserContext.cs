using System;
using System.Management;
using System.Runtime.InteropServices;
using DSOptimizer.Core.Abstractions;
using DSOptimizer.Core.Localization;
using DSOptimizer.Core.Model;
using DSOptimizer.Windows.Native;

namespace DSOptimizer.Windows;

/// <summary>
/// Zalogowany użytkownik = jedyny właściciel explorer.exe w sesji Windows, w której działa program (<see cref="InteractiveSessionOwner"/>),
/// także przez Pulpit zdalny. Dzięki temu zmiany HKCU trafiają do właściwego profilu nawet wtedy, gdy aplikację podniesiono innym kontem
/// administratora. Gdy właściciela nie da się ustalić, zostaje konto procesu z <see cref="IsCertain"/> = false i ostrzeżeniem w logu.
/// </summary>
public sealed class InteractiveUserContext : IUserContext
{
    private const string Component = "User";

    // WTSGetActiveConsoleSessionId: żadna sesja nie jest teraz podłączona do konsoli.
    private const uint NoConsoleSession = 0xFFFFFFFF;

    private InteractiveUserContext(string sid, bool isCertain)
    {
        Sid = sid;
        IsCertain = isCertain;
    }

    public string Sid { get; }

    public bool IsCertain { get; }

    public static InteractiveUserContext Resolve(ILog log)
        => Resolve(log, new WindowsExplorerProcessQuery(), ShellSessionCheck.CurrentSessionId, NativeMethods.WTSGetActiveConsoleSessionId);

    /// <summary>Sesje z systemu; różne typy (<c>int</c> i <c>uint</c>) nie pozwalają pomylić sesji procesu z sesją konsoli.</summary>
    internal static InteractiveUserContext Resolve(ILog log, IExplorerProcessQuery explorers, Func<int> processSession, Func<uint> activeConsoleSession)
    {
        var console = activeConsoleSession();
        return Resolve(log, explorers, processSession(), console == NoConsoleSession ? null : (int)console);
    }

    internal static InteractiveUserContext Resolve(ILog log, IExplorerProcessQuery explorers, int processSessionId, int? consoleSessionId)
    {
        if (log is null)
        {
            throw new ArgumentNullException(nameof(log));
        }

        if (explorers is null)
        {
            throw new ArgumentNullException(nameof(explorers));
        }

        try
        {
            if (InteractiveSessionOwner.Resolve(explorers.GetExplorerProcesses(), processSessionId, consoleSessionId) is { } sid)
            {
                return new InteractiveUserContext(sid, isCertain: true);
            }
        }
        catch (Exception ex) when (ex is ManagementException or COMException or UnauthorizedAccessException)
        {
            // Sam powód; skutek (konto procesu) mówi jedno ostrzeżenie niżej. Błąd WMI przy starcie (odmowa dostępu to
            // UnauthorizedAccessException) nie może zatrzymać programu.
            log.Info(Component, L.F("Nie udało się ustalić właściciela explorer.exe: {0}", ex.Message));
        }

        log.Warn(Component, L.T("Nie udało się ustalić jednego właściciela Eksploratora w tej sesji Windows – zmiany ustawień konta trafią do konta, na którym działa program."));
        return new InteractiveUserContext(ShellSessionCheck.CurrentSid(), isCertain: false);
    }
}
