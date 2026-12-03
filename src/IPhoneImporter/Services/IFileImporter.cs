using IPhoneImporter.Models;

namespace IPhoneImporter.Services;

public interface IFileImporter
{
    ImportResult Import(
        IEnumerable<MediaFile> files,
        string outputFolder,
        IMediaDeviceAdapter device,
        bool dryRun,
        Action<MediaFile, int, int>? onProgress = null,
        Action<MediaFile, int, int>? onProcessed = null);
}
