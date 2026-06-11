using IPhoneImporter.Models;

namespace IPhoneImporter.Services;

public interface IImportHistoryService
{
    bool IsAlreadyImported(MediaFile file);
    void RecordImport(MediaFile file, string destinationPath);
    int TotalRecorded { get; }
}
