namespace IPhoneImporter.Models;

public sealed class ImportHistory
{
    public int Version { get; set; } = 1;
    public List<ImportRecord> Records { get; set; } = new();
}
