using System.Text.Json;

namespace IPhoneImporter.Infrastructure;

public sealed class UserSettings
{
    public string? LastOutputFolder { get; set; }

    private static readonly string _path = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "IPhoneImporter", "settings.json");

    private static readonly JsonSerializerOptions _opts =
        new() { WriteIndented = true, PropertyNameCaseInsensitive = true };

    public static UserSettings Load()
    {
        try
        {
            if (!File.Exists(_path)) return new UserSettings();
            var json = File.ReadAllText(_path);
            return JsonSerializer.Deserialize<UserSettings>(json, _opts) ?? new UserSettings();
        }
        catch
        {
            return new UserSettings();
        }
    }

    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        File.WriteAllText(_path, JsonSerializer.Serialize(this, _opts));
    }
}
