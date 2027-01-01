using JerryWorkstation.Core;
using System.Runtime.InteropServices;
using Microsoft.UI.Dispatching;
using JerryWorkstation.App.Controls;

namespace JerryWorkstation.App.Services;

internal sealed class TrayIconService : IDisposable
{
    public const string AppUserModelId = "JerryWorkstation.Professional";

    private const uint TrayIconId = 1;
    private const uint CallbackMessage = 0x8000 + 0x42; // WM_APP + 0x42
    private static readonly UIntPtr SubclassId = new(0x4A575401);

    private const uint WM_NULL = 0x0000;
    private const uint WM_SETICON = 0x0080;
    private const uint WM_CONTEXTMENU = 0x007B;
    private const uint WM_LBUTTONUP = 0x0202;
    private const uint WM_LBUTTONDBLCLK = 0x0203;
    private const uint WM_RBUTTONUP = 0x0205;

    private const int ICON_SMALL = 0;
    private const int ICON_BIG = 1;
    private const uint IMAGE_ICON = 1;
    private const uint LR_LOADFROMFILE = 0x00000010;
    private const int SM_CXICON = 11;
    private const int SM_CYICON = 12;
    private const int SM_CXSMICON = 49;
    private const int SM_CYSMICON = 50;

    private const int SW_SHOW = 5;
    private const int SW_RESTORE = 9;

    private const uint NIM_ADD = 0x00000000;
    private const uint NIM_MODIFY = 0x00000001;
    private const uint NIM_DELETE = 0x00000002;
    private const uint NIF_MESSAGE = 0x00000001;
    private const uint NIF_ICON = 0x00000002;
    private const uint NIF_TIP = 0x00000004;

    private const uint MF_STRING = 0x00000000;
    private const uint MF_SEPARATOR = 0x00000800;
    private const uint TPM_RIGHTBUTTON = 0x0002;
    private const uint TPM_RETURNCMD = 0x0100;

    private const uint CmdRestore = 1001;
    private const uint CmdPresentation = 1002;
    private const uint CmdSyncShortcuts = 1003;
    private const uint CmdExit = 1004;

    private readonly IntPtr _hwnd;
    private readonly Action _restoreWindow;
    private readonly Action _openPresentation;
    private readonly Action _syncShortcuts;
    private readonly Action _exitApp;
    private readonly DispatcherQueue? _dispatcherQueue;
    private readonly SubclassProc _subclassProc;
    private readonly uint _taskbarCreatedMessage;
    private readonly object _trayLock = new();
    private Task _trayQueue = Task.CompletedTask;

    private readonly List<IntPtr> _ownedIcons = new();
    private readonly IntPtr _readyIcon;
    private readonly IntPtr _dirtyIcon;
    private readonly IntPtr _presentIcon;

    private BrandState _state = BrandState.Ready;
    private string _tip = "Jerry Workstation";
    private IntPtr _currentIcon;
    private bool _added;
    private volatile bool _disposed;

    public static void SetProcessAppUserModelId()
    {
        if (ShortcutService.IsPackaged) return;
        try
        {
            _ = SetCurrentProcessExplicitAppUserModelID(AppUserModelId);
        }
        catch
        {
            // Best-effort shell grouping.
        }
    }

    public static void ApplyWindowIcons(IntPtr hwnd, string icoPath)
    {
        if (hwnd == IntPtr.Zero || string.IsNullOrWhiteSpace(icoPath) || !File.Exists(icoPath)) return;

        int smCx = GetSystemMetrics(SM_CXSMICON);
        int smCy = GetSystemMetrics(SM_CYSMICON);
        int lgCx = GetSystemMetrics(SM_CXICON);
        int lgCy = GetSystemMetrics(SM_CYICON);

        IntPtr smallIcon = LoadImageW(IntPtr.Zero, icoPath, IMAGE_ICON, smCx > 0 ? smCx : 16, smCy > 0 ? smCy : 16, LR_LOADFROMFILE);
        if (smallIcon != IntPtr.Zero)
        {
            IntPtr prevSmall = SendMessageW(hwnd, WM_SETICON, new IntPtr(ICON_SMALL), smallIcon);
            if (prevSmall != IntPtr.Zero && prevSmall != smallIcon) DestroyIcon(prevSmall);
        }

        IntPtr bigIcon = LoadImageW(IntPtr.Zero, icoPath, IMAGE_ICON, lgCx > 0 ? lgCx : 32, lgCy > 0 ? lgCy : 32, LR_LOADFROMFILE);
        if (bigIcon != IntPtr.Zero)
        {
            IntPtr prevBig = SendMessageW(hwnd, WM_SETICON, new IntPtr(ICON_BIG), bigIcon);
            if (prevBig != IntPtr.Zero && prevBig != bigIcon) DestroyIcon(prevBig);
        }
    }

    public TrayIconService(
        IntPtr hwnd,
        Action restoreWindow,
        Action openPresentation,
        Action syncShortcuts,
        Action exitApp)
    {
        _hwnd = hwnd;
        _restoreWindow = restoreWindow;
        _openPresentation = openPresentation;
        _syncShortcuts = syncShortcuts;
        _exitApp = exitApp;
        _dispatcherQueue = DispatcherQueue.GetForCurrentThread();

        int smCx = GetSystemMetrics(SM_CXSMICON);
        int smCy = GetSystemMetrics(SM_CYSMICON);
        int cx = smCx > 0 ? smCx : 16;
        int cy = smCy > 0 ? smCy : 16;

        string iconsDir = Path.Combine(AppContext.BaseDirectory, "Assets", "Icons");
        _readyIcon = LoadTrayIcon(Path.Combine(iconsDir, "Brand.ico"), cx, cy);
        _dirtyIcon = LoadTrayIcon(Path.Combine(iconsDir, "Brand-Dirty.ico"), cx, cy);
        if (_dirtyIcon == IntPtr.Zero) _dirtyIcon = _readyIcon;
        _presentIcon = LoadTrayIcon(Path.Combine(iconsDir, "Brand-Present.ico"), cx, cy);
        if (_presentIcon == IntPtr.Zero) _presentIcon = _readyIcon;

        _currentIcon = _readyIcon;
        _taskbarCreatedMessage = RegisterWindowMessageW("TaskbarCreated");

        _subclassProc = WindowProc;
        if (_hwnd != IntPtr.Zero)
        {
            _ = SetWindowSubclass(_hwnd, _subclassProc, SubclassId, UIntPtr.Zero);
            IntPtr initialIcon = _currentIcon;
            string initialTip = _tip;
            EnqueueTrayWork(() => AddTrayIconOnWorker(initialIcon, initialTip));
        }
    }

    public void Update(string projectName, BrandState state, bool animate)
    {
        if (_disposed) return;

        string safeProject = string.IsNullOrWhiteSpace(projectName) ? Loc.Pick("工作台", "Workstation") : projectName.Trim();
        string stateLabel = state switch
        {
            BrandState.Presenting => Loc.Pick("演示中", "Presenting"),
            BrandState.Dirty => Loc.Pick("未保存", "Unsaved"),
            _ => Loc.Pick("已就绪", "Ready")
        };
        string rawTip = $"Jerry Workstation v{MainWindow.AppVersion} · {safeProject}（{stateLabel}）";
        string nextTip = rawTip.Length > 127 ? rawTip[..127] : rawTip;

        bool stateChanged = _state != state;
        bool tipChanged = !string.Equals(_tip, nextTip, StringComparison.Ordinal);
        if (!stateChanged && !tipChanged) return;

        _state = state;
        _tip = nextTip;

        IntPtr targetIcon = ResolveCurrentIcon(state);
        _currentIcon = targetIcon;
        EnqueueTrayWork(() => ModifyTrayIconOnWorker(targetIcon, nextTip));
    }

    public void Dispose()
    {
        Task finalTask;
        lock (_trayLock)
        {
            if (_disposed) return;
            _disposed = true;
            finalTask = _trayQueue.ContinueWith(
                previous =>
                {
                    _ = previous;
                    try
                    {
                        if (_hwnd != IntPtr.Zero && _added)
                        {
                            var nid = CreateNotifyData(IntPtr.Zero, string.Empty);
                            _ = Shell_NotifyIconW(NIM_DELETE, ref nid);
                            _added = false;
                        }
                    }
                    catch
                    {
                        // Best-effort cleanup on exit.
                    }
                },
                CancellationToken.None,
                TaskContinuationOptions.None,
                TaskScheduler.Default);
            _trayQueue = finalTask;
        }

        if (_hwnd != IntPtr.Zero)
        {
            _ = RemoveWindowSubclass(_hwnd, _subclassProc, SubclassId);
        }

        bool completed = false;
        try
        {
            completed = finalTask.Wait(TimeSpan.FromMilliseconds(1500));
        }
        catch
        {
            // Ignore wait errors during shutdown.
        }

        if (completed)
        {
            foreach (IntPtr icon in _ownedIcons)
            {
                if (icon != IntPtr.Zero) DestroyIcon(icon);
            }
            _ownedIcons.Clear();
        }
    }

    private IntPtr LoadTrayIcon(string path, int cx, int cy)
    {
        if (!File.Exists(path)) return IntPtr.Zero;
        IntPtr icon = LoadImageW(IntPtr.Zero, path, IMAGE_ICON, cx, cy, LR_LOADFROMFILE);
        if (icon != IntPtr.Zero) _ownedIcons.Add(icon);
        return icon;
    }

    private IntPtr ResolveCurrentIcon(BrandState state) => state switch
    {
        BrandState.Dirty => _dirtyIcon,
        BrandState.Presenting => _presentIcon,
        _ => _readyIcon
    };

    private void EnqueueTrayWork(Action action)
    {
        lock (_trayLock)
        {
            if (_disposed) return;
            _trayQueue = _trayQueue.ContinueWith(
                _ =>
                {
                    try
                    {
                        action();
                    }
                    catch
                    {
                        // Best-effort shell tray IPC.
                    }
                },
                CancellationToken.None,
                TaskContinuationOptions.None,
                TaskScheduler.Default);
        }
    }

    private NOTIFYICONDATAW CreateNotifyData(IntPtr icon, string tip) => new()
    {
        cbSize = (uint)Marshal.SizeOf<NOTIFYICONDATAW>(),
        hWnd = _hwnd,
        uID = TrayIconId,
        uFlags = NIF_MESSAGE | NIF_ICON | NIF_TIP,
        uCallbackMessage = CallbackMessage,
        hIcon = icon,
        szTip = tip,
        szInfo = string.Empty,
        szInfoTitle = string.Empty
    };

    private void AddTrayIconOnWorker(IntPtr icon, string tip)
    {
        if (_disposed || _hwnd == IntPtr.Zero) return;
        var nid = CreateNotifyData(icon, tip);
        _added = Shell_NotifyIconW(NIM_ADD, ref nid);
    }

    private void ModifyTrayIconOnWorker(IntPtr icon, string tip)
    {
        if (_disposed || _hwnd == IntPtr.Zero) return;
        var nid = CreateNotifyData(icon, tip);
        if (_added)
        {
            if (!Shell_NotifyIconW(NIM_MODIFY, ref nid))
            {
                _added = Shell_NotifyIconW(NIM_ADD, ref nid);
            }
        }
        else
        {
            _added = Shell_NotifyIconW(NIM_ADD, ref nid);
        }
    }

    private IntPtr WindowProc(
        IntPtr hWnd,
        uint uMsg,
        IntPtr wParam,
        IntPtr lParam,
        UIntPtr uIdSubclass,
        UIntPtr dwRefData)
    {
        if (!_disposed)
        {
            if (uMsg == CallbackMessage)
            {
                uint mouseMsg = unchecked((uint)(lParam.ToInt64() & 0xFFFF));
                switch (mouseMsg)
                {
                    case WM_LBUTTONUP:
                    case WM_LBUTTONDBLCLK:
                        InvokeRestore();
                        return IntPtr.Zero;
                    case WM_RBUTTONUP:
                    case WM_CONTEXTMENU:
                        ShowContextMenu();
                        return IntPtr.Zero;
                }
            }
            else if (_taskbarCreatedMessage != 0 && uMsg == _taskbarCreatedMessage)
            {
                IntPtr icon = _currentIcon;
                string tip = _tip;
                EnqueueTrayWork(() => AddTrayIconOnWorker(icon, tip));
            }
        }

        return DefSubclassProc(hWnd, uMsg, wParam, lParam);
    }

    private void InvokeRestore()
    {
        if (_disposed || _hwnd == IntPtr.Zero) return;
        _ = ShowWindow(_hwnd, IsIconic(_hwnd) ? SW_RESTORE : SW_SHOW);
        _ = SetForegroundWindow(_hwnd);
        Dispatch(_restoreWindow);
    }

    private void ShowContextMenu()
    {
        if (_disposed || _hwnd == IntPtr.Zero) return;

        IntPtr menu = CreatePopupMenu();
        if (menu == IntPtr.Zero) return;

        uint cmd = 0;
        try
        {
            _ = AppendMenuW(menu, MF_STRING, CmdRestore, Loc.Pick("打开 Jerry Workstation", "Open Jerry Workstation"));
            _ = AppendMenuW(menu, MF_STRING, CmdPresentation, Loc.Pick("进入演示模式 (F5)", "Present (F5)"));
            if (ShortcutService.IsPackaged)
                _ = AppendMenuW(menu, MF_STRING, CmdSyncShortcuts, Loc.Pick("创建或修复桌面快捷方式", "Create or repair desktop shortcut"));
            _ = AppendMenuW(menu, MF_SEPARATOR, 0, null);
            _ = AppendMenuW(menu, MF_STRING, CmdExit, Loc.Pick("退出", "Exit"));

            _ = GetCursorPos(out var pt);
            _ = SetForegroundWindow(_hwnd);
            cmd = TrackPopupMenuEx(menu, TPM_RETURNCMD | TPM_RIGHTBUTTON, pt.X, pt.Y, _hwnd, IntPtr.Zero);
        }
        finally
        {
            _ = DestroyMenu(menu);
            _ = PostMessageW(_hwnd, WM_NULL, IntPtr.Zero, IntPtr.Zero);
        }

        switch (cmd)
        {
            case CmdRestore:
                InvokeRestore();
                break;
            case CmdPresentation:
                InvokeRestore();
                Dispatch(_openPresentation);
                break;
            case CmdSyncShortcuts:
                Dispatch(_syncShortcuts);
                break;
            case CmdExit:
                Dispatch(_exitApp);
                break;
        }
    }

    private void Dispatch(Action action)
    {
        if (_disposed) return;
        if (_dispatcherQueue is not null)
        {
            _ = _dispatcherQueue.TryEnqueue(() =>
            {
                if (!_disposed) action();
            });
        }
        else
        {
            action();
        }
    }

    private delegate IntPtr SubclassProc(
        IntPtr hWnd,
        uint uMsg,
        IntPtr wParam,
        IntPtr lParam,
        UIntPtr uIdSubclass,
        UIntPtr dwRefData);

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NOTIFYICONDATAW
    {
        public uint cbSize;
        public IntPtr hWnd;
        public uint uID;
        public uint uFlags;
        public uint uCallbackMessage;
        public IntPtr hIcon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string szTip;
        public uint dwState;
        public uint dwStateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string szInfo;
        public uint uTimeoutOrVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string szInfoTitle;
        public uint dwInfoFlags;
        public Guid guidItem;
        public IntPtr hBalloonIcon;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SetCurrentProcessExplicitAppUserModelID(string appId);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool Shell_NotifyIconW(uint dwMessage, ref NOTIFYICONDATAW lpData);

    [DllImport("comctl32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowSubclass(IntPtr hWnd, SubclassProc pfnSubclass, UIntPtr uIdSubclass, UIntPtr dwRefData);

    [DllImport("comctl32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RemoveWindowSubclass(IntPtr hWnd, SubclassProc pfnSubclass, UIntPtr uIdSubclass);

    [DllImport("comctl32.dll")]
    private static extern IntPtr DefSubclassProc(IntPtr hWnd, uint uMsg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr LoadImageW(IntPtr hInst, string name, uint type, int cx, int cy, uint fuLoad);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SendMessageW(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PostMessageW(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int nIndex);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern uint RegisterWindowMessageW(string lpString);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsIconic(IntPtr hWnd);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr CreatePopupMenu();

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AppendMenuW(IntPtr hMenu, uint uFlags, nuint uIDNewItem, string? lpNewItem);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint TrackPopupMenuEx(IntPtr hMenu, uint uFlags, int x, int y, IntPtr hwnd, IntPtr lptpm);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyMenu(IntPtr hMenu);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetCursorPos(out POINT lpPoint);
}
