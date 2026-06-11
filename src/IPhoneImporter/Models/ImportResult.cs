namespace IPhoneImporter.Models;

public sealed class ImportResult
{
    public int TotalFound { get; set; }
    public int Copied { get; set; }
    public int Skipped { get; set; }
    public int Failed { get; set; }
    public List<(string FileName, string Reason)> Failures { get; } = new();
}
