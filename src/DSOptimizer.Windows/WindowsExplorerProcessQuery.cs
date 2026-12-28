using System;
using System.Collections.Generic;
using System.Globalization;
using System.Management;
using DSOptimizer.Core.Abstractions;

namespace DSOptimizer.Windows;

/// <summary>
/// Procesy <c>explorer.exe</c> z sesją i SID właściciela przez WMI (<c>Win32_Process</c>, metoda <c>GetOwnerSid</c>) – jedyne takie zapytanie,
/// wspólne dla strażnika powłoki i <see cref="InteractiveUserContext"/>; bez nowych pakietów i bez P/Invoke tokenów (odczyt SID z tokenu
/// cudzego procesu wymagałby OpenProcess/OpenProcessToken, a przy procesach innych kont także uprawnień, które WMI ma w usłudze).
/// Proces, który zniknął w trakcie pytania, jest pomijany; każdy inny brak odpowiedzi = wpis z nieznanym właścicielem.
/// </summary>
public sealed class WindowsExplorerProcessQuery : IExplorerProcessQuery
{
    // Nazwa parametru wyjściowego GetOwnerSid (WMI nie rozróżnia wielkości liter); wielkie litery omijają CA1507 dla właściwości Sid.
    private const string OwnerSidParameter = "SID";

    public IReadOnlyList<ExplorerProcessInfo> GetExplorerProcesses()
    {
        var found = new List<ExplorerProcessInfo>();
        using var searcher = new ManagementObjectSearcher("SELECT Handle, SessionId, CommandLine FROM Win32_Process WHERE Name = 'explorer.exe'");
        using var processes = searcher.Get();
        foreach (ManagementObject process in processes)
        {
            using (process)
            {
                var sessionId = Convert.ToInt32(process["SessionId"], CultureInfo.InvariantCulture);
                if (ReadOwner(sessionId, process["CommandLine"] as string, () => AskOwner(process)) is { } info)
                {
                    found.Add(info);
                }
            }
        }

        return found;
    }

    /// <summary>Wpis procesu z odpowiedzi <c>GetOwnerSid</c>; <c>null</c> = proces zniknął między wyliczeniem a pytaniem.</summary>
    internal static ExplorerProcessInfo? ReadOwner(int sessionId, string? commandLine, Func<(uint ReturnValue, string? Sid)> askOwner)
    {
        try
        {
            var (returnValue, sid) = askOwner();
            return new ExplorerProcessInfo(sessionId, returnValue == 0 && !string.IsNullOrEmpty(sid) ? sid : null, commandLine);
        }
        catch (ManagementException ex) when (ex.ErrorCode == ManagementStatus.NotFound)
        {
            return null;
        }
        catch (ManagementException)
        {
            return new ExplorerProcessInfo(sessionId, null, commandLine);
        }
    }

    private static (uint ReturnValue, string? Sid) AskOwner(ManagementObject process)
    {
        using var result = process.InvokeMethod("GetOwnerSid", null, null);
        return result is null
            ? (uint.MaxValue, null)
            : (Convert.ToUInt32(result["ReturnValue"], CultureInfo.InvariantCulture), result[OwnerSidParameter] as string);
    }
}
