using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using DSOptimizer.Core.Abstractions;
using DSOptimizer.Core.Gui;
using DSOptimizer.Core.Localization;

namespace DSOptimizer.App.Gui;

/// <summary>Obszar roboczy (ekran bez paska zadań) monitora, na którym leży okno, w DIP tego okna.</summary>
internal static class MonitorWorkArea
{
    /// <summary>Gdy odczyt monitora zawiedzie, służy monitor główny (<see cref="Primary"/>), a powód trafia do logu.</summary>
    public static LayoutRect Read(Window window, ILog log) => TryRead(window, log) ?? Primary();

    public static LayoutRect Primary()
    {
        var area = SystemParameters.WorkArea;
        return new LayoutRect(area.Left, area.Top, area.Width, area.Height);
    }

    private static LayoutRect? TryRead(Window window, ILog log)
    {
        try
        {
            var hwnd = new WindowInteropHelper(window).Handle;
            var monitor = NativeMethods.MonitorFromWindow(hwnd, NativeMethods.MonitorDefaultToNearest);
            var info = new NativeMethods.MonitorInfo { Size = Marshal.SizeOf<NativeMethods.MonitorInfo>() };
            if (monitor == IntPtr.Zero || !NativeMethods.GetMonitorInfo(monitor, ref info))
            {
                log.Warn("Gui", L.F("Nie udało się odczytać obszaru roboczego monitora (błąd Win32 {0}) – używam obszaru monitora głównego.", Marshal.GetLastWin32Error()));
                return null;
            }

            if (PresentationSource.FromVisual(window)?.CompositionTarget is not { } target)
            {
                log.Warn("Gui", L.T("Brak źródła prezentacji do przeliczenia pikseli na DIP – używam obszaru monitora głównego."));
                return null;
            }

            var scale = target.TransformFromDevice;
            return GuiLayout.WorkAreaInDip(info.Work.Left, info.Work.Top, info.Work.Right, info.Work.Bottom, scale.M11, scale.M22);
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            log.Warn("Gui", L.F("Odczyt obszaru roboczego monitora nie powiódł się ({0}) – używam obszaru monitora głównego.", ex.GetType().Name));
            return null;
        }
    }
}
