using JerryWorkstation.Core;
using System.Runtime.InteropServices;
using System.Text;

namespace JerryWorkstation.App.Services;

internal static class ShortcutService
{
    private const string LinkName = "Jerry Workstation.lnk";
    private const string LegacyLinkName = "Jerry Workstation (MSIX).lnk";
    private const int ErrorInsufficientBuffer = 122;
    private static readonly StringComparer Paths = StringComparer.OrdinalIgnoreCase;

    public static bool IsPackaged { get; } = DetectPackaged();

    public static void EnsureShortcuts(bool overwriteExisting = false)
    {
        if (!IsPackaged)
            throw new InvalidOperationException(Loc.Pick("请从已安装的 Jerry Workstation 创建桌面快捷方式。", "Create shortcuts from the installed Jerry Workstation app."));

        string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        if (string.IsNullOrWhiteSpace(desktop)) throw new DirectoryNotFoundException(Loc.Pick("找不到桌面目录。", "Desktop folder not found."));

        string path = Path.Combine(desktop, LinkName);
        string explorer = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
        string arguments = $@"shell:AppsFolder\{Windows.ApplicationModel.Package.Current.Id.FamilyName}!Professional";
        string icon = Path.Combine(AppContext.BaseDirectory, "Assets", "Icons", "Brand.ico");
        string legacyExe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Programs", "JerryWorkstation", "JerryWorkstation.exe");

        bool IsPackagedLink(LinkInfo link) => Paths.Equals(link.Target, explorer) && Paths.Equals(link.Arguments, arguments);
        bool IsLegacyLink(LinkInfo link) => Paths.Equals(link.Target, legacyExe) && link.Arguments.Length == 0;

        var current = ReadShortcut(path);
        if (current != null && !IsPackagedLink(current) && !IsLegacyLink(current))
            throw new IOException(Loc.Pick("桌面已有同名的其他快捷方式，已保留原文件。", "A different shortcut with this name already exists. It was left untouched."));

        // Create a fresh link so a retired executable's AppUserModelID is never carried forward.
        if (current == null || overwriteExisting || !IsPackagedLink(current) || !Paths.Equals(current.Icon, icon))
        {
            string temporary = Path.Combine(desktop, $"JerryWorkstation-{Guid.NewGuid():N}.lnk");
            try
            {
                CreateShortcut(temporary, explorer, arguments, icon);
                if (ReadShortcut(temporary) is not { } candidate || !IsPackagedLink(candidate) || ReadShortcut(path) != current)
                    throw new IOException(Loc.Pick("快捷方式验证失败，已保留原文件。", "Verification failed. The original shortcut was kept."));
                File.Move(temporary, path, overwrite: current != null);
            }
            finally { File.Delete(temporary); }
        }

        string oldPath = Path.Combine(desktop, LegacyLinkName);
        if (ReadShortcut(oldPath) is { } old && IsPackagedLink(old)) File.Delete(oldPath);

        // Windows registers the packaged Start entry. Only retire the original per-user EXE link.
        string programs = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
        if (!string.IsNullOrWhiteSpace(programs))
        {
            string oldStart = Path.Combine(programs, LinkName);
            if (ReadShortcut(oldStart) is { } start && IsLegacyLink(start)) File.Delete(oldStart);
        }
    }

    public static void EnsureOnNormalStartup()
    {
        if (!IsPackaged || Environment.GetCommandLineArgs().Contains("--benchmark", StringComparer.OrdinalIgnoreCase) ||
            !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("JERRY_WORKSTATION_HOME"))) return;

        try { EnsureShortcuts(); }
        catch
        {
            // The app remains usable if Windows blocks desktop access. Settings provides a manual retry.
        }
    }

    private static bool DetectPackaged()
    {
        uint length = 0;
        return GetCurrentPackageFullName(ref length, IntPtr.Zero) is 0 or ErrorInsufficientBuffer;
    }

    private sealed record LinkInfo(string Target, string Arguments, string Icon);

    private static LinkInfo? ReadShortcut(string path)
    {
        if (!File.Exists(path)) return null;
        if (File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint))
            throw new IOException(Loc.Pick("已保留重定向的快捷方式。", "Redirected shortcut kept."));

        object obj = new ShellLink();
        try
        {
            ((IPersistFile)obj).Load(path, 0);
            var link = (IShellLinkW)obj;
            var buffer = new StringBuilder(32768);
            link.GetPath(buffer, buffer.Capacity, IntPtr.Zero, 0);
            string target = buffer.ToString();
            link.GetArguments(buffer.Clear(), buffer.Capacity);
            string args = buffer.ToString();
            link.GetIconLocation(buffer.Clear(), buffer.Capacity, out _);
            return new LinkInfo(target, args, buffer.ToString());
        }
        finally { Marshal.FinalReleaseComObject(obj); }
    }

    private static void CreateShortcut(string path, string explorer, string arguments, string icon)
    {
        object obj = new ShellLink();
        try
        {
            var link = (IShellLinkW)obj;
            link.SetPath(explorer);
            link.SetArguments(arguments);
            link.SetIconLocation(icon, 0);
            link.SetDescription("Jerry Workstation Professional");
            ((IPersistFile)obj).Save(path, true);
        }
        finally { Marshal.FinalReleaseComObject(obj); }
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetCurrentPackageFullName(ref uint packageFullNameLength, IntPtr packageFullName);

    [ComImport]
    [Guid("00021401-0000-0000-C000-000000000046")]
    private class ShellLink
    {
    }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("000214F9-0000-0000-C000-000000000046")]
    private interface IShellLinkW
    {
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszFile, int cch, IntPtr pfd, uint fFlags);
        void GetIDList(out IntPtr ppidl);
        void SetIDList(IntPtr pidl);
        void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszName, int cch);
        void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string pszName);
        void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszDir, int cch);
        void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string pszDir);
        void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszArgs, int cch);
        void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string pszArgs);
        void GetHotkey(out ushort pwHotkey);
        void SetHotkey(ushort wHotkey);
        void GetShowCmd(out int piShowCmd);
        void SetShowCmd(int iShowCmd);
        void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszIconPath, int cch, out int piIcon);
        void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string pszIconPath, int iIcon);
        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string pszPathRel, uint dwReserved);
        void Resolve(IntPtr hwnd, uint fFlags);
        void SetPath([MarshalAs(UnmanagedType.LPWStr)] string pszFile);
    }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("0000010b-0000-0000-C000-000000000046")]
    private interface IPersistFile
    {
        void GetClassID(out Guid pClassID);
        [PreserveSig]
        int IsDirty();
        void Load([MarshalAs(UnmanagedType.LPWStr)] string pszFileName, uint dwMode);
        void Save([MarshalAs(UnmanagedType.LPWStr)] string pszFileName, [MarshalAs(UnmanagedType.Bool)] bool fRemember);
        void SaveCompleted([MarshalAs(UnmanagedType.LPWStr)] string pszFileName);
        void GetCurFile([MarshalAs(UnmanagedType.LPWStr)] out string ppszFileName);
    }
}
