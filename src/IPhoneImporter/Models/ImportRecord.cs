namespace IPhoneImporter.Models;

public sealed class ImportRecord
{
    public string DeviceFileId { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public string DestinationPath { get; set; } = string.Empty;
    public DateTimeOffset ImportedAt { get; set; }
    public long FileSize { get; set; }
}
