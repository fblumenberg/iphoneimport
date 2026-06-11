using IPhoneImporter.Infrastructure;
using IPhoneImporter.Models;

namespace IPhoneImporter.Services;

public sealed class ImportHistoryService : IImportHistoryService
{
    private readonly IHistoryRepository _repo;
    private readonly ImportHistory _history;
    private readonly HashSet<string> _knownIds;

    public ImportHistoryService(IHistoryRepository repo)
    {
        _repo = repo;
        _history = repo.Load();
        _knownIds = _history.Records.Select(r => r.DeviceFileId).ToHashSet();
    }

    public bool IsAlreadyImported(MediaFile file) =>
        _knownIds.Contains(file.DeviceFileId);

    public void RecordImport(MediaFile file, string destinationPath)
    {
        var record = new ImportRecord
        {
            DeviceFileId = file.DeviceFileId,
            OriginalFileName = file.FileName,
            DestinationPath = destinationPath,
            ImportedAt = DateTimeOffset.UtcNow,
            FileSize = file.FileSize
        };
        _history.Records.Add(record);
        _knownIds.Add(file.DeviceFileId);
        _repo.Save(_history);
    }

    public int TotalRecorded => _history.Records.Count;
}
