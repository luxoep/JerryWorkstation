using JerryWorkstation.Core;
using System.Text.Json;

namespace JerryWorkstation.App.Services;

internal sealed record Preferences
{
    public static string Home { get; } = ResolveHome();
    private static string ResolveHome()
    {
        var custom = Environment.GetEnvironmentVariable("JERRY_WORKSTATION_HOME");
        if (!string.IsNullOrWhiteSpace(custom)) return custom;
        try
        {
            _ = Windows.ApplicationModel.Package.Current.Id;
            return Windows.Storage.ApplicationData.Current.LocalFolder.Path;
        }
        catch (Exception) { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "JerryWorkstation"); }
    }
    private static string FilePath => Path.Combine(Home, "settings.json");

    public string Language { get; init; } = Loc.Chinese;
    public string Email { get; init; } = "";
    public bool IncludeEmail { get; init; }
    public bool Glass { get; init; } = true;
    public bool Motion { get; init; } = true;
    public string ExportFolder { get; init; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Jerry Workstation");

    public static Task<Preferences> LoadAsync() => Task.Run(() =>
        File.Exists(FilePath) ? JsonSerializer.Deserialize<Preferences>(File.ReadAllText(FilePath))
            ?? throw new InvalidDataException(Loc.Pick("偏好设置文件为空。", "Preferences file is empty.")) : new Preferences());

    public Task SaveAsync() => Task.Run(() =>
    {
        Directory.CreateDirectory(Home);
        string temporary = FilePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temporary, FilePath, true);
        }
        finally { File.Delete(temporary); }
    });
}
