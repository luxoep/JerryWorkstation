using Microsoft.UI.Xaml;

namespace JerryWorkstation.App;

public partial class App : Application
{
    private Window? _window;
    public App()
    {
        Services.TrayIconService.SetProcessAppUserModelId();
        InitializeComponent();
        UnhandledException += (_, e) => Log(e.Exception);
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        try
        {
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
