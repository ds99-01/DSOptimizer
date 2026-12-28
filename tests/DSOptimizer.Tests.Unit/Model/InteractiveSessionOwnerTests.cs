using System;
using System.Collections.Generic;
using DSOptimizer.Core.Abstractions;
using DSOptimizer.Core.Model;
using Xunit;

namespace DSOptimizer.Tests.Unit.Model;

/// <summary>Od tej reguły zależy, do czyjego profilu trafiają zmiany: brak pewności = <c>null</c>, nigdy inna sesja.</summary>
public class InteractiveSessionOwnerTests
{
    private const string A = "S-1-5-21-1-2-3-1000";
    private const string B = "S-1-5-21-1-2-3-1001";

    private static ExplorerProcessInfo Explorer(int session, string? sid) => new(session, sid, @"C:\Windows\Explorer.EXE");

    [Fact]
    public void Resolve_RdpSession_UsesProcessSession()
        => Assert.Equal(A, InteractiveSessionOwner.Resolve(new[] { Explorer(3, A) }, processSessionId: 3, consoleSessionId: 1));

    [Fact]
    public void Resolve_OtherUserAtConsole_StillProcessSession()
        => Assert.Equal(A, InteractiveSessionOwner.Resolve(new[] { Explorer(1, B), Explorer(3, A) }, processSessionId: 3, consoleSessionId: 1));

    [Fact]
    public void Resolve_ProcessSessionWithoutExplorer_NoConsoleFallback()
        => Assert.Null(InteractiveSessionOwner.Resolve(new[] { Explorer(1, B) }, processSessionId: 3, consoleSessionId: 1));

    [Fact]
    public void Resolve_SessionZero_UsesConsole()
        => Assert.Equal(A, InteractiveSessionOwner.Resolve(new[] { Explorer(1, A), Explorer(3, B) }, processSessionId: 0, consoleSessionId: 1));

    [Fact]
    public void Resolve_SessionZeroWithoutConsole_Null()
        => Assert.Null(InteractiveSessionOwner.Resolve(new[] { Explorer(1, A) }, processSessionId: 0, consoleSessionId: null));

    [Fact]
    public void Resolve_TwoOwnersInSession_Null()
        => Assert.Null(InteractiveSessionOwner.Resolve(new[] { Explorer(1, A), Explorer(1, B) }, processSessionId: 1, consoleSessionId: 1));

    [Fact]
    public void Resolve_TwoExplorersSameOwner_Sid()
        => Assert.Equal(A, InteractiveSessionOwner.Resolve(new[] { Explorer(1, A), Explorer(1, A) }, processSessionId: 1, consoleSessionId: 1));

    [Fact]
    public void Resolve_SidCaseDiffers_OneOwner()
        => Assert.Equal(A, InteractiveSessionOwner.Resolve(new[] { Explorer(1, A), Explorer(1, "s-1-5-21-1-2-3-1000") }, processSessionId: 1, consoleSessionId: 1));

    [Fact]
    public void Resolve_UnknownOwnerInSession_Null_InAnyOrder()
    {
        Assert.Null(InteractiveSessionOwner.Resolve(new[] { Explorer(1, A), Explorer(1, null) }, processSessionId: 1, consoleSessionId: 1));
        Assert.Null(InteractiveSessionOwner.Resolve(new[] { Explorer(1, null), Explorer(1, A) }, processSessionId: 1, consoleSessionId: 1));
        Assert.Null(InteractiveSessionOwner.Resolve(new[] { Explorer(1, null) }, processSessionId: 1, consoleSessionId: 1));
    }

    [Fact]
    public void Resolve_UnknownOwnerInOtherSession_DoesNotMatter()
        => Assert.Equal(A, InteractiveSessionOwner.Resolve(new[] { Explorer(2, null), Explorer(1, A) }, processSessionId: 1, consoleSessionId: 1));

    [Fact]
    public void Resolve_NoExplorers_Null()
        => Assert.Null(InteractiveSessionOwner.Resolve(Array.Empty<ExplorerProcessInfo>(), processSessionId: 1, consoleSessionId: 1));

    [Fact]
    public void Resolve_NullExplorers_Throws()
        => Assert.Throws<ArgumentNullException>(() => InteractiveSessionOwner.Resolve((IEnumerable<ExplorerProcessInfo>)null!, 1, 1));
}
