using IPhoneImporter.Models;

namespace IPhoneImporter.Infrastructure;

public interface IHistoryRepository
{
    ImportHistory Load();
    void Save(ImportHistory history);
}
