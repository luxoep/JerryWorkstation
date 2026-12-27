using Microsoft.UI.Xaml;
using Microsoft.Windows.AppLifecycle;
using JerryWorkstation.App.Services;
using System.Security.Cryptography;
using System.Text;

namespace JerryWorkstation.App;

public partial class App : Application
{
    private MainWindow? _window;
    private AppInstance? _owner;
    public App()
    {
        Services.TrayIconService.SetProcessAppUserModelId();
        InitializeComponent();
        UnhandledException += (_, e) => Log(e.Exception);
    }

    protected override async void OnLaunched(LaunchActivatedEventArgs args)
    {
        try
        {
            // Separate test workspaces can run concurrently. All launches for one workspace
            // converge on the same editor before any project database is opened.
            var home = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Preferences.Home)).ToUpperInvariant();
            var key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(home)));
            _owner = AppInstance.FindOrRegisterForKey("JerryWorkstation-" + key);
            if (!_owner.IsCurrent)
            {
                try { await _owner.RedirectActivationToAsync(AppInstance.GetCurrent().GetActivatedEventArgs()); }
                catch (Exception ex) { Log(ex); }
                Exit();
                return;
            }
            _owner.Activated += (_, _) => _window?.RestoreFromTray();
            _window = new MainWindow();
            _window.Activate();
        }
        catch (Exception ex) { Log(ex); throw; }
    }

    private static void Log(Exception exception)
    {
        try
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "JerryWorkstation");
            Directory.CreateDirectory(dir);
            File.AppendAllText(Path.Combine(dir, "crash.log"), $"{DateTime.Now:O} {exception}\n");
        }
        catch { /* Preserve the original exception. */ }
    }
}
