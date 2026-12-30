using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using DSOptimizer.Core.Abstractions;
using DSOptimizer.Core.Engine;
using DSOptimizer.Core.Errors;
using DSOptimizer.Core.Localization;
using DSOptimizer.Core.Model;

namespace DSOptimizer.Core.Repair;

/// <summary>
/// Handler <c>netfx35</c> (<c>tools.netfx35</c>): strażnik trwającej operacji serwisowania, odczyt stanu składnika NetFx3,
/// włączenie i ponowny odczyt. DISM działa wyłącznie przez <see cref="RepairServices.LongTools"/> (poza Job Objectem, bez
/// zabijania). „Włączono” i „już włączony” wynikają tylko z odczytanego stanu: po włączaniu zawsze z ponownego odczytu, a bez restartu
/// także z wartości <c>Install</c> w rejestrze. Po limicie czasu nic więcej nie startuje. Przebieg jest nieprzerywalny: token
/// anulowania jest celowo pomijany, a postęp zgłasza <c>Stoppable = false</c>.
/// </summary>
public sealed class NetFx35Handler : IActionHandler
{
    /// <summary>Limit włączania, gdy katalog go nie podaje.</summary>
    public static readonly TimeSpan DefaultWaitLimit = TimeSpan.FromSeconds(2700);

    /// <summary>Limit jednego odczytu stanu (zmierzone na VM: 0,4–1,4 s).</summary>
    public static readonly TimeSpan StateReadLimit = TimeSpan.FromMinutes(5);

    public const string NdpKey = @"HKLM\SOFTWARE\Microsoft\NET Framework Setup\NDP\v3.5";

    private const string DismFile = "dism.exe";
    private const string QueryArguments = "/Online /English /Get-FeatureInfo /FeatureName:NetFx3";
    private const string EnableArguments = "/Online /English /Enable-Feature /FeatureName:NetFx3 /All /NoRestart";
    private const int StepCount = 2;

    /// <summary>DISM nie zna składnika o tej nazwie (dokumentacja Microsoftu, niezmierzone).</summary>
    private const int UnknownFeatureCode = unchecked((int)0x800F080C);

    /// <summary>Serwer aktualizacji firmy (WSUS) nie ma plików składnika (niezmierzone).</summary>
    private const int WsusCode = unchecked((int)0x800F0954);

    /// <summary>Zasada komputera zabrania pobierania z Windows Update (dokumentacja Microsoftu, niezmierzone).</summary>
    private const int PolicyCode = unchecked((int)0x800F0907);

    /// <summary>Windows nie pobrał plików: 0x80240438 i 0x8024402C zmierzone na VM bez sieci (w różnych przebiegach), pozostałe z dokumentacji Microsoftu.</summary>
    private static readonly HashSet<int> DownloadFailedCodes = new()
    {
        unchecked((int)0x80240438),
        unchecked((int)0x8024402C),
        unchecked((int)0x800F081F),
        unchecked((int)0x800F0906),
    };

    private readonly RepairServices _s;

    public NetFx35Handler(RepairServices services)
    {
        _s = services ?? throw new ArgumentNullException(nameof(services));
    }

    public string Name => ActionHandlerNames.NetFx35;

    private static string Component => L.T("Naprawy");

    private static string CheckStage => L.T("Sprawdzanie składnika");

    private static string EnableStage => L.T("Pobieranie i włączanie");

    private static string DismLog => SystemFilesHandler.DismLogText;

    public ActionHandlerResult Run(TweakDefinition tweak, IProgress<string>? output, IProgress<ActionProgress>? progress, CancellationToken cancellationToken)
    {
        if (tweak is null)
        {
            throw new ArgumentNullException(nameof(tweak));
        }

        var refusal = ServicingGuard.Check(_s.Servicing);
        if (refusal is not null)
        {
            return refusal;
        }

        // Krok 1 z 2: stan przed włączeniem.
        progress?.Report(new ActionProgress(CheckStage, null, 0, StepCount, EnableStage, Stoppable: false));
        var before = RunDism(QueryArguments, StateReadLimit, output, null);
        if (before.TimedOut)
        {
            return Result(TweakOutcome.NotConfirmed, StillRunning(StateReadLimit), L.T("Włączanie .NET Framework 3.5 nie zostało uruchomione."));
        }

        if (before.StartError is { } readError)
        {
            return NotStarted(readError);
        }

        if (before.ExitCode == UnknownFeatureCode)
        {
            return Result(TweakOutcome.NotSupported, L.T("W tej wersji Windows .NET Framework 3.5 nie jest składnikiem systemu. Microsoft udostępnia osobny instalator."));
        }

        switch (StateOf(before))
        {
            case DismFeatureState.Enabled:
                return EnabledIfInRegistry(L.T(".NET Framework 3.5 jest już włączony – nic nie zmieniono."));
            case DismFeatureState.EnablePending:
                return EnabledAfterReboot();
            case DismFeatureState.DisablePending:
                return Result(TweakOutcome.Failed, L.T("Windows czeka na ponowne uruchomienie po wyłączeniu tego składnika. Uruchom komputer ponownie i spróbuj jeszcze raz."));
            case DismFeatureState.Disabled:
                break;
            default:
                return Result(
                    TweakOutcome.Failed,
                    L.F("Nie wykonano – nie udało się odczytać stanu .NET Framework 3.5 (kod {0}). Szczegóły: {1}.", DismOutcome.Hex(before.ExitCode), DismLog));
        }

        // Krok 2 z 2: włączenie.
        var limit = tweak.Timeout is { } timeout && timeout > TimeSpan.Zero ? timeout : DefaultWaitLimit;
        progress?.Report(EnableProgress(null));
        var enable = RunDism(EnableArguments, limit, output, percent => progress?.Report(EnableProgress(percent)));
        if (enable.TimedOut)
        {
            return Result(TweakOutcome.NotConfirmed, StillRunning(limit));
        }

        if (enable.StartError is { } enableError)
        {
            return NotStarted(enableError);
        }

        if (enable.ExitCode != 0 && enable.ExitCode != DismOutcome.RebootRequiredExitCode)
        {
            return Result(TweakOutcome.Failed, EnableErrorText(enable.ExitCode));
        }

        return Verify(enable.ExitCode, RunDism(QueryArguments, StateReadLimit, output, null));
    }

    /// <summary>Wynik po kodzie sukcesu DISM: rozstrzyga stan z ponownego odczytu, nie sam kod.</summary>
    private ActionHandlerResult Verify(int enableCode, DismRun after)
    {
        switch (StateOf(after))
        {
            case DismFeatureState.EnablePending:
                return EnabledAfterReboot();
            case DismFeatureState.Enabled when enableCode == DismOutcome.RebootRequiredExitCode:
                return EnabledAfterReboot();
            case DismFeatureState.Enabled:
                return EnabledIfInRegistry(L.T("Włączono .NET Framework 3.5."));
            case DismFeatureState.Disabled:
            case DismFeatureState.DisablePending:
                return Result(TweakOutcome.Failed, L.F("DISM zgłosił sukces, ale .NET Framework 3.5 nadal jest wyłączony. Szczegóły: {0}.", DismLog));
            default:
                return Result(
                    TweakOutcome.NotConfirmed,
                    L.F("DISM zakończył włączanie, ale nie udało się odczytać stanu .NET Framework 3.5. Uruchom tę akcję ponownie, żeby go sprawdzić. Szczegóły: {0}.", DismLog));
        }
    }

    /// <summary>Stan tylko z odczytu zakończonego kodem 0; limit, błąd startu i inny kod = nieznany.</summary>
    private static DismFeatureState StateOf(DismRun run)
        => !run.TimedOut && run.StartError is null && run.ExitCode == 0 ? DismFeatureInfo.ParseState(run.Output) : DismFeatureState.Unknown;

    /// <summary>Stan <c>Enabled</c> to sukces dopiero z potwierdzeniem w rejestrze – tak samo przed włączaniem i po nim.</summary>
    private ActionHandlerResult EnabledIfInRegistry(string message)
        => IsInstalledInRegistry()
            ? Result(TweakOutcome.Executed, message)
            : Result(
                TweakOutcome.NotConfirmed,
                L.F("DISM zgłasza, że .NET Framework 3.5 jest włączony, ale rejestr Windows tego nie potwierdza. Sprawdź, czy program, który go wymaga, już się uruchamia. Szczegóły: {0}.", DismLog));

    private bool IsInstalledInRegistry()
    {
        var read = _s.Registry.Read(NdpKey, "Install");
        return read.Status == ReadStatus.Found && read.Value.Equals(RegValue.FromDWord(1));
    }

    private DismRun RunDism(string arguments, TimeSpan limit, IProgress<string>? output, Action<int>? onPercent)
    {
        _s.Log.Info(Component, $"netfx35: {DismFile} {arguments} (limit {SystemFilesHandler.Duration(limit)})");
        var started = _s.Clock.UtcNow;
        int? lastPercent = null;
        void OnLine(string line)
        {
            output?.Report(line);
            if (ServicingProgressParser.TryParsePercent(line) is not { } percent)
            {
                // Paski postępu (dziesiątki linii) zostają w oknie; do logu idą zdania narzędzia.
                _s.Log.Info(Component, $"DISM: {line}");
            }
            else if (percent != lastPercent)
            {
                lastPercent = percent;
                onPercent?.Invoke(percent);
            }
        }

        ServicingToolRun run;
        try
        {
            run = _s.LongTools.Run(new ToolRequest { FileName = DismFile, Arguments = arguments, Timeout = limit }, limit, OnLine);
        }
        catch (OperationException ex)
        {
            _s.Log.Warn(Component, L.F("netfx35: {0} nie wystartował: {1}", DismFile, ex.Message));
            return new DismRun(false, 0, Array.Empty<string>(), ex.Message);
        }

        if (run.TimedOut || run.ExitCode is not { } code)
        {
            _s.Log.Warn(Component, L.F("netfx35: {0} po limicie {1} dalej działa w tle – program przestał czekać.", DismFile, SystemFilesHandler.Duration(limit)));
            return new DismRun(true, 0, Array.Empty<string>(), null);
        }

        var seconds = (_s.Clock.UtcNow - started).TotalSeconds.ToString("0", CultureInfo.InvariantCulture);
        _s.Log.Info(Component, L.F("netfx35: {0} zakończony kodem {1} po {2} s.", DismFile, DismOutcome.Hex(code), seconds));
        return new DismRun(false, code, run.Output, null);
    }

    private static ActionProgress EnableProgress(int? percent) => new(EnableStage, percent, 1, StepCount, null, Stoppable: false);

    private static string EnableErrorText(int code)
        => DownloadFailedCodes.Contains(code) ? L.T("Nie wykonano – Windows nie pobrał składnika. Sprawdź połączenie z internetem i spróbuj ponownie.")
            : code == PolicyCode ? L.T("Nie wykonano – zasady tego komputera nie pozwalają pobrać składnika z Windows Update. Zapytaj administratora.")
            : code == WsusCode ? L.T("Nie wykonano – ten komputer pobiera aktualizacje z serwera firmy, który nie udostępnia tego składnika. Zgłoś to administratorowi.")
            : L.F("DISM: błąd {0}. Szczegóły: {1}.", DismOutcome.Hex(code), DismLog);

    private static string StillRunning(TimeSpan limit)
        => L.F("DISM nadal działa w tle po {0} – program przestał czekać. Wynik sprawdzisz w {1}.", SystemFilesHandler.Duration(limit), DismLog);

    private static ActionHandlerResult NotStarted(string error) => Result(TweakOutcome.Failed, L.F("DISM: nie udało się uruchomić – {0}", error));

    private static ActionHandlerResult EnabledAfterReboot() => new()
    {
        Outcome = TweakOutcome.Executed,
        RequiresReboot = true,
        Message = L.T("Włączono .NET Framework 3.5 – dokończy się po ponownym uruchomieniu komputera."),
    };

    private static ActionHandlerResult Result(TweakOutcome outcome, params string[] lines)
        => new() { Outcome = outcome, Message = string.Join(Environment.NewLine, lines) };

    private sealed record DismRun(bool TimedOut, int ExitCode, IReadOnlyList<string> Output, string? StartError);
}