using System;
using System.Linq;
using System.Management;
using System.Reflection;
using DSOptimizer.Core.Abstractions;
using DSOptimizer.Core.Model;
using DSOptimizer.Windows;
using Xunit;

namespace DSOptimizer.Tests.Windows;

/// <summary>Tylko odczyt WMI (Win32_Process): nic nie jest uruchamiane ani zatrzymywane.</summary>
[Trait("Category", "Windows")]
public class WindowsExplorerProcessQueryTests
{
    private const string Sid = "S-1-5-21-1-2-3-1000";

    [Fact]
    public void GetExplorerProcesses_OwnerSidOrUnknown_AndSession()
    {
        var explorers = new WindowsExplorerProcessQuery().GetExplorerProcesses();

        Assert.NotEmpty(explorers);
        Assert.All(explorers, explorer =>
        {
            if (explorer.OwnerSid is not null)
            {
                Assert.StartsWith("S-1-", explorer.OwnerSid, StringComparison.Ordinal);
            }

            Assert.True(explorer.SessionId >= 0);
        });
    }

    [Fact]
    public void ReadOwner_Success_Sid()
        => Assert.Equal(new ExplorerProcessInfo(3, Sid, "explorer.exe"), WindowsExplorerProcessQuery.ReadOwner(3, "explorer.exe", () => (0, Sid)));

    [Theory]
    [InlineData(2u, null)]
    [InlineData(2u, Sid)]
    [InlineData(0u, null)]
    [InlineData(0u, "")]
    public void ReadOwner_NoOwner_EntryWithUnknownOwner(uint returnValue, string? sid)
        => Assert.Equal(new ExplorerProcessInfo(3, null, null), WindowsExplorerProcessQuery.ReadOwner(3, null, () => (returnValue, sid)));

    [Fact]
    public void ReadOwner_ProcessGone_Skipped()
        => Assert.Null(WindowsExplorerProcessQuery.ReadOwner(3, null, () => throw WmiError(ManagementStatus.NotFound)));

    [Theory]
    [InlineData(ManagementStatus.AccessDenied)]
    [InlineData(ManagementStatus.Failed)]
    public void ReadOwner_OtherWmiError_EntryWithUnknownOwner(ManagementStatus status)
        => Assert.Equal(new ExplorerProcessInfo(3, null, null), WindowsExplorerProcessQuery.ReadOwner(3, null, () => throw WmiError(status)));

    /// <summary>Wyjątek z kodem WMI; publiczne konstruktory <see cref="ManagementException"/> kodu nie przyjmują.</summary>
    private static ManagementException WmiError(ManagementStatus status)
    {
        var constructor = typeof(ManagementException).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic,
            null,
            new[] { typeof(ManagementStatus), typeof(string), typeof(ManagementBaseObject) },
            null);
        var error = (ManagementException)constructor!.Invoke(new object?[] { status, status.ToString(), null });
        Assert.Equal(status, error.ErrorCode);
        return error;
    }

    [Fact]
    public void GetExplorerProcesses_ContainsShellOfCurrentAccountInCurrentSession()
    {
        // Testy Windows wymagają interaktywnej sesji administratora z Eksploratorem (tylko odczyt WMI).
        using var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
        var sid = identity.User!.Value;
        using var process = System.Diagnostics.Process.GetCurrentProcess();

        var mine = new WindowsExplorerProcessQuery().GetExplorerProcesses()
            .Where(e => e.SessionId == process.SessionId && string.Equals(e.OwnerSid, sid, System.StringComparison.OrdinalIgnoreCase))
            .ToList();

        Assert.NotEmpty(mine);
        Assert.Contains(mine, e => !string.IsNullOrEmpty(e.CommandLine));
        Assert.True(ShellSessionGuard.HasOwnExplorer(new WindowsExplorerProcessQuery().GetExplorerProcesses(), process.SessionId, sid));
    }
}
