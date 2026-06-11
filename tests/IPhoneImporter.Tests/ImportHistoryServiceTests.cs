using FluentAssertions;
using IPhoneImporter.Infrastructure;
using IPhoneImporter.Models;
using IPhoneImporter.Services;
using Moq;

namespace IPhoneImporter.Tests;

[Trait("Category", "WP03")]
public sealed class ImportHistoryServiceTests
{
    private readonly Mock<IHistoryRepository> _repoMock = new();

    private ImportHistoryService CreateService(ImportHistory? initial = null)
    {
        _repoMock.Setup(r => r.Load()).Returns(initial ?? new ImportHistory());
        return new ImportHistoryService(_repoMock.Object);
    }

    [Fact]
    public void IsAlreadyImported_ReturnsFalse_ForNewFile()
    {
        var svc = CreateService();
        var file = new MediaFile { DeviceFileId = "IMG_0001.JPG:1000", FileName = "IMG_0001.JPG", FileSize = 1000 };

        svc.IsAlreadyImported(file).Should().BeFalse();
    }

    [Fact]
    public void IsAlreadyImported_ReturnsTrue_AfterRecordImport()
    {
        var svc = CreateService();
        var file = new MediaFile { DeviceFileId = "IMG_0001.JPG:1000", FileName = "IMG_0001.JPG", FileSize = 1000 };

        svc.RecordImport(file, @"C:\Photos\IMG_0001.JPG");

        svc.IsAlreadyImported(file).Should().BeTrue();
    }

    [Fact]
    public void RecordImport_CallsSaveOnRepository()
    {
        var svc = CreateService();
        var file = new MediaFile { DeviceFileId = "IMG_0001.JPG:1000", FileName = "IMG_0001.JPG", FileSize = 1000 };

        svc.RecordImport(file, @"C:\Photos\IMG_0001.JPG");

        _repoMock.Verify(r => r.Save(It.IsAny<ImportHistory>()), Times.Once);
    }

    [Fact]
    public void RecordImport_StoresCorrectFields()
    {
        var svc = CreateService();
        var file = new MediaFile { DeviceFileId = "IMG_0001.JPG:1000", FileName = "IMG_0001.JPG", FileSize = 1000 };

        svc.RecordImport(file, @"C:\Photos\IMG_0001.JPG");

        _repoMock.Verify(r => r.Save(It.Is<ImportHistory>(h =>
            h.Records.Count == 1 &&
            h.Records[0].DeviceFileId == "IMG_0001.JPG:1000" &&
            h.Records[0].OriginalFileName == "IMG_0001.JPG" &&
            h.Records[0].DestinationPath == @"C:\Photos\IMG_0001.JPG" &&
            h.Records[0].FileSize == 1000
        )));
    }

    [Fact]
    public void LoadFromNonEmptyHistory_MarksExistingFilesAsImported()
    {
        var existing = new ImportHistory();
        existing.Records.Add(new ImportRecord
        {
            DeviceFileId = "IMG_0001.JPG:1000",
            OriginalFileName = "IMG_0001.JPG",
            DestinationPath = @"C:\Photos\IMG_0001.JPG",
            ImportedAt = DateTimeOffset.UtcNow,
            FileSize = 1000
        });
        var svc = CreateService(existing);
        var file = new MediaFile { DeviceFileId = "IMG_0001.JPG:1000" };

        svc.IsAlreadyImported(file).Should().BeTrue();
    }
}
