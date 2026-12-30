using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using DSOptimizer.Core.Abstractions;
using DSOptimizer.Core.Engine;
using DSOptimizer.Core.Errors;
using DSOptimizer.Core.Model;
using DSOptimizer.Core.Repair;
using DSOptimizer.Tests.Unit.Engine;
using DSOptimizer.Tests.Unit.Fakes;
using Xunit;

namespace DSOptimizer.Tests.Unit.Repair;

/// <summary>
/// Handler <c>netfx35</c> wyłącznie na fake'ach: DISM odtwarza próbki z VM 26H2 (Samples/netfx35-*.txt), rejestr jest w pamięci.
/// Nic nie uruchamia prawdziwego DISM, także do odczytu.
/// </summary>
public class NetFx35HandlerTests
{
    private const string NdpKey = @"HKLM\SOFTWARE\Microsoft\NET Framework Setup\NDP\v3.5";
    private const string QueryArguments = "/Online /English /Get-FeatureInfo /FeatureName:NetFx3";
    private const string EnableArguments = "/Online /English /Enable-Feature /FeatureName:NetFx3 /All /NoRestart";
    private const string Log = @"%SystemRoot%\Logs\DISM\dism.log";
    private const string Enabled = "Włączono .NET Framework 3.5.";
    private const string EnabledAfterReboot = "Włączono .NET Framework 3.5 – dokończy się po ponownym uruchomieniu komputera.";
    private const string NoNetwork = "Nie wykonano – Windows nie pobrał składnika. Sprawdź połączenie z internetem i spróbuj ponownie.";
    private const string StillDisabled = "DISM zgłosił sukces, ale .NET Framework 3.5 nadal jest wyłączony. Szczegóły: " + Log + ".";
    private const string AfterUnreadable = "DISM zakończył włączanie, ale nie udało się odczytać stanu .NET Framework 3.5. Uruchom tę akcję ponownie, żeby go sprawdzić. Szczegóły: " + Log + ".";

    private static readonly IReadOnlyList<string> BeforeLines = RepairSamples.Lines("netfx35-before.txt");
    private static readonly IReadOnlyList<string> AfterLines = RepairSamples.Lines("netfx35-after.txt");
    private static readonly IReadOnlyList<string> EnableLines = RepairSamples.Lines("netfx35-enable.txt");
    private static readonly IReadOnlyList<string> OfflineLines = RepairSamples.Lines("netfx35-offline.txt");

    private sealed class Fixture
    {
        private readonly Queue<Func<ServicingToolRun>> _runs = new();

        /// <summary>Kolejne wyniki DISM; wywołanie ponad plan = błąd testu.</summary>
        public Fixture(params Func<ServicingToolRun>[] runs)
        {
            foreach (var run in runs)
            {
                _runs.Enqueue(run);
            }

            LongTools.Handler = _ => _runs.Count > 0 ? _runs.Dequeue()() : throw new InvalidOperationException("Nieplanowane wywołanie DISM.");
            Registry.Set(NdpKey, "Install", RegValue.FromDWord(1));
        }

        public FakeRegistry Registry { get; } = new();

        public FakeToolRunner Tools { get; } = new();

        public FakeServicingToolRunner LongTools { get; } = new();

        public FakeServicingActivity Servicing { get; } = new();

        public ListProgress Output { get; } = new();

        public ListProgress<ActionProgress> Progress { get; } = new();

        public TweakDefinition Tweak { get; set; } = TestTweaks.Action() with { Id = "tools.netfx35", Script = null, Handler = ActionHandlerNames.NetFx35, Timeout = TimeSpan.FromSeconds(2700) };

        public List<string> Calls => LongTools.Calls.Select(c => c.Request.FileName + " " + c.Request.Arguments).ToList();

        public NetFx35Handler Handler() => new(new RepairServices
        {
            Services = new FakeServiceManager(),
            Registry = Registry,
            Tools = Tools,
            Files = new FakeRepairFileSystem(),
            Domain = new FakeDomainInfo(),
            Clock = new FakeClock(),
            Log = new ListLog(),
            LongTools = LongTools,
            DiskSpace = new FakeDiskSpace(),
            Servicing = Servicing,
            Scripts = new FakeScriptRunner(),
            User = new FakeUserContext(),
            TimeZone = TimeZoneInfo.Utc,
            Paths = new RepairPaths { SystemRoot = @"C:\Windows", EnsureBackupDirectory = () => throw new InvalidOperationException("netfx35 nie robi kopii") },
        });

        public ActionHandlerResult Run(CancellationToken cancellationToken = default)
        {
            var result = Handler().Run(Tweak, Output, Progress, cancellationToken);
            Assert.Empty(_runs);
            Assert.Empty(Tools.Calls);
            return result;
        }

        public void AssertOnlyQueried() => Assert.Equal(new[] { "dism.exe " + QueryArguments }, Calls);

        public void AssertEnabledWithoutReadBack() => Assert.Equal(new[] { "dism.exe " + QueryArguments, "dism.exe " + EnableArguments }, Calls);

        public void AssertFullRun()
            => Assert.Equal(new[] { "dism.exe " + QueryArguments, "dism.exe " + EnableArguments, "dism.exe " + QueryArguments }, Calls);
    }

    private static Func<ServicingToolRun> Exit(int code, IReadOnlyList<string> lines) => () => new ServicingToolRun(code, false, lines);

    private static Func<ServicingToolRun> Exit(uint code, params string[] lines) => Exit(unchecked((int)code), lines);

    private static Func<ServicingToolRun> TimedOut(params string[] lines) => () => new ServicingToolRun(null, true, lines);

    private static Func<ServicingToolRun> StartError(string message)
        => () => throw new OperationException(OperationErrorKind.AccessDenied, message);

    private static Func<ServicingToolRun> State(string state) => Exit(0u, "Feature Name : NetFx3", "State : " + state);

    private static Func<ServicingToolRun> Before => Exit(0, BeforeLines);

    private static Func<ServicingToolRun> Enable => Exit(0, EnableLines);

    private static Func<ServicingToolRun> After => Exit(0, AfterLines);

    private static string[] Lines(ActionHandlerResult result) => (result.Message ?? string.Empty).Split(new[] { Environment.NewLine }, StringSplitOptions.None);

    // ---- odczyt stanu z wyjścia DISM ----

    [Theory]
    [InlineData("State : Enabled", DismFeatureState.Enabled)]
    [InlineData("  State : Enabled  ", DismFeatureState.Enabled)]
    [InlineData("State : Enable Pending", DismFeatureState.EnablePending)]
    [InlineData("State : Disabled", DismFeatureState.Disabled)]
    [InlineData("State : Disabled with Payload Removed", DismFeatureState.Disabled)]
    [InlineData("State : Disable Pending", DismFeatureState.DisablePending)]
    [InlineData("State : Partially Installed", DismFeatureState.Unknown)]
    [InlineData("State : Enabled?", DismFeatureState.Unknown)]
    [InlineData("State :", DismFeatureState.Unknown)]
    [InlineData("Stan : Enabled", DismFeatureState.Unknown)]
    [InlineData("Description : State : Enabled", DismFeatureState.Unknown)]
    public void ParseState_ReadsOnlyKnownEnglishStates(string line, DismFeatureState expected)
        => Assert.Equal(expected, DismFeatureInfo.ParseState(new[] { "Feature Name : NetFx3", line, "The operation completed successfully." }));

    [Fact]
    public void ParseState_VmSamples()
    {
        Assert.Equal(DismFeatureState.Disabled, DismFeatureInfo.ParseState(BeforeLines));
        Assert.Equal(DismFeatureState.Enabled, DismFeatureInfo.ParseState(AfterLines));
        Assert.Equal(DismFeatureState.Unknown, DismFeatureInfo.ParseState(EnableLines));
        Assert.Equal(DismFeatureState.Unknown, DismFeatureInfo.ParseState(Array.Empty<string>()));
        Assert.Throws<ArgumentNullException>(() => DismFeatureInfo.ParseState(null!));
    }

    // ---- przed włączeniem ----

    [Fact]
    public void Name_IsNetFx35() => Assert.Equal("netfx35", new Fixture().Handler().Name);

    [Fact]
    public void ServicingRunning_Refused_NothingRuns()
    {
        var f = new Fixture();
        f.Servicing.Active = "dism.exe";

        var result = f.Run();

        Assert.Equal(TweakOutcome.Refused, result.Outcome);
        Assert.Equal(ServicingGuard.RefusalMessage, result.Message);
        Assert.Empty(f.LongTools.Calls);
        Assert.Empty(f.Progress.Items);
    }

    [Fact]
    public void AlreadyEnabled_NothingRun()
    {
        var f = new Fixture(After);

        var result = f.Run();

        Assert.Equal(TweakOutcome.Executed, result.Outcome);
        Assert.False(result.RequiresReboot);
        Assert.Equal(".NET Framework 3.5 jest już włączony – nic nie zmieniono.", result.Message);
        f.AssertOnlyQueried();
    }

    /// <summary>Ten sam brak w rejestrze co po włączaniu, więc drugie uruchomienie nie może ogłosić sukcesu.</summary>
    [Fact]
    public void AlreadyEnabledButNotInRegistry_NotConfirmed_SameTextAsAfterEnabling()
    {
        var second = new Fixture(After);
        second.Registry.Set(NdpKey, "Install", RegValue.FromDWord(0));
        var first = new Fixture(Before, Enable, After);
        first.Registry.Set(NdpKey, "Install", RegValue.FromDWord(0));

        var result = second.Run();

        Assert.Equal(TweakOutcome.NotConfirmed, result.Outcome);
        Assert.False(result.RequiresReboot);
        Assert.Contains("rejestr Windows tego nie potwierdza", result.Message, StringComparison.Ordinal);
        Assert.Equal(first.Run().Message, result.Message);
        second.AssertOnlyQueried();
    }

    [Fact]
    public void EnablePendingBefore_RebootOnly()
    {
        var f = new Fixture(State("Enable Pending"));

        var result = f.Run();

        Assert.Equal(TweakOutcome.Executed, result.Outcome);
        Assert.True(result.RequiresReboot);
        Assert.Equal(EnabledAfterReboot, result.Message);
        f.AssertOnlyQueried();
    }

    [Fact]
    public void DisablePendingBefore_Failed()
    {
        var f = new Fixture(State("Disable Pending"));

        var result = f.Run();

        Assert.Equal(TweakOutcome.Failed, result.Outcome);
        Assert.Equal("Windows czeka na ponowne uruchomienie po wyłączeniu tego składnika. Uruchom komputer ponownie i spróbuj jeszcze raz.", result.Message);
        f.AssertOnlyQueried();
    }

    [Fact]
    public void UnknownFeature_NotSupported()
    {
        var f = new Fixture(Exit(0x800F080C, "Error: 0x800f080c", "Feature name NetFx3 is unknown."));

        var result = f.Run();

        Assert.Equal(TweakOutcome.NotSupported, result.Outcome);
        Assert.Equal("W tej wersji Windows .NET Framework 3.5 nie jest składnikiem systemu. Microsoft udostępnia osobny instalator.", result.Message);
        f.AssertOnlyQueried();
    }

    [Fact]
    public void StateReadTimedOutBefore_NotConfirmed_NothingElseRuns()
    {
        // Nawet linia „State : Enabled” zebrana przed limitem nie jest wynikiem.
        var f = new Fixture(TimedOut("State : Enabled"));

        var result = f.Run();

        Assert.Equal(TweakOutcome.NotConfirmed, result.Outcome);
        Assert.Equal(
            new[]
            {
                "DISM nadal działa w tle po 5 min – program przestał czekać. Wynik sprawdzisz w " + Log + ".",
                "Włączanie .NET Framework 3.5 nie zostało uruchomione.",
            },
            Lines(result));
        f.AssertOnlyQueried();
    }

    [Theory]
    [InlineData(5u, "State : Enabled", "0x00000005")]
    [InlineData(0x800F0954u, "", "0x800F0954")]
    [InlineData(3010u, "State : Enabled", "0x00000BC2")]
    [InlineData(0u, "The operation completed successfully.", "0x00000000")]
    [InlineData(0u, "State : Superseded", "0x00000000")]
    public void StateUnreadableBefore_Failed_EnableNotRun(uint code, string line, string hex)
    {
        var f = new Fixture(Exit(code, line));

        var result = f.Run();

        Assert.Equal(TweakOutcome.Failed, result.Outcome);
        Assert.Equal($"Nie wykonano – nie udało się odczytać stanu .NET Framework 3.5 (kod {hex}). Szczegóły: {Log}.", result.Message);
        f.AssertOnlyQueried();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void StartError_Failed(bool whenEnabling)
    {
        var f = whenEnabling ? new Fixture(Before, StartError("Odmowa dostępu.")) : new Fixture(StartError("Odmowa dostępu."));

        var result = f.Run();

        Assert.Equal(TweakOutcome.Failed, result.Outcome);
        Assert.Equal("DISM: nie udało się uruchomić – Odmowa dostępu.", result.Message);
        Assert.Equal(whenEnabling ? 2 : 1, f.Calls.Count);
    }

    // ---- włączanie ----

    [Fact]
    public void EnabledAfterRun_Executed()
    {
        var f = new Fixture(Before, Enable, After);

        var result = f.Run();

        Assert.Equal(TweakOutcome.Executed, result.Outcome);
        Assert.False(result.RequiresReboot);
        Assert.Equal(Enabled, result.Message);
        f.AssertFullRun();
        Assert.Equal(new[] { 300, 2700, 300 }, f.LongTools.Calls.Select(c => (int)c.WaitLimit.TotalSeconds));
    }

    [Fact]
    public void NullTimeout_UsesDefaultLimit()
    {
        var f = new Fixture(Before, Enable, After);
        f.Tweak = f.Tweak with { Timeout = null };

        f.Run();

        Assert.Equal(TimeSpan.FromSeconds(2700), f.LongTools.Calls[1].WaitLimit);
    }

    [Theory]
    [InlineData("Enabled")]
    [InlineData("Enable Pending")]
    public void Exit3010_RebootRequired(string stateAfter)
    {
        var f = new Fixture(Before, Exit(3010, EnableLines), State(stateAfter));

        var result = f.Run();

        Assert.Equal(TweakOutcome.Executed, result.Outcome);
        Assert.True(result.RequiresReboot);
        Assert.Equal(EnabledAfterReboot, result.Message);
        f.AssertFullRun();
    }

    [Fact]
    public void EnablePendingAfter_RebootRequired()
    {
        var f = new Fixture(Before, Enable, State("Enable Pending"));
        f.Registry.Set(NdpKey, "Install", RegValue.Absent); // rejestr dopiero po restarcie

        var result = f.Run();

        Assert.Equal(TweakOutcome.Executed, result.Outcome);
        Assert.True(result.RequiresReboot);
        Assert.Equal(EnabledAfterReboot, result.Message);
        f.AssertFullRun();
    }

    [Fact]
    public void NoNetwork_VmSample_Failed()
    {
        var f = new Fixture(Before, Exit(unchecked((int)0x80240438), OfflineLines));

        var result = f.Run();

        Assert.Equal(TweakOutcome.Failed, result.Outcome);
        Assert.Equal(NoNetwork, result.Message);
    }

    [Theory]
    [InlineData(0x80240438u)]
    [InlineData(0x8024402Cu)]
    [InlineData(0x800F081Fu)]
    [InlineData(0x800F0906u)]
    public void NoNetwork_Failed(uint code)
    {
        var f = new Fixture(Before, Exit(code));

        var result = f.Run();

        Assert.Equal(TweakOutcome.Failed, result.Outcome);
        Assert.Equal(NoNetwork, result.Message);
        f.AssertEnabledWithoutReadBack();
    }

    /// <summary>Microsoft (KB 2734782): zasada zabrania pobierania z Windows Update, więc rada o internecie byłaby fałszywa.</summary>
    [Fact]
    public void BlockedByPolicy_Failed()
    {
        var f = new Fixture(Before, Exit(0x800F0907));

        var result = f.Run();

        Assert.Equal(TweakOutcome.Failed, result.Outcome);
        Assert.Equal("Nie wykonano – zasady tego komputera nie pozwalają pobrać składnika z Windows Update. Zapytaj administratora.", result.Message);
        f.AssertEnabledWithoutReadBack();
    }

    [Fact]
    public void Wsus_Failed()
    {
        var f = new Fixture(Before, Exit(0x800F0954));

        var result = f.Run();

        Assert.Equal(TweakOutcome.Failed, result.Outcome);
        Assert.Equal("Nie wykonano – ten komputer pobiera aktualizacje z serwera firmy, który nie udostępnia tego składnika. Zgłoś to administratorowi.", result.Message);
        f.AssertEnabledWithoutReadBack();
    }

    [Fact]
    public void OtherCode_Failed()
    {
        var f = new Fixture(Before, Exit(0x800F0922));

        var result = f.Run();

        Assert.Equal(TweakOutcome.Failed, result.Outcome);
        Assert.False(result.RequiresReboot);
        Assert.Equal("DISM: błąd 0x800F0922. Szczegóły: " + Log + ".", result.Message);
        f.AssertEnabledWithoutReadBack();
    }

    [Theory]
    [InlineData(0u, "Disabled")]
    [InlineData(0u, "Disabled with Payload Removed")]
    [InlineData(0u, "Disable Pending")]
    [InlineData(3010u, "Disabled")]
    public void ExitZeroButStillDisabled_Failed(uint code, string stateAfter)
    {
        // Wartość rejestru z poprzedniej instalacji nie przeważa nad stanem składnika.
        var f = new Fixture(Before, Exit(code), State(stateAfter));

        var result = f.Run();

        Assert.Equal(TweakOutcome.Failed, result.Outcome);
        Assert.False(result.RequiresReboot);
        Assert.Equal(StillDisabled, result.Message);
        f.AssertFullRun();
    }

    public static IEnumerable<object[]> UnreadableStates()
    {
        foreach (var enableCode in new[] { 0u, 3010u })
        {
            yield return new object[] { enableCode, "kod 0 bez linii State", Exit(0u, "The operation completed successfully.") };
            yield return new object[] { enableCode, "kod błędu z linią State", Exit(5u, "State : Enabled") };
            yield return new object[] { enableCode, "limit czasu", TimedOut("State : Enabled") };
            yield return new object[] { enableCode, "błąd startu", StartError("Odmowa dostępu.") };
        }
    }

    [Theory]
    [MemberData(nameof(UnreadableStates), DisableDiscoveryEnumeration = true)]
    public void ExitZeroButStateUnreadable_NotConfirmed(uint enableCode, string reason, Func<ServicingToolRun> readBack)
    {
        var f = new Fixture(Before, Exit(enableCode), readBack);

        var result = f.Run();

        Assert.True(result.Outcome == TweakOutcome.NotConfirmed, reason);
        Assert.False(result.RequiresReboot);
        Assert.Equal(AfterUnreadable, result.Message);
        f.AssertFullRun();
    }

    public static IEnumerable<object?[]> MissingInstallValues()
    {
        yield return new object?[] { null, false };
        yield return new object?[] { RegValue.FromDWord(0), false };
        yield return new object?[] { RegValue.FromString("1"), false };
        yield return new object?[] { RegValue.FromQWord(1), false };
        yield return new object?[] { RegValue.FromDWord(1), true };
    }

    [Theory]
    [MemberData(nameof(MissingInstallValues), DisableDiscoveryEnumeration = true)]
    public void EnabledButRegistryMissing_NotConfirmed(RegValue? value, bool denied)
    {
        var f = new Fixture(Before, Enable, After);
        f.Registry.Set(NdpKey, "Install", value ?? RegValue.Absent);
        if (denied)
        {
            f.Registry.DenyRead(NdpKey, "Install");
        }

        var result = f.Run();

        Assert.Equal(TweakOutcome.NotConfirmed, result.Outcome);
        Assert.Equal(
            "DISM zgłasza, że .NET Framework 3.5 jest włączony, ale rejestr Windows tego nie potwierdza. Sprawdź, czy program, który go wymaga, już się uruchamia. Szczegóły: " + Log + ".",
            result.Message);
        f.AssertFullRun();
    }

    [Fact]
    public void TimedOut_NotConfirmed_NothingElseRuns()
    {
        var f = new Fixture(Before, TimedOut(EnableLines.Take(10).ToArray()));

        var result = f.Run();

        Assert.Equal(TweakOutcome.NotConfirmed, result.Outcome);
        Assert.Equal("DISM nadal działa w tle po 45 min – program przestał czekać. Wynik sprawdzisz w " + Log + ".", result.Message);
        f.AssertEnabledWithoutReadBack();
    }

    [Fact]
    public void CancelledToken_DoesNotAbort()
    {
        var f = new Fixture(Before, Enable, After);
        using var stop = new CancellationTokenSource();
        stop.Cancel();

        var result = f.Run(stop.Token);

        Assert.Equal(TweakOutcome.Executed, result.Outcome);
        f.AssertFullRun();
    }

    // ---- postęp ----

    [Fact]
    public void Progress_TwoStepsNeverStoppable()
    {
        var f = new Fixture(Before, Enable, After);

        f.Run();

        Assert.Equal(new ActionProgress("Sprawdzanie składnika", null, 0, 2, "Pobieranie i włączanie", Stoppable: false), f.Progress.Items[0]);
        Assert.Equal(new ActionProgress("Pobieranie i włączanie", null, 1, 2, null, Stoppable: false), f.Progress.Items[1]);
        Assert.All(f.Progress.Items.Skip(1), p => Assert.Equal(("Pobieranie i włączanie", 1, 2, false), (p.Stage, p.StepIndex, p.StepCount, p.Stoppable)));
    }

    [Fact]
    public void Percent_FromEnableOutput()
    {
        var f = new Fixture(Before, Enable, After);

        f.Run();

        var percents = f.Progress.Items.Where(p => p.Percent is not null).Select(p => p.Percent!.Value).ToList();
        Assert.Equal(new[] { 3, 5, 14, 26, 29 }, percents.Take(5));
        Assert.Equal(100, percents[percents.Count - 1]);
        // Do okna trafia tylko zmiana procentu.
        Assert.Equal(percents.Distinct(), percents);
    }

    [Fact]
    public void WithoutOutputAndProgress_DoesNotThrow()
    {
        var f = new Fixture(Before, Enable, After);

        Assert.Equal(TweakOutcome.Executed, f.Handler().Run(f.Tweak, null, null, CancellationToken.None).Outcome);
    }

    [Fact]
    public void NullArguments_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => new NetFx35Handler(null!));
        Assert.Throws<ArgumentNullException>(() => new Fixture().Handler().Run(null!, null, null, CancellationToken.None));
    }
}