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

    private static readonly string[] KnownRootFolders =
    [
        @"\Internal Storage\DCIM",
        @"\Internal Storage\Videos",
        @"\Phone\DCIM"
    ];

    public IEnumerable<MediaFile> EnumerateFiles(IMediaDeviceAdapter device)
    {
        var roots = ResolveRoots(device);

        foreach (var root in roots)
        {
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

    private static List<string> ResolveRoots(IMediaDeviceAdapter device)
    {
        var known = KnownRootFolders.Where(device.DirectoryExists).ToList();
        if (known.Count > 0)
            return known;

        // Known paths missed — walk up to 3 levels from root to find DCIM folders.
        var discovered = new List<string>();
        DiscoverDcim(device, @"\", 0, discovered);
        return discovered;
    }

    private static void DiscoverDcim(IMediaDeviceAdapter device, string path, int depth, List<string> found)
    {
        if (depth > 3)
            return;

        IEnumerable<string> children;
        try { children = device.EnumerateDirectories(path); }
        catch { return; }

        foreach (var child in children)
        {
            var name = Path.GetFileName(child);
            if (string.Equals(name, "DCIM", StringComparison.OrdinalIgnoreCase))
                found.Add(child);
            else
                DiscoverDcim(device, child, depth + 1, found);
        }
    }
}
