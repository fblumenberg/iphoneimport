using IPhoneImporter.Models;

namespace IPhoneImporter.Services;

public sealed class MediaFileEnumerator : IMediaFileEnumerator
{
    private static readonly HashSet<string> PhotoVideoExtensions =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".heic", ".heif", ".png", ".gif", ".tiff",
            ".mp4", ".mov", ".m4v", ".3gp", ".avi"
        };

    private static readonly string[] RootFolders =
    [
        @"\Internal Storage\DCIM",
        @"\Internal Storage\Videos",
        @"\Phone\DCIM"
    ];

    public IEnumerable<MediaFile> EnumerateFiles(IMediaDeviceAdapter device)
    {
        foreach (var root in RootFolders)
        {
            if (!device.DirectoryExists(root))
                continue;

            foreach (var filePath in device.EnumerateFiles(root, "*", SearchOption.AllDirectories))
            {
                var ext = Path.GetExtension(filePath);
                if (!PhotoVideoExtensions.Contains(ext))
                    continue;

                var (length, createdAt) = device.GetFileInfo(filePath);
                var fileName = Path.GetFileName(filePath);

                yield return new MediaFile
                {
                    FileName = fileName,
                    DevicePath = filePath,
                    FileSize = length,
                    CreatedAt = createdAt,
                    DeviceFileId = MediaFile.BuildId(fileName, length)
                };
            }
        }
    }
}
