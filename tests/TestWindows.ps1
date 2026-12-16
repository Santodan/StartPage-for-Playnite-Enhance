# Loaded by every test when the runner sets STARTPAGE_TEST_WINDOWS (run-tests.ps1; owner request, 2026-12-16): test windows
# stay out of the way while you work. In this thread every new top-level window is cloaked (DWM keeps it invisible while
# WPF still lays it out and renders it, unlike minimizing, which lays content out at almost no size) and never takes the
# focus. The runner shows the progress of the whole run in its own taskbar entry. Run a test by hand (no variable) and
# its windows behave as before. Tests that check focus or window order ("# Run alone") do not get it.
if ($script:StartPageTestWindowsLoaded) { return }
$script:StartPageTestWindowsLoaded = $true
if (-not ('StartPageTestWindows' -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class StartPageTestWindows
{
    private delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll", SetLastError = true)] private static extern IntPtr SetWindowsHookEx(int id, HookProc proc, IntPtr module, uint thread);
    [DllImport("user32.dll")] private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr wParam, IntPtr lParam);
    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr hwnd, int index);
    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
    [StructLayout(LayoutKind.Sequential)] private struct CWPSTRUCT { public IntPtr lParam, wParam; public uint message; public IntPtr hwnd; }
    [StructLayout(LayoutKind.Sequential)] private struct CREATESTRUCT { public IntPtr lpCreateParams, hInstance, hMenu, hwndParent; public int cy, cx, y, x; public int style; public IntPtr name, cls; public uint exStyle; }
    [StructLayout(LayoutKind.Sequential)] private struct CBT_CREATEWND { public IntPtr lpcs; public IntPtr hwndInsertAfter; }
    private const int WH_CALLWNDPROC = 4, WH_CBT = 5, HCBT_CREATEWND = 3, HCBT_ACTIVATE = 5, WM_CREATE = 0x0001, GWL_STYLE = -16, WS_CHILD = 0x40000000, DWMWA_CLOAK = 13;
    private static readonly IntPtr HWND_BOTTOM = (IntPtr)1;
    private static HookProc cbtCallback, createCallback; private static IntPtr cbtHook, createHook;
    public static int WindowsCloaked { get; private set; }

    public static bool Install()
    {
        if (cbtHook != IntPtr.Zero) return true;
        cbtCallback = Cbt; createCallback = Created;
        var thread = GetCurrentThreadId();
        cbtHook = SetWindowsHookEx(WH_CBT, cbtCallback, IntPtr.Zero, thread);
        createHook = SetWindowsHookEx(WH_CALLWNDPROC, createCallback, IntPtr.Zero, thread);
        return cbtHook != IntPtr.Zero && createHook != IntPtr.Zero;
    }

    // Top-level windows (also popups and owned windows) are cloaked as they are created, before they are first shown.
    private static IntPtr Created(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code >= 0)
        {
            var message = (CWPSTRUCT)Marshal.PtrToStructure(lParam, typeof(CWPSTRUCT));
            if (message.message == WM_CREATE && (GetWindowLong(message.hwnd, GWL_STYLE) & WS_CHILD) == 0)
            {
                var on = 1;
                if (DwmSetWindowAttribute(message.hwnd, DWMWA_CLOAK, ref on, 4) == 0) WindowsCloaked++;
            }
        }
        return CallNextHookEx(createHook, code, wParam, lParam);
    }

    private static IntPtr Cbt(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code == HCBT_CREATEWND)
        {
            // Also at the bottom of the window stack, in case Windows ever shows a cloaked window.
            var create = (CBT_CREATEWND)Marshal.PtrToStructure(lParam, typeof(CBT_CREATEWND));
            var cs = (CREATESTRUCT)Marshal.PtrToStructure(create.lpcs, typeof(CREATESTRUCT));
            if ((cs.style & WS_CHILD) == 0 && cs.hwndParent == IntPtr.Zero) { create.hwndInsertAfter = HWND_BOTTOM; Marshal.StructureToPtr(create, lParam, false); }
        }
        // No window of the test takes the focus (an invisible active window would take your keyboard).
        if (code == HCBT_ACTIVATE) return (IntPtr)1;
        return CallNextHookEx(cbtHook, code, wParam, lParam);
    }
}
'@
}
[void][StartPageTestWindows]::Install()
