using IPhoneImporter.Models;

namespace IPhoneImporter.Services;

public sealed class FileImporter : IFileImporter
{
    private readonly IImportHistoryService _history;

    public FileImporter(IImportHistoryService history) => _history = history;

    public ImportResult Import(
        IEnumerable<MediaFile> files,
        string outputFolder,
        IMediaDeviceAdapter device,
        bool dryRun,
        Action<MediaFile, int, int>? onProgress = null,
        Action<MediaFile, int, int>? onProcessed = null)
    {
        var fileList = files.ToList();
        var result = new ImportResult { TotalFound = fileList.Count };
        int current = 0;

        if (!dryRun)
            Directory.CreateDirectory(outputFolder);

        foreach (var file in fileList)
        {
            current++;

            if (_history.IsAlreadyImported(file))
            {
                result.Skipped++;
                onProcessed?.Invoke(file, current, fileList.Count);
                continue;
            }

            if (dryRun)
            {
                result.Copied++;
                onProgress?.Invoke(file, current, fileList.Count);
                onProcessed?.Invoke(file, current, fileList.Count);
                continue;
            }

            var dest = Path.Combine(outputFolder, file.FileName);

            try
            {
                using (var stream = File.OpenWrite(dest))
                {
                    device.DownloadFile(file.DevicePath, stream);
                }

                if (file.CreatedAt is { } createdAt)
                {
                    File.SetCreationTime(dest, createdAt);
                    File.SetLastWriteTime(dest, createdAt);
                }

                _history.RecordImport(file, dest);
                result.Copied++;
                onProgress?.Invoke(file, current, fileList.Count);
            }
            catch (Exception ex)
            {
                result.Failed++;
                result.Failures.Add((file.FileName, ex.Message));
                // FR-015: do NOT call _history.RecordImport() on failure
            }
            onProcessed?.Invoke(file, current, fileList.Count);
        }

        return result;
    }
}
