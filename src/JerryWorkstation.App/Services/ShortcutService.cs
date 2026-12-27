using System.Runtime.InteropServices;
using System.Text;

namespace JerryWorkstation.App.Services;

internal static class ShortcutService
{
    public sealed record ShortcutReport(string StartMenuPath, string DesktopPath, bool StartMenuCreated, bool DesktopCreated);

    private const string ShortcutDescription = "Jerry Workstation · Professional 技术选型工作台";
    private const int ErrorSuccess = 0;
    private const int ErrorInsufficientBuffer = 122;

    private static readonly PropertyKey PkeyAppUserModelId = new()
    {
        fmtid = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"),
        pid = 5
    };

    public static bool IsPackaged { get; } = DetectPackaged();

    public static ShortcutReport EnsureShortcuts(bool overwriteExisting = false)
    {
        string startMenuPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Programs),
            "Jerry Workstation.lnk");
        string desktopPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
            IsPackaged ? "Jerry Workstation (MSIX).lnk" : "Jerry Workstation.lnk");
        string iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "Icons", "Brand.ico");

        if (IsPackaged)
        {
            bool desktopCreated = false;
            if (overwriteExisting || !File.Exists(desktopPath))
            {
                string family = Windows.ApplicationModel.Package.Current.Id.FamilyName;
                string explorerPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
                CreateShortcut(
                    shortcutPath: desktopPath,
                    targetPath: explorerPath,
                    arguments: $"shell:AppsFolder\\{family}!Professional",
                    workingDirectory: null,
                    iconPath: iconPath,
                    description: ShortcutDescription,
                    appUserModelId: null);
                desktopCreated = true;
            }
            return new ShortcutReport(startMenuPath, desktopPath, StartMenuCreated: false, DesktopCreated: desktopCreated);
        }

        string? processPath = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(processPath))
        {
            return new ShortcutReport(startMenuPath, desktopPath, StartMenuCreated: false, DesktopCreated: false);
        }

        bool startCreated = false;
        if (overwriteExisting || !File.Exists(startMenuPath))
        {
            CreateShortcut(
                shortcutPath: startMenuPath,
                targetPath: processPath,
                arguments: null,
                workingDirectory: AppContext.BaseDirectory,
                iconPath: iconPath,
                description: ShortcutDescription,
                appUserModelId: TrayIconService.AppUserModelId);
            startCreated = true;
        }

        bool unpackagedDesktopCreated = false;
        if (overwriteExisting || !File.Exists(desktopPath))
        {
            CreateShortcut(
                shortcutPath: desktopPath,
                targetPath: processPath,
                arguments: null,
                workingDirectory: AppContext.BaseDirectory,
                iconPath: iconPath,
                description: ShortcutDescription,
                appUserModelId: TrayIconService.AppUserModelId);
            unpackagedDesktopCreated = true;
        }

        return new ShortcutReport(startMenuPath, desktopPath, startCreated, unpackagedDesktopCreated);
    }

    public static void EnsureOnNormalStartup()
    {
        if (Environment.GetCommandLineArgs().Contains("--benchmark", StringComparer.OrdinalIgnoreCase) ||
            !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("JERRY_WORKSTATION_HOME")))
        {
            return;
        }

        try
        {
            _ = EnsureShortcuts(overwriteExisting: false);
        }
        catch
        {
            // Never fail app startup if shell shortcut creation is blocked.
        }
    }

    private static bool DetectPackaged()
    {
        try
        {
            uint length = 0;
            int result = GetCurrentPackageFullName(ref length, IntPtr.Zero);
            return result == ErrorSuccess || result == ErrorInsufficientBuffer;
        }
        catch
        {
            return false;
        }
    }

    private static void CreateShortcut(
        string shortcutPath,
        string targetPath,
        string? arguments,
        string? workingDirectory,
        string iconPath,
        string description,
        string? appUserModelId)
    {
        string? parent = Path.GetDirectoryName(shortcutPath);
        if (!string.IsNullOrWhiteSpace(parent))
        {
            Directory.CreateDirectory(parent);
        }

        object? comObj = null;
        try
        {
            comObj = new ShellLink();
            var link = (IShellLinkW)comObj;
            link.SetPath(targetPath);

            if (!string.IsNullOrWhiteSpace(arguments))
            {
                link.SetArguments(arguments);
            }

            if (!string.IsNullOrWhiteSpace(workingDirectory))
            {
                link.SetWorkingDirectory(workingDirectory);
            }

            if (!string.IsNullOrWhiteSpace(iconPath) && File.Exists(iconPath))
            {
                link.SetIconLocation(iconPath, 0);
            }

            link.SetDescription(description);

            if (!string.IsNullOrWhiteSpace(appUserModelId))
            {
                var propertyStore = (IPropertyStore)comObj;
                var prop = PropVariant.FromString(appUserModelId);
                try
                {
                    var key = PkeyAppUserModelId;
                    propertyStore.SetValue(ref key, ref prop);
                    propertyStore.Commit();
                }
                finally
                {
                    prop.Dispose();
                }
            }

            var persistFile = (IPersistFile)comObj;
            persistFile.Save(shortcutPath, true);
        }
        finally
        {
            if (comObj is not null && Marshal.IsComObject(comObj))
            {
                _ = Marshal.FinalReleaseComObject(comObj);
            }
        }
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetCurrentPackageFullName(ref uint packageFullNameLength, IntPtr packageFullName);

    [DllImport("ole32.dll")]
    private static extern int PropVariantClear(ref PropVariant pvar);

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct PropertyKey
    {
        public Guid fmtid;
        public uint pid;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PropVariant : IDisposable
    {
        public ushort vt;
        public ushort wReserved1;
        public ushort wReserved2;
        public ushort wReserved3;
        public IntPtr pwszVal;
        public IntPtr extra;

        public static PropVariant FromString(string value) => new()
        {
            vt = 31, // VT_LPWSTR
            pwszVal = Marshal.StringToCoTaskMemUni(value)
        };

        public void Dispose()
        {
            if (vt == 0 && pwszVal == IntPtr.Zero) return;
            if (PropVariantClear(ref this) != 0 && pwszVal != IntPtr.Zero)
            {
                Marshal.FreeCoTaskMem(pwszVal);
            }
            pwszVal = IntPtr.Zero;
            vt = 0;
        }
    }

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

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99")]
    private interface IPropertyStore
    {
        void GetCount(out uint cProps);
        void GetAt(uint iProp, out PropertyKey pkey);
        void GetValue(ref PropertyKey key, out PropVariant pv);
        void SetValue(ref PropertyKey key, ref PropVariant pv);
        void Commit();
    }
}
