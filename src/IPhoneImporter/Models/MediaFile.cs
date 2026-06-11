namespace IPhoneImporter.Models;

public sealed class MediaFile
{
    public string DeviceFileId { get; init; } = string.Empty;
    public string FileName { get; init; } = string.Empty;
    public string DevicePath { get; init; } = string.Empty;
    public long FileSize { get; init; }
    public DateTime? CreatedAt { get; init; }

    public static string BuildId(string fileName, long fileSize) =>
        $"{fileName}:{fileSize}";
}
