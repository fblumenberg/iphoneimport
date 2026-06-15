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
        @"\Internal Storage",   // iPhone: photos stored in yyyyMM_x subdirs (e.g. 202606_a)
        @"\Phone\DCIM"          // Android
    ];

    public IEnumerable<MediaFile> EnumerateFiles(IMediaDeviceAdapter device, Action<string>? onDebug = null)
    {
        var roots = ResolveRoots(device, onDebug);

        foreach (var root in roots)
        {
            foreach (var filePath in device.EnumerateFiles(root, "*", SearchOption.AllDirectories))
            {
                onDebug?.Invoke($"DEBUG FILE  {filePath}");   // BEFORE the extension filter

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

    private static List<string> ResolveRoots(IMediaDeviceAdapter device, Action<string>? onDebug)
    {
        var known = new List<string>();
        foreach (var folder in KnownRootFolders)
        {
            var exists = device.DirectoryExists(folder);
            onDebug?.Invoke($"DEBUG ROOT  {folder}  [{(exists ? "found" : "not found")}]");
            if (exists) known.Add(folder);
        }
        if (known.Count > 0)
            return known;

        // Known paths missed — walk up to 3 levels to find media storage roots (DCIM or Internal Storage).
        onDebug?.Invoke(@"DEBUG DISCOVER  starting walk from \");
        var discovered = new List<string>();
        DiscoverMediaRoots(device, @"\", 0, discovered, onDebug);

        if (discovered.Count == 0)
            onDebug?.Invoke(@"DEBUG WARN  no media storage root found on device");

        return discovered;
    }

    private static void DiscoverMediaRoots(IMediaDeviceAdapter device, string path, int depth,
        List<string> found, Action<string>? onDebug)
    {
        if (depth > 3)
            return;

        IEnumerable<string> children;
        try { children = device.EnumerateDirectories(path); }
        catch { return; }

        foreach (var child in children)
        {
            onDebug?.Invoke($"DEBUG WALK  {child}");

            var name = Path.GetFileName(child);
            if (string.Equals(name, "DCIM", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(name, "Internal Storage", StringComparison.OrdinalIgnoreCase))
                found.Add(child);
            else
                DiscoverMediaRoots(device, child, depth + 1, found, onDebug);
        }
    }
}
