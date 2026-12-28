using System;
using System.Collections.Generic;
using System.Management;
using System.Runtime.InteropServices;
using System.Security.Principal;
using DSOptimizer.Core.Abstractions;
using DSOptimizer.Tests.Windows.Support;
using DSOptimizer.Windows;
using Xunit;

namespace DSOptimizer.Tests.Windows;

[Trait("Category", "Windows")]
public class InteractiveUserContextTests
{
    private const string UncertainText =
        "Nie udało się ustalić jednego właściciela Eksploratora w tej sesji Windows – zmiany ustawień konta trafią do konta, na którym działa program.";

    private const string SignedIn = "S-1-5-21-1-2-3-1000";
    private const string AtConsole = "S-1-5-21-1-2-3-1001";

    private static string ProcessSid => WindowsIdentity.GetCurrent().User!.Value;

    [Fact]
    public void Resolve_ReturnsUserSid_OrCurrentProcessWhenUncertain()
    {
        var context = InteractiveUserContext.Resolve(new NullLog());

        Assert.StartsWith("S-1-5-", context.Sid, StringComparison.Ordinal);
        if (!context.IsCertain)
        {
            Assert.Equal(WindowsIdentity.GetCurrent().User!.Value, context.Sid);
        }
    }

    [Fact]
    public void Resolve_OneOwnerInProcessSession_CertainWithoutWarning()
    {
        var log = new WarnLog();

        var context = InteractiveUserContext.Resolve(log, Explorers(new ExplorerProcessInfo(3, SignedIn, null)), processSessionId: 3, consoleSessionId: 1);

        Assert.True(context.IsCertain);
        Assert.Equal(SignedIn, context.Sid);
        Assert.Empty(log.Warnings);
    }

    [Fact]
    public void Resolve_ExplorerOnlyInConsoleSession_ProcessSidAndOneWarning()
        => AssertUncertain(Explorers(new ExplorerProcessInfo(1, SignedIn, null)));

    [Fact]
    public void Resolve_ManagementException_ProcessSidAndOneWarning()
        => AssertUncertain(new StubQuery(() => throw new ManagementException("WMI")));

    [Fact]
    public void Resolve_ComException_ProcessSidAndOneWarning()
    {
        // 0x800706BA (serwer RPC niedostępny): tak WMI zgłasza niedziałającą usługę.
        var error = Assert.IsType<COMException>(Marshal.GetExceptionForHR(unchecked((int)0x800706BA)));

        AssertUncertain(new StubQuery(() => throw error));
    }

    [Fact]
    public void Resolve_UnauthorizedAccess_ProcessSidAndOneWarning()
        => AssertUncertain(new StubQuery(() => throw new UnauthorizedAccessException("E_ACCESSDENIED")));

    [Fact]
    public void Resolve_UnknownOwnerInProcessSession_ProcessSidAndOneWarning()
        => AssertUncertain(Explorers(new ExplorerProcessInfo(3, SignedIn, null), new ExplorerProcessInfo(3, null, null)));

    /// <summary>Połączenie z systemem: sesja 3 (Pulpit zdalny) wygrywa z konsolą 1, na której pracuje ktoś inny.</summary>
    [Fact]
    public void Resolve_SystemSessions_ProcessSessionWinsOverConsole()
    {
        var context = InteractiveUserContext.Resolve(new WarnLog(), TwoUsers(), () => 3, () => 1u);

        Assert.True(context.IsCertain);
        Assert.Equal(SignedIn, context.Sid);
    }

    [Fact]
    public void Resolve_SystemSessions_SessionZeroTakesConsole()
    {
        var context = InteractiveUserContext.Resolve(new WarnLog(), TwoUsers(), () => 0, () => 1u);

        Assert.True(context.IsCertain);
        Assert.Equal(AtConsole, context.Sid);
    }

    [Fact]
    public void Resolve_SystemSessions_NoConsole_Uncertain()
    {
        // Wpis w sesji -1 = to samo co 0xFFFFFFFF rzutowane na int: „brak konsoli” nie może się do niczego dopasować.
        var explorers = Explorers(new ExplorerProcessInfo(1, AtConsole, null), new ExplorerProcessInfo(-1, SignedIn, null));

        var context = InteractiveUserContext.Resolve(new WarnLog(), explorers, () => 0, () => 0xFFFFFFFFu);

        Assert.False(context.IsCertain);
        Assert.Equal(ProcessSid, context.Sid);
    }

    private static StubQuery TwoUsers() => Explorers(new ExplorerProcessInfo(1, AtConsole, null), new ExplorerProcessInfo(3, SignedIn, null));

    private static void AssertUncertain(IExplorerProcessQuery explorers)
    {
        var log = new WarnLog();

        var context = InteractiveUserContext.Resolve(log, explorers, processSessionId: 3, consoleSessionId: 1);

        Assert.False(context.IsCertain);
        Assert.Equal(ProcessSid, context.Sid);
        Assert.Equal(UncertainText, Assert.Single(log.Warnings));
    }

    private static StubQuery Explorers(params ExplorerProcessInfo[] processes) => new(() => processes);

    private sealed class StubQuery : IExplorerProcessQuery
    {
        private readonly Func<IReadOnlyList<ExplorerProcessInfo>> _read;

        public StubQuery(Func<IReadOnlyList<ExplorerProcessInfo>> read) => _read = read;

        public IReadOnlyList<ExplorerProcessInfo> GetExplorerProcesses() => _read();
    }

    private sealed class WarnLog : ILog
    {
        public List<string> Warnings { get; } = new();

        public void Info(string component, string message)
        {
        }

        public void Warn(string component, string message) => Warnings.Add(message);

        public void Fail(string component, string message, Exception? exception = null) => Warnings.Add(message);
    }
}
