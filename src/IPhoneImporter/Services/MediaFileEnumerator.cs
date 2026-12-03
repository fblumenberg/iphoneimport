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

    public IEnumerable<MediaFile> EnumerateFiles(
        IMediaDeviceAdapter device,
        Action<string>? onDebug = null,
        DateRangeFilter? filter = null)
    {
        var roots = ResolveRoots(device, onDebug);

        foreach (var root in roots)
        {
            if (filter == null)
            {
                // Unchanged behaviour: recurse into all subdirs from root
                onDebug?.Invoke($"DEBUG SCAN  {root}  [all directories]");
                foreach (var file in ProcessFilePaths(
                    device.EnumerateFiles(root, "*", SearchOption.AllDirectories), device, onDebug))
                    yield return file;
            }
            else
            {
                // Filter active: enumerate subdirs explicitly so we can skip out-of-range dirs
                // before any file enumeration occurs (C-003).

                // 1. Files directly in root (no date-subdir layer)
                onDebug?.Invoke($"DEBUG SCAN  {root}  [top directory]");
                foreach (var file in ProcessFilePaths(
                    device.EnumerateFiles(root, "*", SearchOption.TopDirectoryOnly), device, onDebug))
                    yield return file;

                // 2. Subdirectories of root — apply date filter
                IEnumerable<string> subdirs;
                onDebug?.Invoke($"DEBUG LIST  {root}  [directories]");
                try { subdirs = device.EnumerateDirectories(root); }
                catch { subdirs = []; }

                foreach (var subdir in subdirs)
                {
                    var prefix = GetYearMonthPrefix(Path.GetFileName(subdir.TrimEnd('\\', '/')));
                    if (prefix != null && !filter.Includes(prefix))
                    {
                        onDebug?.Invoke($"DEBUG SKIP  {subdir}  [date filter]");
                        continue;
                    }
                    onDebug?.Invoke($"DEBUG SCAN  {subdir}  [all directories]");
                    foreach (var file in ProcessFilePaths(
                        device.EnumerateFiles(subdir, "*", SearchOption.AllDirectories), device, onDebug))
                        yield return file;
                }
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

    private static IEnumerable<MediaFile> ProcessFilePaths(
        IEnumerable<string> filePaths, IMediaDeviceAdapter device, Action<string>? onDebug)
    {
        foreach (var filePath in filePaths)
        {
            onDebug?.Invoke($"DEBUG FILE  {filePath}");   // BEFORE the extension filter

            var ext = Path.GetExtension(filePath);
            if (!PhotoVideoExtensions.Contains(ext))
                continue;

            var (length, createdAt) = device.GetFileInfo(filePath);
            onDebug?.Invoke($"DEBUG DATE  {filePath}  [{(createdAt is { } date ? date.ToString("yyyy-MM-dd HH:mm:ss") : "unavailable")}]");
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

    private static string? GetYearMonthPrefix(string name) =>
        name.Length >= 6 && name[..6].All(char.IsDigit) ? name[..6] : null;
}
