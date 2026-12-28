using System;
using System.Collections.Generic;
using System.Threading;
using DSOptimizer.Core.Abstractions;

namespace DSOptimizer.Tests.Windows.Support;

/// <summary>
/// Atrapa runnera skryptów: zapisuje wywołania, nigdy nie startuje PowerShella. Odpowiada kodem 0 tylko na skrypt o treści
/// <paramref name="marker"/>; każda inna treść = wyjątek (test próbował uruchomić coś, czego nie podstawił).
/// </summary>
public sealed class RecordingScriptRunner(string? marker = null) : IScriptRunner
{
    private readonly object _gate = new();
    private readonly List<string> _calls = new();

    public IReadOnlyList<string> Calls
    {
        get
        {
            lock (_gate)
            {
                return _calls.ToArray();
            }
        }
    }

    public ScriptResult Run(ScriptRequest request, IProgress<string>? output, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            _calls.Add(request.Body);
        }

        return marker is not null && string.Equals(request.Body, marker, StringComparison.Ordinal)
            ? new ScriptResult { ExitCode = 0 }
            : throw new InvalidOperationException("Test nie uruchamia skryptów: " + request.Body);
    }
}
