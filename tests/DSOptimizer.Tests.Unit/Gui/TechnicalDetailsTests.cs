using System;
using System.Collections.Generic;
using System.Linq;
using DSOptimizer.Catalog;
using DSOptimizer.Core.Catalog;
using DSOptimizer.Core.Gui;
using DSOptimizer.Core.Localization;
using DSOptimizer.Core.Model;
using Xunit;

namespace DSOptimizer.Tests.Unit.Gui;

public class TechnicalDetailsTests
{
    private const string Key = @"HKLM\SOFTWARE\DSO\Test";

    private static readonly IReadOnlyList<TweakDefinition> BuiltIn = CatalogLoader.Load(BuiltInCatalog.Sources).Definitions;

    private static TweakDefinition Get(string id) => BuiltIn.Single(d => d.Id == id);

    private static RegistryEntry Entry(string name, RegValue value, string path = Key) => new() { Path = path, Name = name, Value = value, Original = RegValue.Absent };

    private static TweakDefinition Item(params RegistryEntry[] registry) => new()
    {
        Id = "test.item",
        Category = "test",
        Kind = TweakKind.Tweak,
        Title = "Tytuł",
        Summary = "Opis.",
        Risk = RiskLevel.Safe,
        Scope = TweakScope.Machine,
        Registry = registry,
    };

    private static string[] Rows(TweakDefinition item) => TechnicalDetails.For(item).Select(fact => fact.Name + ": " + fact.Value).ToArray();

    [Fact]
    public void Service_DiagTrack()
    {
        Assert.Equal(
            new[]
            {
                "Gdzie: usługa DiagTrack",
                "Zmiana: typ startu: Wyłączony; usługa zatrzymana",
                "Cofnięcie: przywraca poprzedni typ startu i uruchamia usługę, jeśli działała",
                "Identyfikator: privacy.diagtrack",
            },
            Rows(Get("privacy.diagtrack")));
        using (L.Use(UiLanguage.English))
        {
            Assert.Equal(
                new[]
                {
                    "Where: service DiagTrack",
                    "Change: startup type: Disabled; service stopped",
                    "Undo: restores the previous startup type and starts the service if it was running",
                    "ID: privacy.diagtrack",
                },
                Rows(Get("privacy.diagtrack")));
        }
    }

    [Fact]
    public void Registry_OneKey_ThreeValuesInOneRow()
        => Assert.Equal(
            new[]
            {
                @"Gdzie: HKLM\SOFTWARE\Policies\Microsoft\Edge",
                "Zmiana: " + string.Join("; ", Get("privacy.edge-diagnostic-data").Registry.Select(e => e.Name + " = " + e.Value.Data)),
                "Cofnięcie: przywraca stan sprzed zmiany",
                "Identyfikator: privacy.edge-diagnostic-data",
            },
            Rows(Get("privacy.edge-diagnostic-data")));

    [Fact]
    public void Registry_OneKey_ExactValues()
        => Assert.Contains("DiagnosticData = 0; ", TechnicalDetails.For(Get("privacy.edge-diagnostic-data")).Single(f => f.Name == "Zmiana").Value, StringComparison.Ordinal);

    [Fact]
    public void MoreThanThreeKeys_OnlyId()
    {
        Assert.Equal(new[] { "Identyfikator: sec.take-ownership-menu" }, Rows(Get("sec.take-ownership-menu")));

        var three = Enumerable.Range(1, 3).Select(i => Entry("A", RegValue.FromDWord(1), Key + i)).ToArray();
        Assert.Equal(3, Rows(Item(three)).Count(row => row.StartsWith("Gdzie", StringComparison.Ordinal)));
        Assert.Equal(new[] { "Identyfikator: test.item" }, Rows(Item(three.Append(Entry("A", RegValue.FromDWord(1), Key + 4)).ToArray())));
    }

    [Fact]
    public void SeveralKeys_EachWithItsChange_OneUndo()
        => Assert.Equal(
            new[]
            {
                $"Gdzie: {Key}1", "Zmiana: A = 1; C = 3",
                $"Gdzie: {Key}2", "Zmiana: B = 2",
                "Cofnięcie: przywraca stan sprzed zmiany",
                "Identyfikator: test.item",
            },
            Rows(Item(
                Entry("A", RegValue.FromDWord(1), Key + "1"),
                Entry("B", RegValue.FromDWord(2), Key + "2"),
                Entry("C", RegValue.FromDWord(3), Key.ToLowerInvariant() + "1"))));

    [Fact]
    public void Script_OnlyId()
    {
        Assert.Equal(new[] { "Identyfikator: disk.hibernation" }, Rows(Get("disk.hibernation")));

        // Skrypt obok wpisów rejestru zmienia coś jeszcze, więc tabela z samego rejestru byłaby niepełna.
        Assert.NotEmpty(Get("perf.vbs-hvci").Registry);
        Assert.Equal(new[] { "Identyfikator: perf.vbs-hvci" }, Rows(Get("perf.vbs-hvci")));
        Assert.Single(Rows(Item(Entry("A", RegValue.FromDWord(1))) with { Script = new ScriptSet { Undo = "x" } }));
    }

    [Fact]
    public void DetectScript_DoesNotHideTable()
        => Assert.Contains("Zmiana: AllowInsecureGuestAuth = 1", Rows(Get("net.smb-guest-access")));

    [Fact]
    public void ActionAndPanel_OnlyId()
        => Assert.All(BuiltIn.Where(d => d.Kind != TweakKind.Tweak), d => Assert.Equal(new[] { "Identyfikator: " + d.Id }, Rows(d)));

    [Fact]
    public void DetectOnly_IsSkipped()
    {
        var detectOnly = Entry("Tylko odczyt", RegValue.FromDWord(1), Key + "2") with { DetectOnly = true };
        Assert.Equal(
            new[] { "Gdzie: " + Key, "Zmiana: A = 1", "Cofnięcie: przywraca stan sprzed zmiany", "Identyfikator: test.item" },
            Rows(Item(Entry("A", RegValue.FromDWord(1)), detectOnly)));
        Assert.Equal(new[] { "Identyfikator: test.item" }, Rows(Item(detectOnly)));
    }

    [Fact]
    public void Values_AreReadable()
        => Assert.Equal(
            "Zmiana: (wartość domyślna) = \"\"; T = \"a b\"; Q = 5000000000; M = \"x\", \"y\"; B = 01-AF; Z: usunięta",
            Rows(Item(
                Entry(string.Empty, RegValue.FromString(string.Empty)),
                Entry("T", RegValue.FromExpandString("a b")),
                Entry("Q", RegValue.FromQWord(5000000000)),
                Entry("M", RegValue.FromMultiString("x", "y")),
                Entry("B", RegValue.FromBinary(new byte[] { 1, 0xAF })),
                Entry("Z", RegValue.Absent)))[1]);

    [Fact]
    public void LocalizedText_OnlyId()
        => Assert.Equal(new[] { "Identyfikator: test.item" }, Rows(Item(Entry("A", RegValue.FromString("Przejmij")) with { Localized = true })));

    [Fact]
    public void Irreversible_HasNoUndoRow()
        => Assert.DoesNotContain(Rows(Item(Entry("A", RegValue.FromDWord(1))) with { Reversible = false }), row => row.StartsWith("Cofnięcie", StringComparison.Ordinal));

    [Fact]
    public void Services_WithoutStop_AndOtherStartType()
    {
        var service = new ServiceEntry { Name = "Svc", StartType = ServiceStartType.Disabled, Original = ServiceStartType.Manual };
        Assert.Equal("Zmiana: typ startu: Wyłączony", Rows(Item() with { Services = new[] { service } })[1]);
        Assert.Equal(
            "Cofnięcie: przywraca stan sprzed zmiany; przywraca poprzedni typ startu i uruchamia usługę, jeśli działała",
            Rows(Item(Entry("A", RegValue.FromDWord(1))) with { Services = new[] { service } })[4]);

        // Tabela nie ma słowa na inny typ startu, więc nie udaje, że to „Wyłączony”.
        Assert.Equal(new[] { "Identyfikator: test.item" }, Rows(Item() with { Services = new[] { service with { StartType = ServiceStartType.Manual } } }));
    }

    [Fact]
    public void Null_Throws() => Assert.Throws<ArgumentNullException>(() => TechnicalDetails.For(null!));
}
