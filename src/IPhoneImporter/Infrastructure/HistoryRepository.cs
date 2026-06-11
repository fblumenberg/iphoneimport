using System.Text.Json;
using IPhoneImporter.Models;

namespace IPhoneImporter.Infrastructure;

public sealed class HistoryRepository : IHistoryRepository
{
    private readonly string _appDataDir;
    private readonly string _historyPath;
    private readonly string _tempPath;

    private static readonly JsonSerializerOptions JsonOpts =
        new() { WriteIndented = true, PropertyNameCaseInsensitive = true };

    // Production constructor: stores history in %APPDATA%\iphoneimport\
    public HistoryRepository()
        : this(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "iphoneimport"))
    { }

    // Test constructor: allows injecting a temp directory
    public HistoryRepository(string appDataDir)
    {
        _appDataDir = appDataDir;
        _historyPath = Path.Combine(appDataDir, "history.json");
        _tempPath = Path.Combine(appDataDir, "history.json.tmp");
    }

    public ImportHistory Load()
    {
        // Recover from an interrupted previous write:
        // .tmp present but main file absent means rename was never completed.
        if (File.Exists(_tempPath) && !File.Exists(_historyPath))
            File.Move(_tempPath, _historyPath);

        if (!File.Exists(_historyPath))
            return new ImportHistory();

        var json = File.ReadAllText(_historyPath);
        return JsonSerializer.Deserialize<ImportHistory>(json, JsonOpts) ?? new ImportHistory();
    }

    public void Save(ImportHistory history)
    {
        Directory.CreateDirectory(_appDataDir);
        var json = JsonSerializer.Serialize(history, JsonOpts);
        File.WriteAllText(_tempPath, json);
        // Atomic on NTFS same-volume: old file is replaced in a single metadata op
        File.Move(_tempPath, _historyPath, overwrite: true);
    }
}
