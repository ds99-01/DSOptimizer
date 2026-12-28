using System;
using System.Linq;
using DSOptimizer.Catalog;
using DSOptimizer.Core.Catalog;
using DSOptimizer.Core.Localization;
using DSOptimizer.Core.Model;
using DSOptimizer.Tests.Unit.Support;
using Xunit;

namespace DSOptimizer.Tests.Unit.Catalog;

/// <summary>
/// Przy niepewnym użytkowniku silnik daje skryptom akcji pusty <c>$UserSid</c>. Każdy skrypt akcji, który go używa, musi wtedy odmówić,
/// zanim czegokolwiek dotknie. Wszystkie helpery są podmienione, więc skrypt bez odmowy też niczego by na tym komputerze nie zmienił.
/// </summary>
public class EmptyUserSidScriptTests
{
    private const string Untouched = "function {0} {{ 'TOUCHED {0}' }}";

    private static readonly string[] Helpers =
    {
        "Get-DsoProcessSid", "Get-DsoAccountName", "Get-DsoAppInstallerPackage", "Invoke-DsoWingetVersion", "Register-DsoAppInstaller",
        "Get-DsoStorePackage", "Register-DsoStorePackage", "Get-DsoAutoRestartShell", "Get-DsoUserShellProcess", "Stop-DsoShellProcess",
    };

    private static readonly string[] Expected = { "repair.store", "repair.winget", "tools.restart-explorer" };

    [Fact]
    public void ActionScriptsUsingUserSid_AreTheCheckedOnes()
    {
        var ids = CatalogLoader.Load(BuiltInCatalog.Sources).Definitions
            .Where(d => d.Kind != TweakKind.Tweak && d.Script?.Apply?.IndexOf("$UserSid", StringComparison.OrdinalIgnoreCase) >= 0)
            .Select(d => d.Id)
            .OrderBy(id => id, StringComparer.Ordinal);

        Assert.Equal(Expected, ids);
    }

    [Theory]
    [InlineData("repair.winget", UiLanguage.Polish, "Nie udało się ustalić zalogowanego użytkownika – nic nie zmieniono. Uruchom DSOptimizer ponownie w sesji zalogowanego użytkownika. Jeśli nie ma paska zadań, najpierw: Menedżer zadań > Uruchom nowe zadanie > explorer.exe.")]
    [InlineData("repair.winget", UiLanguage.English, "Couldn't determine the signed-in user – nothing was changed. Start DSOptimizer again in the signed-in user's session. If there is no taskbar, first: Task Manager > Run new task > explorer.exe.")]
    [InlineData("repair.store", UiLanguage.Polish, "Nie udało się ustalić zalogowanego użytkownika – nic nie zmieniono. Uruchom DSOptimizer ponownie w sesji zalogowanego użytkownika. Jeśli nie ma paska zadań, najpierw: Menedżer zadań > Uruchom nowe zadanie > explorer.exe.")]
    [InlineData("repair.store", UiLanguage.English, "Couldn't determine the signed-in user – nothing was changed. Start DSOptimizer again in the signed-in user's session. If there is no taskbar, first: Task Manager > Run new task > explorer.exe.")]
    [InlineData("tools.restart-explorer", UiLanguage.Polish, "Nie udało się ustalić zalogowanego użytkownika – nic nie zatrzymano. Uruchom DSOptimizer ponownie w sesji zalogowanego użytkownika. Jeśli nie ma paska zadań, najpierw: Menedżer zadań > Uruchom nowe zadanie > explorer.exe.")]
    [InlineData("tools.restart-explorer", UiLanguage.English, "Couldn't determine the signed-in user – nothing was stopped. Start DSOptimizer again in the signed-in user's session. If there is no taskbar, first: Task Manager > Run new task > explorer.exe.")]
    public void EmptyUserSid_RefusesBeforeTouchingAnything(string id, UiLanguage language, string expected)
    {
        var body = CatalogLoader.Load(BuiltInCatalog.Sources).Definitions.Single(d => d.Id == id).Script!.Apply!;
        var mocks = "$UserSid = ''\r\n" + string.Join("\r\n", Helpers.Select(name => string.Format(System.Globalization.CultureInfo.InvariantCulture, Untouched, name)));

        ScriptRun run;
        using (L.Use(language))
        {
            run = PowerShellHarness.Run(body, mocks, string.Empty);
        }

        Assert.NotEqual(0, run.ExitCode);
        Assert.Contains(expected, run.Error, StringComparison.Ordinal);
        Assert.DoesNotContain(run.Output, line => line.StartsWith("TOUCHED", StringComparison.Ordinal));
    }
}
