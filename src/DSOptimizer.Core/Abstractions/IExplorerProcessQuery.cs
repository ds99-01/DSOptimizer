using System.Collections.Generic;

namespace DSOptimizer.Core.Abstractions;

/// <summary>Zapytanie o działające procesy <c>explorer.exe</c> (strażnik powłoki dla <c>shell:::{GUID}</c> i ustalanie zalogowanego użytkownika).</summary>
public interface IExplorerProcessQuery
{
    /// <summary>
    /// Wszystkie <c>explorer.exe</c> w systemie z sesją i SID właściciela (null, gdy nie da się go ustalić); pomija tylko proces, który już zniknął.
    /// Błąd zapytania: wyjątek (launcher traktuje go jako odmowę, ustalanie użytkownika jako brak pewności).
    /// </summary>
    IReadOnlyList<ExplorerProcessInfo> GetExplorerProcesses();
}
