using System;
using System.Linq;
using DSOptimizer.Core.Abstractions;
using DSOptimizer.Core.Apps;
using DSOptimizer.Core.Engine;
using DSOptimizer.Core.Gui;
using DSOptimizer.Core.Install;
using DSOptimizer.Core.Model;
using Xunit;

namespace DSOptimizer.Tests.Unit.Gui;

public class BatchRunTests
{
    private static readonly DateTimeOffset T0 = new(2026, 10, 20, 10, 0, 0, TimeSpan.Zero);

    private static SeriesConfirmation Confirmation(GuiOperation op, bool restorePoint, int items = 3)
        => new(
            op,
            "t",
            "s",
            Array.Empty<SeriesFact>(),
            Enumerable.Range(1, items)
                .Select(i => new SeriesItem("id" + i, "Pozycja " + i, RiskLevel.Safe, "", Array.Empty<string>(), Array.Empty<string>(), Array.Empty<SeriesFact>()))
                .ToList(),
            "Zastosuj",
            restorePoint);

    private static TweakResult Result(string id, TweakOutcome outcome, string? message = null, bool reboot = false,
        string[]? notRestored = null, string[]? warnings = null)
        => new()
        {
            TweakId = id,
            Outcome = outcome,
            Message = message,
            RequiresReboot = reboot,
            NotRestored = notRestored ?? Array.Empty<string>(),
            Warnings = warnings ?? Array.Empty<string>(),
        };

    private static GuiOperationReport Report(BatchResult batch)
        => new() { TweakId = "series", Operation = GuiOperation.Apply, Batch = batch };

    private static BatchRun CompleteOne(TweakResult result, GuiOperation op = GuiOperation.Apply)
    {
        var run = new BatchRun(Confirmation(op, false, 1));
        run.Complete(Report(new BatchResult { Results = new[] { result } }));
        return run;
    }

    [Fact]
    public void Complete_RefusalWithoutBatch_FailsWithReportLine()
    {
        var run = new BatchRun(Confirmation(GuiOperation.RemoveApps, true, 1));
        var refusal = new GuiOperationReport
        {
            TweakId = "usuwanie",
            Operation = GuiOperation.RemoveApps,
            Lines = new[] { new GuiLogLine(T0, GuiLogLevel.Warning, "Trwa inna operacja – nic nie zmieniono.") },
        };

        run.Complete(refusal);

        Assert.True(run.IsFinished);
        Assert.All(run.Steps, step => Assert.Equal(new[] { "Trwa inna operacja – nic nie zmieniono." }, step.Details));
    }

    [Fact]
    public void Complete_NoBatchNoLines_FailsWithGenericText()
    {
        var run = new BatchRun(Confirmation(GuiOperation.Apply, false, 1));

        run.Complete(new GuiOperationReport { TweakId = "series", Operation = GuiOperation.Apply });

        Assert.Equal(new[] { "Brak wyniku serii." }, run.Steps[0].Details);
    }

    [Fact]
    public void New_ApplyWithRestorePoint_StepsWaiting()
    {
        var run = new BatchRun(Confirmation(GuiOperation.Apply, true));

        Assert.Equal(new[] { "Punkt przywracania", "Pozycja 1", "Pozycja 2", "Pozycja 3" }, run.Steps.Select(s => s.Title));
        Assert.All(run.Steps, s => Assert.Equal(BatchStepState.Waiting, s.State));
        Assert.All(run.Steps, s => Assert.Equal("Czeka", s.StatusText));
        Assert.Null(run.Steps[0].TweakId);
        Assert.Equal("id1", run.Steps[1].TweakId);
        Assert.Equal("Zastosowywanie zmian", run.Title);
        Assert.Equal("krok 1 z 4", run.Subtitle);
        Assert.Equal(0, run.Progress);
        Assert.False(run.IsFinished);
    }

    [Fact]
    public void New_Undo_HasNoRestorePointAndUndoTitle()
    {
        var run = new BatchRun(Confirmation(GuiOperation.Undo, false));

        Assert.Equal(3, run.Steps.Count);
        Assert.Equal("Cofanie zmian", run.Title);
        Assert.Equal("krok 1 z 3", run.Subtitle);
    }

    [Fact]
    public void OnStep_StartedThenFinished_UpdatesStateAndCounter()
    {
        var run = new BatchRun(Confirmation(GuiOperation.Apply, true));
        var changes = 0;
        run.Changed += (_, _) => changes++;

        run.OnStep(new BatchStepEvent(0, 4, BatchStepKind.RestorePoint, null, BatchStepPhase.Started, T0));
        Assert.Equal(BatchStepState.Running, run.Steps[0].State);
        Assert.Equal("W toku", run.Steps[0].StatusText);

        run.OnStep(new BatchStepEvent(0, 4, BatchStepKind.RestorePoint, null, BatchStepPhase.Finished, T0.AddSeconds(3),
            RestorePoint: new RestorePointResult(RestorePointStatus.Created, null)));
        Assert.Equal(BatchStepState.Done, run.Steps[0].State);
        Assert.Equal("Utworzony, 3 s", run.Steps[0].StatusText);
        Assert.Equal(0.25, run.Progress, 3);

        run.OnStep(new BatchStepEvent(1, 4, BatchStepKind.Item, "id1", BatchStepPhase.Started, T0));
        Assert.Equal("krok 2 z 4", run.Subtitle);
        Assert.Equal(BatchStepState.Running, run.Steps[1].State);

        run.OnStep(new BatchStepEvent(1, 4, BatchStepKind.Item, "id1", BatchStepPhase.Finished, T0,
            Result: Result("id1", TweakOutcome.Applied)));
        Assert.Equal(BatchStepState.Done, run.Steps[1].State);
        Assert.Equal("Zastosowane i sprawdzone", run.Steps[1].StatusText);
        Assert.Equal(0.5, run.Progress, 3);
        Assert.Equal(4, changes);
    }

    [Theory]
    [InlineData(TweakOutcome.Applied, BatchStepState.Done, "Zastosowane i sprawdzone")]
    [InlineData(TweakOutcome.PendingReboot, BatchStepState.Done, "Zastosowane, po restarcie")]
    [InlineData(TweakOutcome.AlreadyApplied, BatchStepState.Done, "Było już zastosowane")]
    [InlineData(TweakOutcome.Undone, BatchStepState.Done, "Cofnięte i sprawdzone")]
    [InlineData(TweakOutcome.UndoneFromDefaults, BatchStepState.Done, "Cofnięte do wartości domyślnych")]
    [InlineData(TweakOutcome.NotSupported, BatchStepState.Warning, "Nieobsługiwane w tym systemie")]
    [InlineData(TweakOutcome.Refused, BatchStepState.Warning, "Odmowa")]
    [InlineData(TweakOutcome.Skipped, BatchStepState.Skipped, "Pominięte")]
    [InlineData(TweakOutcome.Failed, BatchStepState.Failed, "Błąd")]
    [InlineData(TweakOutcome.FailedRolledBack, BatchStepState.Failed, "Błąd")]
    [InlineData(TweakOutcome.FailedRollbackIncomplete, BatchStepState.Failed, "Błąd")]
    [InlineData(TweakOutcome.UndoIncomplete, BatchStepState.Failed, "Błąd")]
    public void Complete_OutcomeTexts(TweakOutcome outcome, BatchStepState state, string text)
    {
        var run = CompleteOne(Result("id1", outcome, "komunikat"));

        Assert.Equal(state, run.Steps[0].State);
        Assert.Equal(text, run.Steps[0].StatusText);
    }

    [Fact]
    public void Complete_SkippedByStop_UsesStoppedText()
    {
        var run = CompleteOne(Result("id1", TweakOutcome.Skipped, TweakEngine.StoppedMessage));

        Assert.Equal(BatchStepState.Skipped, run.Steps[0].State);
        Assert.Equal("Pominięte – zatrzymano", run.Steps[0].StatusText);
    }

    [Fact]
    public void Complete_Refused_DetailsIsMessage()
    {
        var run = CompleteOne(Result("id1", TweakOutcome.Refused, "Wymaga konta administratora."));

        Assert.Equal(new[] { "Wymaga konta administratora." }, run.Steps[0].Details);
    }

    [Fact]
    public void Complete_RolledBack_ExplainsRollback()
    {
        var run = CompleteOne(Result("id1", TweakOutcome.FailedRolledBack, "Weryfikacja nie przeszła."));

        Assert.Equal(new[] { "Weryfikacja nie przeszła.", "Zmiana została wycofana, stan jak przed operacją." }, run.Steps[0].Details);
    }

    [Fact]
    public void Complete_RollbackIncomplete_ListsNotRestored()
    {
        var run = CompleteOne(Result("id1", TweakOutcome.FailedRollbackIncomplete, "Błąd.", notRestored: new[] { "HKLM\\A", "Usługa B" }));

        Assert.Equal(new[] { "Błąd.", "Nie wszystko udało się wycofać:", "HKLM\\A", "Usługa B" }, run.Steps[0].Details);
        Assert.DoesNotContain(run.Steps[0].Details, d => d.Contains("została wycofana"));
    }

    [Fact]
    public void Complete_UndoIncomplete_ListsNotRestored()
    {
        var run = CompleteOne(Result("id1", TweakOutcome.UndoIncomplete, null, notRestored: new[] { "X" }), GuiOperation.Undo);

        Assert.Equal(new[] { "Nie wszystko udało się przywrócić:", "X" }, run.Steps[0].Details);
    }

    [Fact]
    public void Complete_Failed_DoesNotClaimRollback()
    {
        var run = CompleteOne(Result("id1", TweakOutcome.Failed, "Coś padło."));

        Assert.Equal(new[] { "Coś padło." }, run.Steps[0].Details);
        Assert.DoesNotContain("wycofana", run.ResultText());
    }

    [Fact]
    public void Complete_ResultWarnings_AppendedToDetails()
    {
        var run = CompleteOne(Result("id1", TweakOutcome.Failed, "M", warnings: new[] { "W1" }));

        Assert.Equal(new[] { "M", "W1" }, run.Steps[0].Details);
    }

    [Fact]
    public void Complete_OverridesEventStates()
    {
        var run = new BatchRun(Confirmation(GuiOperation.Apply, false, 1));
        run.OnStep(new BatchStepEvent(0, 1, BatchStepKind.Item, "id1", BatchStepPhase.Started, T0));

        run.Complete(Report(new BatchResult { Results = new[] { Result("id1", TweakOutcome.Failed, "x") } }));

        Assert.Equal(BatchStepState.Failed, run.Steps[0].State);
        Assert.True(run.IsFinished);
        Assert.Equal(1.0, run.Progress);
    }

    [Fact]
    public void Complete_RestorePointDuration()
    {
        var run = new BatchRun(Confirmation(GuiOperation.Apply, true, 1));
        run.OnStep(new BatchStepEvent(0, 2, BatchStepKind.RestorePoint, null, BatchStepPhase.Started, T0));
        run.OnStep(new BatchStepEvent(0, 2, BatchStepKind.RestorePoint, null, BatchStepPhase.Finished, T0.AddSeconds(4.2)));

        run.Complete(Report(new BatchResult
        {
            RestorePoint = new RestorePointResult(RestorePointStatus.Created, null),
            Results = new[] { Result("id1", TweakOutcome.Applied) },
        }));

        Assert.Equal("Utworzony, 5 s", run.Steps[0].StatusText);
        Assert.Equal(BatchStepState.Done, run.Steps[0].State);
    }

    [Fact]
    public void Complete_RestorePointNoTimes_PlainCreated()
    {
        var run = new BatchRun(Confirmation(GuiOperation.Apply, true, 1));

        run.Complete(Report(new BatchResult
        {
            RestorePoint = new RestorePointResult(RestorePointStatus.Created, null),
            Results = new[] { Result("id1", TweakOutcome.Applied) },
        }));

        Assert.Equal("Utworzony", run.Steps[0].StatusText);
    }

    [Fact]
    public void Complete_RestorePointFailed_WarningAndListed()
    {
        var run = new BatchRun(Confirmation(GuiOperation.Apply, true, 1));

        run.Complete(Report(new BatchResult
        {
            RestorePoint = new RestorePointResult(RestorePointStatus.ProtectionDisabled, "Ochrona systemu wyłączona."),
            Warnings = new[] { "Ochrona systemu wyłączona." },
            Results = new[] { Result("id1", TweakOutcome.Applied) },
        }));

        Assert.Equal("Nie powstał", run.Steps[0].StatusText);
        Assert.Equal(BatchStepState.Warning, run.Steps[0].State);
        Assert.Equal(new[] { "Ochrona systemu wyłączona." }, run.Warnings);
    }

    /// <summary>Powód braku punktu stoi raz, przy jego kroku, zwykłym językiem i z drogą naprawy; pozostałe ostrzeżenia zostają.</summary>
    [Fact]
    public void Complete_ProtectionOff_ReasonOnceWithoutCode()
    {
        var run = new BatchRun(Confirmation(GuiOperation.Apply, true, 1));

        run.Complete(Report(new BatchResult
        {
            RestorePoint = new RestorePointResult(RestorePointStatus.ProtectionDisabled, "Ochrona systemu jest wyłączona.", 1058),
            Warnings = new[] { TweakEngine.RestorePointFailedText("Ochrona systemu jest wyłączona."), "Inne ostrzeżenie." },
            Results = new[] { Result("id1", TweakOutcome.Applied) },
        }));

        Assert.Equal(new[] { "Ochrona systemu jest wyłączona. Włączysz ją w „Naprawach i narzędziach”, pozycja „Ochrona systemu”." }, run.Steps[0].Details);
        Assert.Equal(new[] { "Inne ostrzeżenie." }, run.Warnings);
    }

    /// <summary>Inny powód zostaje dosłownie, z kodem, bo to jedyna informacja, i bez odsyłania do ochrony systemu.</summary>
    [Fact]
    public void Complete_OtherRestorePointFailure_KeepsReasonOnceAndWithCode()
    {
        const string reason = "SystemRestore.CreateRestorePoint zwrócił kod 5 – ochrona systemu może być wyłączona.";
        var run = new BatchRun(Confirmation(GuiOperation.Apply, true, 1));

        run.Complete(Report(new BatchResult
        {
            RestorePoint = new RestorePointResult(RestorePointStatus.Failed, reason, 5),
            Warnings = new[] { TweakEngine.RestorePointFailedText(reason) },
            Results = new[] { Result("id1", TweakOutcome.Applied) },
        }));

        Assert.Equal(new[] { reason }, run.Steps[0].Details);
        Assert.Empty(run.Warnings);
    }

    /// <summary>Bez kroku punktu ostrzeżenie jest jedynym miejscem z powodem, więc zostaje.</summary>
    [Fact]
    public void Complete_NoRestorePointStep_WarningStays()
    {
        var warning = TweakEngine.RestorePointFailedText("Błąd WMI.");
        var run = new BatchRun(Confirmation(GuiOperation.Apply, false, 1));

        run.Complete(Report(new BatchResult
        {
            RestorePoint = new RestorePointResult(RestorePointStatus.Failed, "Błąd WMI."),
            Warnings = new[] { warning },
            Results = new[] { Result("id1", TweakOutcome.Applied) },
        }));

        Assert.Equal(new[] { warning }, run.Warnings);
    }

    [Fact]
    public void Complete_RemoveApps_WithProgram_RestorePointFailed_IsFailureStep()
    {
        // Seria z programem pyta „Kontynuować bez punktu?” – czerwony krok jak w renderze pytania.
        var run = new BatchRun(Confirmation(GuiOperation.RemoveApps, true, 1) with { RestorePointRequired = true });

        run.Complete(Report(new BatchResult
        {
            RestorePoint = new RestorePointResult(RestorePointStatus.ProtectionDisabled, "Ochrona systemu na dysku C: jest wyłączona."),
            Results = new[] { Result("id1", TweakOutcome.Removed) },
        }));

        Assert.Equal("Nie powstał", run.Steps[0].StatusText);
        Assert.Equal(BatchStepState.Failed, run.Steps[0].State);
    }

    [Fact]
    public void Complete_RemoveApps_StoreOnly_RestorePointFailed_IsWarningStep()
    {
        // Seria samych aplikacji ze Sklepu idzie dalej bez pytania – krok żółty (Warning) jak w tweakach.
        var run = new BatchRun(Confirmation(GuiOperation.RemoveApps, true, 1));

        run.Complete(Report(new BatchResult
        {
            RestorePoint = new RestorePointResult(RestorePointStatus.Failed, "Błąd WMI."),
            Warnings = new[] { "Punkt przywracania nie powstał: Błąd WMI." },
            Results = new[] { Result("id1", TweakOutcome.Removed) },
        }));

        Assert.Equal("Nie powstał", run.Steps[0].StatusText);
        Assert.Equal(BatchStepState.Warning, run.Steps[0].State);
        Assert.Equal(new[] { "Błąd WMI." }, run.Steps[0].Details);
        Assert.Empty(run.Warnings);
    }

    [Fact]
    public void Complete_RemoveApps_FailedIsNieUdaloSie_WithoutRepeatedPrefix()
    {
        var run = new BatchRun(Confirmation(GuiOperation.RemoveApps, false, 1));

        run.Complete(Report(new BatchResult { Results = new[] { Result("id1", TweakOutcome.Failed, AppsText.StillPresent + " Deinstalator zakończył się kodem 2.") } }));

        Assert.Equal("Nie udało się", run.Steps[0].StatusText);
        Assert.Equal(BatchStepState.Failed, run.Steps[0].State);
        Assert.Equal(new[] { "Aplikacja nadal jest na komputerze. Deinstalator zakończył się kodem 2." }, run.Steps[0].Details);
    }

    [Fact]
    public void Fail_RemoveApps_StepsSayNieUdaloSie()
    {
        var run = new BatchRun(Confirmation(GuiOperation.RemoveApps, false, 1));

        run.Fail("Nieoczekiwany błąd: x");

        Assert.Equal("Nie udało się", run.Steps[0].StatusText);
    }

    [Theory]
    [InlineData(1, "1 aplikacja dokończy usuwanie po ponownym uruchomieniu komputera.")]
    [InlineData(3, "3 aplikacje dokończą usuwanie po ponownym uruchomieniu komputera.")]
    [InlineData(5, "5 aplikacji dokończy usuwanie po ponownym uruchomieniu komputera.")]
    public void Complete_RemoveApps_RebootTextForRemoval(int count, string expected)
    {
        var run = new BatchRun(Confirmation(GuiOperation.RemoveApps, false, count));

        run.Complete(Report(new BatchResult
        {
            Results = Enumerable.Range(1, count).Select(i => Result("id" + i, i % 2 == 0 ? TweakOutcome.NotConfirmed : TweakOutcome.Removed, reboot: true)).ToList(),
        }));

        Assert.Equal(expected, run.RebootText);
        Assert.EndsWith("Wymagany restart. " + expected, run.ResultText());
    }

    [Fact]
    public void Complete_Apply_RebootTextAndFailureUnchanged()
    {
        var run = new BatchRun(Confirmation(GuiOperation.Apply, false, 2));

        run.Complete(Report(new BatchResult
        {
            Results = new[] { Result("id1", TweakOutcome.PendingReboot, reboot: true), Result("id2", TweakOutcome.Failed, "x") },
        }));

        Assert.Equal("1 zmiana zadziała dopiero po ponownym uruchomieniu komputera.", run.RebootText);
        Assert.Equal("Błąd", run.Steps[1].StatusText);
    }

    [Fact]
    public void Complete_Stopped_TitleStopped()
    {
        var run = new BatchRun(Confirmation(GuiOperation.Apply, false, 2));

        run.Complete(Report(new BatchResult
        {
            Stopped = true,
            Results = new[] { Result("id1", TweakOutcome.Applied), Result("id2", TweakOutcome.Skipped, TweakEngine.StoppedMessage) },
        }));

        Assert.Equal("Zatrzymano", run.Title);
        Assert.Equal("1 z 2 zastosowane", run.Subtitle);
    }

    [Fact]
    public void Complete_StopOnLastStep_TitleFinished()
    {
        var run = new BatchRun(Confirmation(GuiOperation.Undo, false, 2));

        run.Complete(Report(new BatchResult
        {
            Stopped = false,
            Results = new[] { Result("id1", TweakOutcome.Undone), Result("id2", TweakOutcome.Undone) },
        }));

        Assert.Equal("Zakończono", run.Title);
        Assert.Equal("2 z 2 cofnięte", run.Subtitle);
    }

    [Fact]
    public void Complete_Warnings_MergedWithAbortReasonWithoutDuplicates()
    {
        var run = new BatchRun(Confirmation(GuiOperation.Apply, false, 1));

        run.Complete(Report(new BatchResult
        {
            Aborted = true,
            AbortReason = "Przerwano.",
            Warnings = new[] { "A", "A", "Przerwano." },
            Results = new[] { Result("id1", TweakOutcome.Applied) },
        }));

        Assert.Equal(new[] { "A", "Przerwano." }, run.Warnings);
    }

    [Fact]
    public void Complete_MissingResult_StepSkipped()
    {
        var run = new BatchRun(Confirmation(GuiOperation.Apply, false, 2));

        run.Complete(Report(new BatchResult { Results = new[] { Result("id1", TweakOutcome.Applied) } }));

        Assert.Equal(BatchStepState.Skipped, run.Steps[1].State);
        Assert.Equal("Pominięte", run.Steps[1].StatusText);
    }

    [Fact]
    public void Complete_NoBatch_FailsHonestly()
    {
        var run = new BatchRun(Confirmation(GuiOperation.Apply, false, 1));

        run.Complete(new GuiOperationReport { TweakId = "x", Operation = GuiOperation.Apply });

        Assert.Equal("Zakończono z błędem", run.Title);
        Assert.Equal(BatchStepState.Failed, run.Steps[0].State);
    }

    [Fact]
    public void Complete_Reboot_CountsOnlySuccessful()
    {
        var run = new BatchRun(Confirmation(GuiOperation.Apply, false, 3));

        run.Complete(Report(new BatchResult
        {
            Results = new[]
            {
                Result("id1", TweakOutcome.PendingReboot, reboot: true),
                Result("id2", TweakOutcome.Failed, reboot: true),
                Result("id3", TweakOutcome.Applied),
            },
        }));

        Assert.Equal(1, run.RebootCount);
        Assert.Equal("1 zmiana zadziała dopiero po ponownym uruchomieniu komputera.", run.RebootText);
    }

    [Fact]
    public void Complete_NoReboot_TextNull()
    {
        var run = CompleteOne(Result("id1", TweakOutcome.Applied));

        Assert.Equal(0, run.RebootCount);
        Assert.Null(run.RebootText);
    }

    [Theory]
    [InlineData(1, "1 zmiana zadziała dopiero po ponownym uruchomieniu komputera.")]
    [InlineData(2, "2 zmiany zadziałają dopiero po ponownym uruchomieniu komputera.")]
    [InlineData(5, "5 zmian zadziała dopiero po ponownym uruchomieniu komputera.")]
    [InlineData(12, "12 zmian zadziała dopiero po ponownym uruchomieniu komputera.")]
    [InlineData(22, "22 zmiany zadziałają dopiero po ponownym uruchomieniu komputera.")]
    public void RebootText_Plural(int count, string expected)
        => Assert.Equal(expected, GuiText.RebootBannerText(count));

    [Fact]
    public void Fail_MarksUnfinishedStepsAsFailed()
    {
        var run = new BatchRun(Confirmation(GuiOperation.Apply, false, 3));
        run.OnStep(new BatchStepEvent(0, 3, BatchStepKind.Item, "id1", BatchStepPhase.Started, T0));
        run.OnStep(new BatchStepEvent(0, 3, BatchStepKind.Item, "id1", BatchStepPhase.Finished, T0, Result: Result("id1", TweakOutcome.Applied)));
        run.OnStep(new BatchStepEvent(1, 3, BatchStepKind.Item, "id2", BatchStepPhase.Started, T0));

        run.Fail("Wyjątek serii.");

        Assert.Equal(BatchStepState.Done, run.Steps[0].State);
        Assert.Equal(BatchStepState.Failed, run.Steps[1].State);
        Assert.Equal(BatchStepState.Failed, run.Steps[2].State);
        Assert.Equal("Błąd", run.Steps[2].StatusText);
        Assert.Equal(new[] { "Wyjątek serii." }, run.Steps[2].Details);
        Assert.Equal("Zakończono z błędem", run.Title);
        Assert.Equal("1 z 3 zastosowane", run.Subtitle);
        Assert.True(run.IsFinished);
    }

    [Fact]
    public void ResultText_ContainsAllSections()
    {
        var run = new BatchRun(Confirmation(GuiOperation.Apply, false, 2));
        run.Complete(Report(new BatchResult
        {
            Warnings = new[] { "Ostrzeżenie serii" },
            Results = new[]
            {
                Result("id1", TweakOutcome.PendingReboot, reboot: true),
                Result("id2", TweakOutcome.FailedRolledBack, "Padło."),
            },
        }));

        var expected = string.Join(
            "\r\n",
            "Zakończono: 1 z 2 zastosowane",
            "Pozycja 1 – Zastosowane, po restarcie",
            "Pozycja 2 – Błąd",
            "  Padło.",
            "  Zmiana została wycofana, stan jak przed operacją.",
            "Ostrzeżenie serii",
            "Wymagany restart. 1 zmiana zadziała dopiero po ponownym uruchomieniu komputera.");
        Assert.Equal(expected, run.ResultText());
    }

    [Fact]
    public void Complete_IgnoresLateEvents()
    {
        var run = CompleteOne(Result("id1", TweakOutcome.Applied));
        var changes = 0;
        run.Changed += (_, _) => changes++;

        run.OnStep(new BatchStepEvent(0, 1, BatchStepKind.Item, "id1", BatchStepPhase.Started, T0));

        Assert.Equal(BatchStepState.Done, run.Steps[0].State);
        Assert.Equal("Zastosowane i sprawdzone", run.Steps[0].StatusText);
        Assert.Equal(0, changes);
    }

    [Fact]
    public void New_RemoveApps_HasRemovalTitle_AndOptionalRestorePoint()
    {
        var withPoint = new BatchRun(Confirmation(GuiOperation.RemoveApps, true, 2));
        var withoutPoint = new BatchRun(Confirmation(GuiOperation.RemoveApps, false, 2));

        Assert.Equal("Usuwanie aplikacji", withPoint.Title);
        Assert.Equal(new[] { "Punkt przywracania", "Pozycja 1", "Pozycja 2" }, withPoint.Steps.Select(s => s.Title));
        Assert.Equal(2, withoutPoint.Steps.Count);
        Assert.Equal("Usuwanie aplikacji", withoutPoint.Title);
    }

    [Fact]
    public void RemoveApps_StepTexts_RemovedAlreadyGoneNotConfirmedFailed()
    {
        var run = new BatchRun(Confirmation(GuiOperation.RemoveApps, false, 4));
        run.Complete(Report(new BatchResult
        {
            Results = new[]
            {
                Result("id1", TweakOutcome.Removed, warnings: new[] { AppsText.CleanupHint("https://example.invalid") }),
                Result("id2", TweakOutcome.Removed, AppsText.AlreadyGone),
                Result("id3", TweakOutcome.NotConfirmed, AppsText.NotConfirmed),
                Result("id4", TweakOutcome.Failed, AppsText.StillPresent),
            },
        }));

        Assert.Equal(BatchStepState.Done, run.Steps[0].State);
        Assert.Equal("Usunięte i sprawdzone", run.Steps[0].StatusText);
        Assert.Equal(new[] { AppsText.CleanupHint("https://example.invalid") }, run.Steps[0].Details);
        Assert.Equal(BatchStepState.Done, run.Steps[1].State);
        Assert.Equal("Nie było już na komputerze", run.Steps[1].StatusText);
        Assert.Empty(run.Steps[1].Details);
        Assert.Equal(BatchStepState.Warning, run.Steps[2].State);
        Assert.Equal(AppsText.NotConfirmed, run.Steps[2].StatusText);
        Assert.Empty(run.Steps[2].Details);
        Assert.Equal(BatchStepState.Failed, run.Steps[3].State);
        Assert.Equal("Nie udało się", run.Steps[3].StatusText);
        Assert.Equal(new[] { "Aplikacja nadal jest na komputerze." }, run.Steps[3].Details);
        Assert.Equal("Zakończono", run.Title);
        Assert.Equal("2 z 4 usunięte", run.Subtitle);
    }

    [Fact]
    public void RemoveApps_NotConfirmedWithOwnReason_ShowsReasonInDetails()
    {
        var run = new BatchRun(Confirmation(GuiOperation.RemoveApps, false, 1));
        run.Complete(Report(new BatchResult { Results = new[] { Result("id1", TweakOutcome.NotConfirmed, AppsText.NotConfirmedUntilReboot, reboot: true) } }));

        Assert.Equal(BatchStepState.Warning, run.Steps[0].State);
        Assert.Equal("Nie potwierdzono", run.Steps[0].StatusText);
        Assert.Equal(new[] { AppsText.NotConfirmedUntilReboot }, run.Steps[0].Details);
    }

    [Fact]
    public void RemoveApps_RemovedWithReboot_CountsForRebootBanner()
    {
        var run = new BatchRun(Confirmation(GuiOperation.RemoveApps, false, 1));
        run.Complete(Report(new BatchResult { Results = new[] { Result("id1", TweakOutcome.Removed, reboot: true) } }));

        Assert.Equal(1, run.RebootCount);
    }

    [Fact]
    public void RemoveApps_NotConfirmedWithReboot_CountsForRebootBanner()
    {
        var run = new BatchRun(Confirmation(GuiOperation.RemoveApps, false, 1));
        run.Complete(Report(new BatchResult { Results = new[] { Result("id1", TweakOutcome.NotConfirmed, AppsText.NotConfirmedUntilReboot, reboot: true) } }));

        Assert.Equal(1, run.RebootCount);
    }

    [Fact]
    public void RemoveApps_NotConfirmedWithoutReboot_DoesNotCountForRebootBanner()
    {
        var run = new BatchRun(Confirmation(GuiOperation.RemoveApps, false, 1));
        run.Complete(Report(new BatchResult { Results = new[] { Result("id1", TweakOutcome.NotConfirmed, AppsText.NotConfirmed) } }));

        Assert.Equal(0, run.RebootCount);
    }

    [Fact]
    public void BatchResult_NotConfirmed_CountsAsFailed()
    {
        var batch = new BatchResult { Results = new[] { Result("id1", TweakOutcome.NotConfirmed), Result("id2", TweakOutcome.Removed) } };

        Assert.Equal(1, batch.FailedCount);
        Assert.Equal(1, batch.SucceededCount);
    }

    [Theory]
    [InlineData(TweakOutcome.Installed, BatchStepState.Done, "Zainstalowane i sprawdzone")]
    [InlineData(TweakOutcome.AlreadyInstalled, BatchStepState.Done, "Była już zainstalowana")]
    [InlineData(TweakOutcome.InstalledUnverified, BatchStepState.Warning, "Zainstalowane (zgłoszone przez winget)")]
    public void Complete_InstallOutcomes(TweakOutcome outcome, BatchStepState state, string status)
    {
        var run = CompleteOne(Result("id1", outcome, "komunikat"));

        Assert.Equal(state, run.Steps[0].State);
        Assert.Equal(status, run.Steps[0].StatusText);
        Assert.Equal(new[] { "komunikat" }, run.Steps[0].Details);
    }

    [Fact]
    public void OnStep_Progress_DoesNotChangeStepOrRaise()
    {
        var run = new BatchRun(Confirmation(GuiOperation.Apply, false, 1));
        run.OnStep(new BatchStepEvent(0, 1, BatchStepKind.Item, "id1", BatchStepPhase.Started, T0));
        var changes = 0;
        run.Changed += (_, _) => changes++;

        run.OnStep(new BatchStepEvent(0, 1, BatchStepKind.Item, "id1", BatchStepPhase.Progress, T0, Stage: "Pobieranie", Percent: 40));

        Assert.Equal(BatchStepState.Running, run.Steps[0].State);
        Assert.Equal("W toku", run.Steps[0].StatusText);
        Assert.Equal(0, changes);
    }

    // --- Tryb instalacji (GuiOperation.InstallApps) ---

    private static BatchRun Install(int items = 3) => new(Confirmation(GuiOperation.InstallApps, false, items));

    private static BatchStepEvent Started(string id, int index, int count = 3)
        => new(index, count, BatchStepKind.Item, id, BatchStepPhase.Started, T0);

    private static BatchStepEvent Progress(string id, string? stage, int? percent)
        => new(0, 3, BatchStepKind.Item, id, BatchStepPhase.Progress, T0, Stage: stage, Percent: percent);

    [Fact]
    public void Install_TitleAndSubtitleWithNext()
    {
        var run = Install();

        Assert.Equal("Instalowanie aplikacji", run.Title);
        Assert.Equal("Aplikacja 1 z 3 · Dalej: Pozycja 2", run.Subtitle);
        Assert.Equal(3, run.Steps.Count);

        run.OnStep(Started("id2", 1));
        Assert.Equal("Aplikacja 2 z 3 · Dalej: Pozycja 3", run.Subtitle);

        run.OnStep(Started("id3", 2));
        Assert.Equal("Aplikacja 3 z 3", run.Subtitle);
    }

    [Fact]
    public void Install_NextSkipsItemFinishedBeforeStart()
    {
        // Pozycja odrzucona przed startem (wczesne Finished bez Started) nie jest „Dalej”.
        var run = Install(4);
        run.OnStep(Started("id1", 0, 4));
        Assert.Equal("Aplikacja 1 z 4 · Dalej: Pozycja 2", run.Subtitle);

        run.OnStep(new BatchStepEvent(1, 4, BatchStepKind.Item, "id2", BatchStepPhase.Finished, T0, Result("id2", TweakOutcome.Refused, "Nie wykonano – winget nie działa")));
        Assert.Equal("Aplikacja 1 z 4 · Dalej: Pozycja 3", run.Subtitle);

        run.OnStep(new BatchStepEvent(2, 4, BatchStepKind.Item, "id3", BatchStepPhase.Finished, T0, Result("id3", TweakOutcome.Refused, "Nie wykonano – winget nie działa")));
        Assert.Equal("Aplikacja 1 z 4 · Dalej: Pozycja 4", run.Subtitle);

        run.OnStep(new BatchStepEvent(3, 4, BatchStepKind.Item, "id4", BatchStepPhase.Finished, T0, Result("id4", TweakOutcome.Refused, "Nie wykonano – winget nie działa")));
        Assert.Equal("Aplikacja 1 z 4", run.Subtitle);
    }

    [Fact]
    public void Install_EarlyFinishedBeforeFirstStart_NextIsWaitingItem()
    {
        var run = Install(3);
        run.OnStep(new BatchStepEvent(0, 3, BatchStepKind.Item, "id1", BatchStepPhase.Finished, T0, Result("id1", TweakOutcome.Refused, "Nie wykonano – winget nie działa")));
        run.OnStep(new BatchStepEvent(1, 3, BatchStepKind.Item, "id2", BatchStepPhase.Finished, T0, Result("id2", TweakOutcome.Refused, "Nie wykonano – winget nie działa")));

        run.OnStep(Started("id3", 2));

        Assert.Equal("Aplikacja 3 z 3", run.Subtitle);
    }

    [Fact]
    public void Install_SingleItem_SubtitleWithoutNext()
        => Assert.Equal("Aplikacja 1 z 1", Install(1).Subtitle);

    [Theory]
    [InlineData("Pobieranie", 45, "Pobieranie 45%")]
    [InlineData("Pobieranie", null, "Pobieranie")]
    [InlineData("Instalowanie", null, "Instalowanie")]
    [InlineData(null, 30, "W toku")]
    [InlineData(null, null, "W toku")]
    public void Install_Progress_SetsStatusText(string? stage, int? percent, string expected)
    {
        var run = Install();
        run.OnStep(Started("id1", 0));
        var changes = 0;
        run.Changed += (_, _) => changes++;

        run.OnStep(Progress("id1", stage, percent));

        Assert.Equal(BatchStepState.Running, run.Steps[0].State);
        Assert.Equal(expected, run.Steps[0].StatusText);
        Assert.Equal(1, changes);
    }

    [Fact]
    public void Install_PercentWithoutStage_NoPercentInText()
    {
        // Z pomiaru: przy pierwszym winget w sesji procent pobierania indeksu źródła przychodzi bez etapu („W toku 100%” przed pobieraniem).
        var run = Install();
        run.OnStep(Started("id1", 0));

        run.OnStep(Progress("id1", null, 100));

        Assert.Equal("W toku", run.Steps[0].StatusText);
        Assert.DoesNotContain("100%", run.Steps[0].StatusText, StringComparison.Ordinal);
    }

    [Fact]
    public void Install_Started_ShowsIndeterminateProgress()
    {
        var run = Install();

        run.OnStep(Started("id1", 0));

        Assert.True(run.Steps[0].ShowsProgress);
        Assert.Null(run.Steps[0].ProgressPercent);
        Assert.False(run.Steps[1].ShowsProgress);
    }

    [Fact]
    public void Install_ProgressWithPercent_StaysIndeterminate()
    {
        // Wariant B (z pomiaru): procent winget przychodzi dopiero w ostatnich sekundach pobierania, więc pasek zostaje nieokreślony.
        var run = Install();
        run.OnStep(Started("id1", 0));

        run.OnStep(Progress("id1", "Pobieranie", 45));

        Assert.True(run.Steps[0].ShowsProgress);
        Assert.Null(run.Steps[0].ProgressPercent);
        Assert.Equal("Pobieranie 45%", run.Steps[0].StatusText);
    }

    [Fact]
    public void Install_StageChangeWithoutPercent_Indeterminate()
    {
        var run = Install();
        run.OnStep(Started("id1", 0));
        run.OnStep(Progress("id1", "Pobieranie", 45));

        run.OnStep(Progress("id1", "Instalowanie", null));

        Assert.True(run.Steps[0].ShowsProgress);
        Assert.Null(run.Steps[0].ProgressPercent);
        Assert.Equal("Instalowanie", run.Steps[0].StatusText);
    }

    [Fact]
    public void Install_Finished_HidesProgress()
    {
        var run = Install();
        run.OnStep(Started("id1", 0));
        run.OnStep(Progress("id1", "Instalowanie", null));

        run.OnStep(new BatchStepEvent(0, 3, BatchStepKind.Item, "id1", BatchStepPhase.Finished, T0, Result("id1", TweakOutcome.Installed, InstallText.Installed)));

        Assert.False(run.Steps[0].ShowsProgress);
        Assert.Null(run.Steps[0].ProgressPercent);
    }

    [Fact]
    public void NonInstallSeries_NeverShowsProgress()
    {
        var run = new BatchRun(Confirmation(GuiOperation.Apply, false));

        run.OnStep(Started("id1", 0));
        run.OnStep(Progress("id1", "Pobieranie", 45));

        Assert.Equal(BatchStepState.Running, run.Steps[0].State);
        Assert.False(run.Steps[0].ShowsProgress);
        Assert.Null(run.Steps[0].ProgressPercent);
    }

    [Fact]
    public void Complete_HidesProgressOnAllSteps()
    {
        // id1 z wynikiem, id2 w toku bez wyniku (pominięte w Complete).
        var run = Install(2);
        run.OnStep(Started("id1", 0, 2));
        run.OnStep(new BatchStepEvent(0, 2, BatchStepKind.Item, "id1", BatchStepPhase.Finished, T0, Result("id1", TweakOutcome.Installed, InstallText.Installed)));
        run.OnStep(Started("id2", 1, 2));

        run.Complete(Report(new BatchResult { Results = new[] { Result("id1", TweakOutcome.Installed, InstallText.Installed) } }));

        Assert.All(run.Steps, step => Assert.False(step.ShowsProgress));
        Assert.Equal(BatchStepState.Skipped, run.Steps[1].State);
    }

    [Fact]
    public void Fail_HidesProgress()
    {
        var run = Install(2);
        run.OnStep(Started("id1", 0, 2));

        run.Fail("Nieoczekiwany błąd.");

        Assert.All(run.Steps, step => Assert.False(step.ShowsProgress));
    }

    [Fact]
    public void Install_ProgressAfterResult_Ignored()
    {
        var run = Install();
        run.OnStep(Started("id1", 0));
        run.OnStep(new BatchStepEvent(0, 3, BatchStepKind.Item, "id1", BatchStepPhase.Finished, T0, Result("id1", TweakOutcome.Installed, InstallText.Installed)));

        run.OnStep(Progress("id1", "Instalowanie", null));

        Assert.Equal("Zainstalowano", run.Steps[0].StatusText);
    }

    [Theory]
    [InlineData(TweakOutcome.Installed, "Zainstalowano i sprawdzono.", BatchStepState.Done, "Zainstalowano", new string[0])]
    [InlineData(TweakOutcome.Installed, "Zainstalowano i sprawdzono – zainstalowano w wersji domyślnej (brak wersji pl-PL).", BatchStepState.Done, "Zainstalowano",
        new[] { "Zainstalowano i sprawdzono – zainstalowano w wersji domyślnej (brak wersji pl-PL)." })]
    [InlineData(TweakOutcome.AlreadyInstalled, "Była już zainstalowana – nic nie uruchomiono.", BatchStepState.Done, "Już zainstalowane",
        new[] { "Była już zainstalowana – nic nie uruchomiono." })]
    [InlineData(TweakOutcome.InstalledUnverified, "Zainstalowano (zgłoszone przez winget).", BatchStepState.Warning, "Zainstalowano (zgłoszone przez winget)", new string[0])]
    [InlineData(TweakOutcome.NotConfirmed, "Nie potwierdzono – instalacja nadal trwa w tle (program przestał czekać po 30 min).", BatchStepState.Warning,
        "Nie potwierdzono", new[] { "Instalacja nadal trwa w tle (program przestał czekać po 30 min)." })]
    [InlineData(TweakOutcome.NotConfirmed, "winget zgłosił sukces, ale programu nie widać na liście zainstalowanych. Log winget: C:\\l.log", BatchStepState.Warning,
        "Nie potwierdzono", new[] { "winget zgłosił sukces, ale programu nie widać na liście zainstalowanych. Log winget: C:\\l.log" })]
    [InlineData(TweakOutcome.Failed, "Nie wykonano – brak połączenia z internetem albo ze źródłem winget.", BatchStepState.Failed, "Nie wykonano",
        new[] { "Brak połączenia z internetem albo ze źródłem winget." })]
    [InlineData(TweakOutcome.Skipped, "Nie wykonano – poprzednia instalacja nadal trwa", BatchStepState.Skipped, "Nie wykonano",
        new[] { "Poprzednia instalacja nadal trwa" })]
    [InlineData(TweakOutcome.Refused, "Instalacja działa tylko na koncie zalogowanego użytkownika: uruchom DSOptimizer na koncie dso.", BatchStepState.Warning,
        "Nie wykonano", new[] { "Instalacja działa tylko na koncie zalogowanego użytkownika: uruchom DSOptimizer na koncie dso." })]
    public void Install_Statuses(TweakOutcome outcome, string message, BatchStepState state, string status, string[] details)
    {
        var run = new BatchRun(Confirmation(GuiOperation.InstallApps, false, 1));
        run.Complete(Report(new BatchResult { Results = new[] { Result("id1", outcome, message, warnings: new[] { "ostrzeżenie" }) } }));

        Assert.Equal(state, run.Steps[0].State);
        Assert.Equal(status, run.Steps[0].StatusText);
        Assert.Equal(details.Concat(new[] { "ostrzeżenie" }), run.Steps[0].Details);
    }

    [Fact]
    public void Install_SummaryAndRebootText()
    {
        var run = Install(4);
        run.Complete(Report(new BatchResult
        {
            Results = new[]
            {
                Result("id1", TweakOutcome.Installed, InstallText.Installed, reboot: true),
                Result("id2", TweakOutcome.InstalledUnverified, InstallText.InstalledUnverified),
                Result("id3", TweakOutcome.Failed, "Nie wykonano – wymaga restartu przed instalacją. Kod 0x8A15010A.", reboot: true),
                Result("id4", TweakOutcome.AlreadyInstalled, InstallText.AlreadyInstalledByWinget),
            },
        }));

        Assert.Equal("Zakończono", run.Title);
        Assert.Equal("3 z 4 zainstalowane", run.Subtitle);
        Assert.Equal(2, run.RebootCount);
        Assert.Equal(InstallText.RebootText(2), run.RebootText);
    }

    [Fact]
    public void Install_Fail_NotDoneStatus()
    {
        var run = Install(2);
        run.OnStep(Started("id1", 0, 2));
        run.OnStep(new BatchStepEvent(0, 2, BatchStepKind.Item, "id1", BatchStepPhase.Finished, T0, Result("id1", TweakOutcome.InstalledUnverified, InstallText.InstalledUnverified)));

        run.Fail("Nieoczekiwany błąd.");

        Assert.Equal("Nie wykonano", run.Steps[1].StatusText);
        Assert.Equal(new[] { "Nieoczekiwany błąd." }, run.Steps[1].Details);
        Assert.Equal("1 z 2 zainstalowane", run.Subtitle);
    }

    [Theory]
    [InlineData(1, "1 aplikacja potrzebuje ponownego uruchomienia komputera.")]
    [InlineData(2, "2 aplikacje potrzebują ponownego uruchomienia komputera.")]
    [InlineData(5, "5 aplikacji potrzebuje ponownego uruchomienia komputera.")]
    public void InstallText_RebootText(int count, string expected)
        => Assert.Equal(expected, InstallText.RebootText(count));

    // --- Autostart (GuiOperation.DisableAutostart / EnableAutostart) ---

    [Fact]
    public void Title_DisableEnableAutostart()
    {
        var disable = new BatchRun(Confirmation(GuiOperation.DisableAutostart, false, 2));
        var enable = new BatchRun(Confirmation(GuiOperation.EnableAutostart, false, 2));

        Assert.Equal("Wyłączanie w autostarcie", disable.Title);
        Assert.Equal("Włączanie w autostarcie", enable.Title);
        Assert.Equal(new[] { "Pozycja 1", "Pozycja 2" }, disable.Steps.Select(s => s.Title));
        Assert.Equal("krok 1 z 2", disable.Subtitle);
    }

    [Fact]
    public void Autostart_StepTextsAndSummary_OwnTexts()
    {
        var run = new BatchRun(Confirmation(GuiOperation.DisableAutostart, false, 6));

        run.Complete(Report(new BatchResult
        {
            Results = new[]
            {
                Result("id1", TweakOutcome.Applied, "Wyłączona – zadziała od następnego logowania."),
                Result("id2", TweakOutcome.Undone, "Cofnięto wcześniejszą zmianę z Historii zmian – zadziała od następnego logowania."),
                Result("id3", TweakOutcome.AlreadyApplied, "Była już wyłączona – nic nie zmieniono."),
                Result("id4", TweakOutcome.FailedRolledBack, "Odczyt po zapisie nie potwierdził zmiany – przywrócono poprzedni stan."),
                Result("id5", TweakOutcome.FailedRollbackIncomplete, "Odczyt po zapisie nie potwierdził zmiany, a poprzedniego stanu nie udało się przywrócić.", notRestored: new[] { @"HKLM\x\y = brak" }),
                Result("id6", TweakOutcome.Refused, "Zapis stanu zmienił się od odczytu listy – nic nie zmieniono. Kliknij „Odśwież”."),
            },
        }));

        Assert.Equal("Zakończono", run.Title);
        Assert.Equal("Wyłączono 2 z 6.", run.Subtitle);
        Assert.Equal(
            new[]
            {
                (BatchStepState.Done, "Wyłączono i sprawdzono"),
                (BatchStepState.Done, "Wyłączono i sprawdzono"),
                (BatchStepState.Done, "Bez zmian"),
                (BatchStepState.Failed, "Nie wykonano"),
                (BatchStepState.Failed, "Nie wykonano"),
                (BatchStepState.Warning, "Odmowa"),
            },
            run.Steps.Select(s => (s.State, s.StatusText)));
        Assert.Equal(new[] { "Wyłączona – zadziała od następnego logowania." }, run.Steps[0].Details);
        Assert.Equal(new[] { "Była już wyłączona – nic nie zmieniono." }, run.Steps[2].Details);
        Assert.Equal(new[] { "Odczyt po zapisie nie potwierdził zmiany – przywrócono poprzedni stan." }, run.Steps[3].Details);
        Assert.Equal(
            new[] { "Odczyt po zapisie nie potwierdził zmiany, a poprzedniego stanu nie udało się przywrócić.", "Nie wszystko udało się wycofać:", @"HKLM\x\y = brak" },
            run.Steps[4].Details);
        Assert.DoesNotContain(run.Steps, s => s.StatusText == "Zastosowane i sprawdzone");
        Assert.Null(run.RebootText);
    }

    [Fact]
    public void Autostart_Enable_SummaryAndFail()
    {
        var run = new BatchRun(Confirmation(GuiOperation.EnableAutostart, false, 2));
        run.OnStep(Started("id1", 0, 2));
        run.OnStep(new BatchStepEvent(0, 2, BatchStepKind.Item, "id1", BatchStepPhase.Finished, T0, Result("id1", TweakOutcome.Applied, "Włączona – zadziała od następnego logowania.")));

        Assert.Equal("Włączono i sprawdzono", run.Steps[0].StatusText);

        run.Fail("Nieoczekiwany błąd.");

        Assert.Equal("Zakończono z błędem", run.Title);
        Assert.Equal("Włączono 1 z 2.", run.Subtitle);
        Assert.Equal(BatchStepState.Failed, run.Steps[1].State);
        Assert.Equal("Nie wykonano", run.Steps[1].StatusText);
        Assert.Equal(new[] { "Nieoczekiwany błąd." }, run.Steps[1].Details);
        Assert.Equal("Włączono i sprawdzono", run.Steps[0].StatusText);

        // Inne serie bez zmian: „Błąd”.
        var tweaks = new BatchRun(Confirmation(GuiOperation.Apply, false, 1));
        tweaks.Fail("Nieoczekiwany błąd.");
        Assert.Equal("Błąd", tweaks.Steps[0].StatusText);

        var complete = new BatchRun(Confirmation(GuiOperation.EnableAutostart, false, 1));
        complete.Complete(Report(new BatchResult { Results = new[] { Result("id1", TweakOutcome.AlreadyApplied, "Była już włączona – nic nie zmieniono.") } }));
        Assert.Equal("Włączono 0 z 1.", complete.Subtitle);
    }

    private static TweakResult EffectResult(string id, TweakOutcome outcome, EffectAfter effect)
        => new() { TweakId = id, Outcome = outcome, EffectAfter = effect };

    private static BatchRun CompleteAll(GuiOperation op, params TweakResult[] results)
    {
        var run = new BatchRun(Confirmation(op, false, results.Length));
        run.Complete(Report(new BatchResult { Results = results }));
        return run;
    }

    [Theory]
    [InlineData(GuiOperation.Apply, TweakOutcome.Applied)]
    [InlineData(GuiOperation.Undo, TweakOutcome.Undone)]
    public void EffectAfter_ExplorerItems_CountedAndInResultText(GuiOperation op, TweakOutcome outcome)
    {
        var run = CompleteAll(
            op,
            EffectResult("id1", outcome, EffectAfter.ExplorerRestart),
            EffectResult("id2", outcome, EffectAfter.ExplorerRestart),
            Result("id3", outcome));

        Assert.Equal(2, run.ExplorerRestartCount);
        Assert.Equal("2 zmiany czekają na restart Eksploratora.", run.ExplorerTitle);
        Assert.Equal("Restart zamknie otwarte okna folderów i przerwie kopiowanie.", run.ExplorerText);
        Assert.EndsWith("\r\n2 zmiany czekają na restart Eksploratora. Restart zamknie otwarte okna folderów i przerwie kopiowanie.", run.ResultText(), StringComparison.Ordinal);
        Assert.Equal(0, run.SignInCount);
        Assert.Null(run.SignInText);
    }

    [Fact]
    public void EffectAfter_SignInItem_HasOwnText()
    {
        var run = CompleteAll(GuiOperation.Apply, EffectResult("id1", TweakOutcome.Applied, EffectAfter.SignIn), Result("id2", TweakOutcome.Applied));

        Assert.Equal(1, run.SignInCount);
        Assert.Equal(GuiText.SignInText(1), run.SignInText);
        Assert.Contains(run.SignInText!, run.ResultText(), StringComparison.Ordinal);
        Assert.Null(run.ExplorerText);
    }

    [Fact]
    public void EffectAfter_WithReboot_RebootTextOnly()
    {
        var run = CompleteAll(
            GuiOperation.Apply,
            EffectResult("id1", TweakOutcome.Applied, EffectAfter.ExplorerRestart),
            EffectResult("id2", TweakOutcome.Applied, EffectAfter.SignIn),
            Result("id3", TweakOutcome.PendingReboot, reboot: true));

        Assert.NotNull(run.RebootText);
        Assert.Null(run.ExplorerTitle);
        Assert.Null(run.ExplorerText);
        Assert.Null(run.SignInText);
    }
}
