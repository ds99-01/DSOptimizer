using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DSOptimizer.Core.Abstractions;
using DSOptimizer.Core.Catalog;
using DSOptimizer.Core.Engine;
using DSOptimizer.Core.Localization;
using DSOptimizer.Core.Model;

namespace DSOptimizer.Core.Gui;

/// <summary>
/// Cała logika okna bez WPF: kategorie, detekcja, bramka potwierdzenia i serializacja operacji na silniku.
/// Jedna blokada: Run/RunBatch/RunAction przy trwającej pracy odmawiają od razu, a krótki odczyt journala przeczekują; Detect/DetectAll czekają na nią.
/// Po operacji Run/RunBatch wykrywają ponownie wszystkie tweaki, nadal pod tą samą blokadą (bez ponownego <c>lock</c>).
/// Wyjątek detekcji odświeżającej nie kasuje raportu: pozycja dostaje Unknown i linię Error.
/// </summary>
public sealed class GuiSession
{
    private const string BatchTweakId = "seria";
    private const string Component = "Gui";

    /// <summary>Najdłuższe czekanie operacji na koniec krótkiego odczytu journala (historia, banery w tle).</summary>
    private static readonly TimeSpan JournalReadWait = TimeSpan.FromSeconds(5);

    private static readonly TimeSpan JournalReadPoll = TimeSpan.FromMilliseconds(50);

    private readonly TweakEngine _engine;
    private readonly EngineServices _services;
    private readonly ISystemProtectionReader? _protection;
    private readonly Dictionary<string, TweakDefinition> _byId = new(StringComparer.Ordinal);
    private readonly object _gate = new();
    private readonly List<TweakDefinition> _tweaks;
    private volatile bool _createRestorePoint = true;

    // Zagnieżdżenie pracy pod blokadą (detekcja, operacje); zmieniane tylko pod _gate. 0 przy zajętej blokadzie = krótki odczyt journala.
    private volatile int _workDepth;

    /// <param name="catalog">Pozycje okna.</param>
    /// <param name="services">Usługi silnika.</param>
    /// <param name="protection">Odczyt ochrony systemu do zapowiedzi punktu przywracania w oknie potwierdzenia; null = stan nieznany.</param>
    public GuiSession(LoadedCatalog catalog, EngineServices services, ISystemProtectionReader? protection = null)
    {
        if (catalog is null)
        {
            throw new ArgumentNullException(nameof(catalog));
        }

        _services = services ?? throw new ArgumentNullException(nameof(services));
        _protection = protection;
        _engine = new TweakEngine(services, catalog.Hash);
        foreach (var definition in catalog.Definitions)
        {
            _byId[definition.Id] = definition;
        }

        _tweaks = catalog.Definitions.Where(item => item.Kind == TweakKind.Tweak).ToList();
        Categories = BuildCategories(catalog.Definitions);
    }

    public IReadOnlyList<GuiCategory> Categories { get; }

    /// <summary>Czy „Zastosuj” (pojedyncze i seria) tworzy punkt przywracania. Ustawiane z wątku UI, czytane w serii.</summary>
    public bool CreateRestorePoint
    {
        get => _createRestorePoint;
        set => _createRestorePoint = value;
    }

    /// <summary>Najdłuższe czekanie okna potwierdzenia na odczyt ochrony systemu (WMI potrafi zawisnąć); potem stan jest nieznany.</summary>
    internal TimeSpan ProtectionReadLimit { get; init; } = TimeSpan.FromSeconds(5);

    public DetectionState Detect(string id, CancellationToken ct = default)
    {
        var tweak = Find(id);
        if (tweak.Kind != TweakKind.Tweak)
        {
            throw new ArgumentException("Detekcja dotyczy tylko pozycji kind=tweak.", nameof(id));
        }

        Monitor.Enter(_gate);
        _workDepth++;
        try
        {
            return _engine.Detect(tweak, ct);
        }
        finally
        {
            ExitWork();
        }
    }

    public IReadOnlyDictionary<string, DetectionState> DetectAll(
        IProgress<KeyValuePair<string, DetectionState>>? progress = null,
        CancellationToken ct = default)
    {
        Monitor.Enter(_gate);
        _workDepth++;
        try
        {
            return DetectAllCore(progress, ct);
        }
        finally
        {
            ExitWork();
        }
    }

    /// <summary>
    /// Pozycje czekające na restart: zdarzenia journala późniejsze niż ostatni start systemu (albo start sesji, gdy nieznany).
    /// Błąd odczytu nie rzuca: puste Ids i ostrzeżenie.
    /// </summary>
    public RebootStatus PendingReboot(DateTimeOffset? lastBoot, DateTimeOffset sessionStart)
    {
        try
        {
            Journal.JournalLoadResult loaded;
            lock (_gate)
            {
                loaded = _services.Journal.Load();
            }

            var kinds = RebootPending.ComputeKinds(loaded.Document, _byId, lastBoot ?? sessionStart);
            var ids = kinds.Keys.ToList();
            var undone = ids.Where(id => kinds[id] == RebootPendingKind.Undone).ToList();
            // Usunięcia i instalacje aplikacji: tylko tytuły do banera (bez id – nie mają wiersza w katalogu ani „Cofnij”).
            var since = lastBoot ?? sessionStart;
            var titles = ids.Select(id => _byId[id].Title)
                .Concat(RebootPending.ComputeAppRemovals(loaded.Document, since)
                    .Concat(RebootPending.ComputeAppInstalls(loaded.Document, since))
                    .Select(entry => string.IsNullOrWhiteSpace(entry.Title) ? entry.TweakId : entry.Title!))
                .ToList();
            return new RebootStatus(ids, titles, undone, loaded.Warning);
        }
        catch (Exception ex)
        {
            return new RebootStatus(
                Array.Empty<string>(),
                Array.Empty<string>(),
                Array.Empty<string>(),
                L.F("Nie udało się sprawdzić, czy czeka restart: {0}", ex.Message));
        }
    }

    /// <summary>
    /// Strażnik ustawień: pozycje zastosowane wcześniej, których świeża detekcja (<paramref name="states"/>) nie daje już Applied
    /// (reguła w <see cref="SettingsDrift"/>). Bez detekcji i bez zapisu; ostrzeżenie journala pomija, bo zgłasza je
    /// <see cref="PendingReboot"/> w tym samym przeliczeniu okna. Błąd odczytu nie rzuca: pusta lista i ostrzeżenie w logu.
    /// </summary>
    public IReadOnlyList<string> DriftedSettings(
        IReadOnlyDictionary<string, DetectionState> states,
        DateTimeOffset? lastBoot,
        DateTimeOffset sessionStart)
    {
        try
        {
            Journal.JournalLoadResult loaded;
            lock (_gate)
            {
                loaded = _services.Journal.Load();
            }

            return SettingsDrift.Compute(loaded.Document, _tweaks, states, _services.User.Sid, lastBoot ?? sessionStart);
        }
        catch (Exception ex)
        {
            _services.Log.Warn(Component, L.F("Nie udało się sprawdzić zastosowanych ustawień: {0}", ex.Message));
            return Array.Empty<string>();
        }
    }

    /// <summary>
    /// Historia zmian z journala (odczyt pod blokadą sesji, jak <see cref="PendingReboot"/>). <c>since</c> = ostatni start systemu
    /// albo start sesji, gdy nieznany. Błąd odczytu nie rzuca: puste wpisy i ostrzeżenie. Nazwy kont tłumaczy <paramref name="names"/>
    /// poza blokadą (może blokować na LSA).
    /// </summary>
    public HistorySnapshot LoadHistory(DateTimeOffset? lastBoot, DateTimeOffset sessionStart, IAccountNames names)
    {
        if (names is null)
        {
            throw new ArgumentNullException(nameof(names));
        }

        try
        {
            Journal.JournalLoadResult loaded;
            lock (_gate)
            {
                loaded = _services.Journal.Load();
            }

            var entries = ChangeHistory.Build(loaded.Document, Categories, lastBoot ?? sessionStart, _services.User.Sid, names.NameOf);
            return new HistorySnapshot(entries, loaded.Warning);
        }
        catch (Exception ex)
        {
            return new HistorySnapshot(Array.Empty<HistoryEntry>(), HistoryText.LoadFailed(ex.Message));
        }
    }

    public GuiOperationReport Run(string id, GuiOperation operation, bool confirmed, CancellationToken ct = default)
    {
        var tweak = Find(id, operation);
        EnsureOperationMatches(tweak, operation);

        if (GuiRules.RequiresConfirmation(tweak, operation) && !confirmed)
        {
            return Refusal(tweak, operation, L.T("Operacja wymaga potwierdzenia – nic nie zmieniono."));
        }

        if (!TryEnterWork())
        {
            return Refusal(tweak, operation, L.T("Trwa inna operacja – nic nie zmieniono."));
        }

        try
        {
            return RunLocked(tweak, operation, null, ct);
        }
        finally
        {
            ExitWork();
        }
    }

    /// <summary>
    /// Długa naprawa z oknem postępu (<see cref="GuiRules.UsesProgressWindow"/>; inna pozycja = <see cref="ArgumentException"/>):
    /// ta sama blokada, odmowa i bramka potwierdzenia co <see cref="Run"/>. <paramref name="progress"/> trafia do handlera
    /// (raporty z wątku silnika), <paramref name="stop"/> to „Zatrzymaj” – handler sprawdza go tylko między krokami.
    /// </summary>
    public GuiOperationReport RunAction(string id, bool confirmed, IProgress<ActionProgress>? progress, CancellationToken stop)
    {
        var tweak = Find(id);
        if (!GuiRules.UsesProgressWindow(tweak))
        {
            throw new ArgumentException($"Pozycja {tweak.Id} nie ma okna postępu (długiej naprawy).", nameof(id));
        }

        if (GuiRules.RequiresConfirmation(tweak, GuiOperation.Execute) && !confirmed)
        {
            return Refusal(tweak, GuiOperation.Execute, L.T("Operacja wymaga potwierdzenia – nic nie zmieniono."));
        }

        if (!TryEnterWork())
        {
            return Refusal(tweak, GuiOperation.Execute, L.T("Trwa inna operacja – nic nie zmieniono."));
        }

        try
        {
            return RunLocked(tweak, GuiOperation.Execute, progress, stop);
        }
        finally
        {
            ExitWork();
        }
    }

    /// <summary>
    /// Model okna potwierdzenia serii Apply/Undo z podglądem zmian; null, gdy okno niepotrzebne (jedna bezpieczna pozycja).
    /// Wołane poza wątkiem UI (Preview czyta rejestr i usługi, przy Apply także stan ochrony systemu); bez blokady sesji.
    /// </summary>
    public SeriesConfirmation? ConfirmationForSeries(IReadOnlyList<string> ids, GuiOperation operation, string? userName)
    {
        var tweaks = ResolveBatch(ids, operation);
        return GuiRules.SeriesRequiresConfirmation(tweaks, operation)
            ? BuildConfirmation(operation, tweaks, true, userName)
            : null;
    }

    /// <summary>
    /// Model okna potwierdzenia jednej pozycji (Apply/Undo tweaka albo Execute akcji/panelu); null, gdy pozycja go nie wymaga.
    /// </summary>
    public SeriesConfirmation? ConfirmationForItem(string id, GuiOperation operation, string? userName)
    {
        var tweak = Find(id, operation);
        EnsureOperationMatches(tweak, operation);
        return GuiRules.RequiresConfirmation(tweak, operation)
            ? BuildConfirmation(operation, new[] { tweak }, false, userName)
            : null;
    }

    private SeriesConfirmation BuildConfirmation(GuiOperation operation, IReadOnlyList<TweakDefinition> tweaks, bool isSeries, string? userName)
    {
        var restorePoint = _createRestorePoint;
        var protection = operation == GuiOperation.Apply && restorePoint ? ReadProtection() : null;
        return SeriesConfirmationBuilder.Build(operation, tweaks, isSeries, restorePoint, protection, userName, item => _engine.Preview(item), _services.Log);
    }

    /// <summary>
    /// Stan ochrony systemu do zapowiedzi w oknie; wyjątek, brak czytnika i odczyt dłuższy niż <see cref="ProtectionReadLimit"/> = null
    /// („nie udało się sprawdzić”), a seria i tak spróbuje utworzyć punkt.
    /// </summary>
    private bool? ReadProtection()
    {
        if (_protection is not { } protection)
        {
            return null;
        }

        try
        {
            // Własny wątek: zawieszonego WMI nie da się przerwać, więc po limicie zostaje porzucony, a okno się otwiera.
            var read = Task.Factory.StartNew(protection.IsEnabled, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
            return read.Wait(ProtectionReadLimit) ? read.Result : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// Seria Apply (jedno ApplyBatch, jeden punkt przywracania) albo Undo (UndoBatch, bez punktu). Ta sama blokada co Run.
    /// <paramref name="steps"/> dostaje zdarzenia kroków, <paramref name="stop"/> pomija pozostałe pozycje (tylko między krokami).
    /// </summary>
    public GuiOperationReport RunBatch(
        IReadOnlyList<string> ids,
        GuiOperation operation,
        bool confirmed,
        IProgress<BatchStepEvent>? steps = null,
        BatchStop? stop = null,
        CancellationToken ct = default)
    {
        var tweaks = ResolveBatch(ids, operation);
        if (GuiRules.SeriesRequiresConfirmation(tweaks, operation) && !confirmed)
        {
            return BatchRefusal(operation, L.T("Operacja wymaga potwierdzenia – nic nie zmieniono."));
        }

        if (!TryEnterWork())
        {
            return BatchRefusal(operation, L.T("Trwa inna operacja – nic nie zmieniono."));
        }

        try
        {
            return RunBatchLocked(tweaks, operation, steps, stop, ct);
        }
        finally
        {
            ExitWork();
        }
    }

    /// <summary>
    /// Praca pod tą samą blokadą co <see cref="Run"/> i <see cref="RunBatch"/> (np. seria usuwania aplikacji): zajęta blokada =
    /// false bez wywołania <paramref name="work"/>, więc seria tweaków i usuwanie nigdy nie biegną naraz. Wyjątek z pracy
    /// leci dalej, blokada jest zwalniana.
    /// </summary>
    public bool TryRunExclusive<T>(Func<T> work, out T result)
    {
        if (work is null)
        {
            throw new ArgumentNullException(nameof(work));
        }

        if (!TryEnterWork())
        {
            result = default!;
            return false;
        }

        try
        {
            result = work();
            return true;
        }
        finally
        {
            ExitWork();
        }
    }

    /// <summary>
    /// Blokada sesji dla operacji. Trwająca praca (detekcja, inna operacja) = false od razu. Krótki odczyt journala w tle nie jest
    /// operacją, więc czeka się na jego koniec; bez tego klik z tej samej chwili przepadał z „Trwa inna operacja”. Ten sam wątek
    /// wchodzi ponownie, jak przy zwykłej blokadzie. Udane wejście kończy <see cref="ExitWork"/>.
    /// </summary>
    private bool TryEnterWork()
    {
        // Krótkie próby zamiast jednej długiej: operacja, która weszła w tym czasie, daje odmowę od razu, a nie kolejkę.
        var waited = Stopwatch.StartNew();
        do
        {
            if (_workDepth > 0 && !Monitor.IsEntered(_gate))
            {
                return false;
            }

            if (Monitor.TryEnter(_gate, JournalReadPoll))
            {
                _workDepth++;
                return true;
            }
        }
        while (waited.Elapsed < JournalReadWait);

        return false;
    }

    private void ExitWork()
    {
        _workDepth--;
        Monitor.Exit(_gate);
    }

    private GuiOperationReport RunBatchLocked(
        List<TweakDefinition> tweaks,
        GuiOperation operation,
        IProgress<BatchStepEvent>? steps,
        BatchStop? stop,
        CancellationToken ct)
    {
        var lines = new List<GuiLogLine>();
        var partialBefore = PartialNow(tweaks);
        var batch = operation == GuiOperation.Apply
            ? ApplyBatchLines(tweaks, lines, steps, stop, ct)
            : UndoBatchSafely(tweaks, steps, stop, ct);

        var results = batch.Results;
        var byId = tweaks.ToDictionary(tweak => tweak.Id, StringComparer.Ordinal);
        foreach (var result in results)
        {
            AddResultLines(lines, byId[result.TweakId], result);
        }

        var succeeded = results.Where(result => result.IsSuccess).Select(result => result.TweakId).ToList();
        lines.Add(Line(GuiLogLevel.Info, L.F("Seria: {0} z {1} zakończonych powodzeniem.", succeeded.Count, tweaks.Count)));
        var refreshed = RefreshAfterOperation(lines);
        return new GuiOperationReport
        {
            TweakId = BatchTweakId,
            Operation = operation,
            Result = null,
            Lines = lines,
            Refreshed = refreshed,
            RequiresReboot = results.Any(result => result.RequiresReboot),
            SucceededIds = succeeded,
            PartialBefore = partialBefore,
            Batch = batch,
        };
    }

    private BatchResult ApplyBatchLines(
        List<TweakDefinition> tweaks,
        List<GuiLogLine> lines,
        IProgress<BatchStepEvent>? steps,
        BatchStop? stop,
        CancellationToken ct)
    {
        try
        {
            return ApplyViaEngine(tweaks, L.F("DSOptimizer – przed zmianami ({0})", tweaks.Count), lines, steps, stop, ct);
        }
        catch (Exception ex)
        {
            _services.Log.Fail(Component, L.F("Nieoczekiwany błąd serii Zastosuj ({0}).", tweaks.Count), ex);
            return new BatchResult { Results = tweaks.Select(tweak => Failure(tweak, ex)).ToList() };
        }
    }

    private BatchResult UndoBatchSafely(
        List<TweakDefinition> tweaks,
        IProgress<BatchStepEvent>? steps,
        BatchStop? stop,
        CancellationToken ct)
    {
        try
        {
            return _engine.UndoBatch(tweaks, steps, stop, ct);
        }
        catch (Exception ex)
        {
            _services.Log.Fail(Component, L.F("Nieoczekiwany błąd serii Cofnij ({0}).", tweaks.Count), ex);
            return new BatchResult { Results = tweaks.Select(tweak => Failure(tweak, ex)).ToList() };
        }
    }

    /// <summary>Wspólna ścieżka Apply (pojedynczy i seria): jedno ApplyBatch, ostrzeżenia i przerwanie jako linie.</summary>
    private BatchResult ApplyViaEngine(
        IReadOnlyList<TweakDefinition> tweaks,
        string restorePointDescription,
        List<GuiLogLine> lines,
        IProgress<BatchStepEvent>? steps,
        BatchStop? stop,
        CancellationToken ct)
    {
        var policy = _createRestorePoint ? RestorePointPolicy.IfAvailable : RestorePointPolicy.Skip;
        var batch = _engine.ApplyBatch(
            tweaks,
            new BatchOptions
            {
                RestorePointPolicy = policy,
                RestorePointDescription = restorePointDescription,
                Steps = steps,
                Stop = stop,
            },
            null,
            ct);
        foreach (var warning in batch.Warnings)
        {
            lines.Add(Line(GuiLogLevel.Warning, warning));
        }

        if (batch.Aborted)
        {
            lines.Add(Line(GuiLogLevel.Error, batch.AbortReason ?? L.T("Seria przerwana.")));
        }

        return batch;
    }

    private static void EnsureOperationMatches(TweakDefinition tweak, GuiOperation operation)
    {
        var matches = operation == GuiOperation.Execute ? tweak.Kind != TweakKind.Tweak : tweak.Kind == TweakKind.Tweak;
        if (!matches)
        {
            throw new ArgumentException($"Operacja {operation} nie pasuje do pozycji {tweak.Id} ({tweak.Kind}).", nameof(operation));
        }
    }

    private static TweakResult Failure(TweakDefinition tweak, Exception ex)
        => new() { TweakId = tweak.Id, Outcome = TweakOutcome.Failed, Message = L.F("Nieoczekiwany błąd: {0}", ex.Message) };

    private List<TweakDefinition> ResolveBatch(IReadOnlyList<string> ids, GuiOperation operation)
    {
        if (operation == GuiOperation.Execute)
        {
            throw new ArgumentException("Seria obsługuje tylko Apply i Undo.", nameof(operation));
        }

        if (ids is null || ids.Count == 0)
        {
            throw new ArgumentException("Seria musi zawierać co najmniej jedną pozycję.", nameof(ids));
        }

        var tweaks = ids.Distinct(StringComparer.Ordinal).Select(Find).ToList();
        var other = tweaks.FirstOrDefault(tweak => tweak.Kind != TweakKind.Tweak);
        if (other is not null)
        {
            throw new ArgumentException($"Seria dotyczy tylko pozycji kind=tweak ({other.Id}).", nameof(ids));
        }

        return tweaks;
    }

    private GuiOperationReport BatchRefusal(GuiOperation operation, string text) => new()
    {
        TweakId = BatchTweakId,
        Operation = operation,
        Result = null,
        Lines = new[] { Line(GuiLogLevel.Warning, text) },
    };

    private GuiOperationReport RunLocked(TweakDefinition tweak, GuiOperation operation, IProgress<ActionProgress>? progress, CancellationToken ct)
    {
        var lines = new List<GuiLogLine>();
        var partialBefore = PartialNow(new[] { tweak });
        TweakResult result;
        try
        {
            result = CallEngine(tweak, operation, lines, progress, ct);
        }
        catch (Exception ex)
        {
            _services.Log.Fail(Component, L.F("Nieoczekiwany błąd operacji {0} {1}.", operation, tweak.Id), ex);
            result = Failure(tweak, ex);
        }

        AddResultLines(lines, tweak, result);
        var refreshed = RefreshAfterOperation(lines);
        return new GuiOperationReport
        {
            TweakId = tweak.Id,
            Operation = operation,
            Result = result,
            Lines = lines,
            Refreshed = refreshed,
            RequiresReboot = result.RequiresReboot,
            PartialBefore = partialBefore,
        };
    }

    private TweakResult CallEngine(
        TweakDefinition tweak,
        GuiOperation operation,
        List<GuiLogLine> lines,
        IProgress<ActionProgress>? progress,
        CancellationToken ct)
    {
        switch (operation)
        {
            case GuiOperation.Undo:
                return _engine.Undo(tweak, null, ct);
            case GuiOperation.Execute:
                return _engine.Execute(tweak, null, progress, ct);
            default:
                var results = ApplyViaEngine(new[] { tweak }, L.F("DSOptimizer – przed {0}", tweak.Id), lines, null, null, ct).Results;
                return results.Count > 0
                    ? results[0]
                    : new TweakResult { TweakId = tweak.Id, Outcome = TweakOutcome.Failed, Message = L.T("Silnik nie zwrócił wyniku.") };
        }
    }

    private void AddResultLines(List<GuiLogLine> lines, TweakDefinition tweak, TweakResult result)
    {
        var level = result.IsSuccess
            ? GuiLogLevel.Info
            : result.Outcome is TweakOutcome.Refused or TweakOutcome.Skipped or TweakOutcome.NotSupported
                ? GuiLogLevel.Warning
                : GuiLogLevel.Error;
        var text = $"{tweak.Title}: {GuiText.OutcomeName(result.Outcome)}";
        if (result.Outcome == TweakOutcome.Skipped && string.Equals(result.Message, TweakEngine.StoppedMessage, StringComparison.Ordinal))
        {
            // „Pominięto” już jest w nazwie wyniku – bez powtórzenia „Pominięte” z komunikatu silnika.
            text = L.F("{0} – zatrzymano.", text);
        }
        else if (!string.IsNullOrWhiteSpace(result.Message))
        {
            var message = GuiText.OneLine(result.Message!, GuiText.MaxResultMessageLength);
            if (string.Equals(message, result.Message, StringComparison.Ordinal))
            {
                text += $" – {message}";
            }
            else
            {
                // Dziennik w oknie: jedna czytelna linia; pełny tekst (wielolinijkowy albo długi) tylko w pliku logu.
                text = L.F("{0} – {1} (pełny wynik w pliku logu)", text, message);
                _services.Log.Info(Component, L.F("{0}: pełny wynik:{1}{2}", tweak.Id, Environment.NewLine, result.Message));
            }
        }

        lines.Add(Line(level, text));
        foreach (var warning in result.Warnings)
        {
            lines.Add(Line(GuiLogLevel.Warning, warning));
        }

        foreach (var item in result.NotRestored)
        {
            lines.Add(Line(GuiLogLevel.Error, L.F("Nie przywrócono: {0}", item)));
        }

        if (result.RequiresReboot)
        {
            lines.Add(Line(GuiLogLevel.Warning, L.T("Wymagany restart, żeby zmiana zadziałała.")));
        }

        if (result.EffectAfter is { } effect)
        {
            lines.Add(Line(GuiLogLevel.Info, GuiText.EffectNote(effect)));
        }
    }

    private GuiOperationReport Refusal(TweakDefinition tweak, GuiOperation operation, string text) => new()
    {
        TweakId = tweak.Id,
        Operation = operation,
        Result = null,
        Lines = new[] { Line(GuiLogLevel.Warning, text) },
    };

    private GuiLogLine Line(GuiLogLevel level, string text) => new(_services.Clock.UtcNow, level, text);

    private Dictionary<string, DetectionState> DetectAllCore(
        IProgress<KeyValuePair<string, DetectionState>>? progress,
        CancellationToken ct)
    {
        var states = new Dictionary<string, DetectionState>(StringComparer.Ordinal);
        foreach (var tweak in _tweaks)
        {
            ct.ThrowIfCancellationRequested();
            var state = _engine.Detect(tweak, ct);
            states[tweak.Id] = state;
            progress?.Report(new KeyValuePair<string, DetectionState>(tweak.Id, state));
        }

        return states;
    }

    /// <summary>
    /// Pozycje zastosowane częściowo tuż przed operacją; sprawdzane tylko te, których skutek na coś czeka. Błąd odczytu = pominięta
    /// (tylko baner na tym traci), a operacja i tak zgłosi go sama.
    /// </summary>
    private List<string> PartialNow(IEnumerable<TweakDefinition> tweaks)
    {
        var partial = new List<string>();
        foreach (var tweak in tweaks.Where(tweak => tweak.EffectAfter is not null))
        {
            try
            {
                if (_engine.Detect(tweak, CancellationToken.None) == DetectionState.Partial)
                {
                    partial.Add(tweak.Id);
                }
            }
            catch (Exception ex)
            {
                _services.Log.Fail(Component, L.F("Detekcja {0} przerwana nieoczekiwanym błędem.", tweak.Id), ex);
            }
        }

        return partial;
    }

    /// <summary>
    /// Detekcja wszystkich tweaków po operacji (system już zmieniony, więc raport musi przetrwać): wyjątek detekcji
    /// jednej pozycji = Unknown („Nieznany (błąd detekcji)”) + linia Error w raporcie + Fail w logu; reszta biegnie dalej.
    /// </summary>
    private Dictionary<string, DetectionState> RefreshAfterOperation(List<GuiLogLine> lines)
    {
        var states = new Dictionary<string, DetectionState>(StringComparer.Ordinal);
        foreach (var tweak in _tweaks)
        {
            try
            {
                states[tweak.Id] = _engine.Detect(tweak, CancellationToken.None);
            }
            catch (Exception ex)
            {
                _services.Log.Fail(Component, L.F("Detekcja {0} po operacji przerwana nieoczekiwanym błędem.", tweak.Id), ex);
                states[tweak.Id] = DetectionState.Unknown;
                lines.Add(Line(GuiLogLevel.Error, L.F("{0}: nie udało się sprawdzić stanu po operacji – {1}", tweak.Title, ex.Message)));
            }
        }

        return states;
    }

    /// <summary>
    /// Pozycja dla operacji na jednym id. Tylko przy cofaniu także pozycja wycofana (<see cref="RetiredTweaks"/>): nie ma jej na liście,
    /// a „Cofnij” w Historii zmian ma dalej działać. Katalog ma pierwszeństwo.
    /// </summary>
    private TweakDefinition Find(string id, GuiOperation operation)
        => operation == GuiOperation.Undo && id is not null && !_byId.ContainsKey(id) && RetiredTweaks.Find(id) is { } retired
            ? retired
            : Find(id!);

    private TweakDefinition Find(string id)
    {
        if (id is null || !_byId.TryGetValue(id, out var tweak))
        {
            throw new ArgumentException($"Nieznane id pozycji: {id}.", nameof(id));
        }

        return tweak;
    }

    private static List<GuiCategory> BuildCategories(IReadOnlyList<TweakDefinition> definitions)
    {
        var ids = definitions.Select(item => item.Category).Distinct(StringComparer.Ordinal).ToList();
        var ordered = GuiText.CategoryOrder.Where(ids.Contains)
            .Concat(ids.Where(item => !GuiText.CategoryOrder.Contains(item)).OrderBy(item => item, StringComparer.Ordinal))
            .ToList();
        return ordered
            .Select(category => new GuiCategory(
                category,
                GuiText.CategoryName(category),
                definitions.Where(item => item.Category == category).ToList()))
            .ToList();
    }
}