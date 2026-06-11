using FluentAssertions;
using IPhoneImporter.Infrastructure;
using IPhoneImporter.Models;

namespace IPhoneImporter.Tests;

[Trait("Category", "WP01")]
public sealed class HistoryRepositoryTests : IDisposable
{
    private readonly string _tempDir =
        Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

    private readonly HistoryRepository _repo;

    public HistoryRepositoryTests() => _repo = new HistoryRepository(_tempDir);

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    [Fact]
    public void Load_ReturnsEmptyHistory_WhenNoFileExists()
    {
        var h = _repo.Load();

        h.Records.Should().BeEmpty();
        h.Version.Should().Be(1);
    }

    [Fact]
    public void SaveAndLoad_RoundTrips_AllFields()
    {
        var importedAt = DateTimeOffset.UtcNow;
        var record = new ImportRecord
        {
            DeviceFileId = "IMG_0001.JPG:4194304",
            OriginalFileName = "IMG_0001.JPG",
            DestinationPath = @"C:\Photos\IMG_0001.JPG",
            ImportedAt = importedAt,
            FileSize = 4194304
        };
        var history = new ImportHistory { Records = [record] };

        _repo.Save(history);
        var loaded = _repo.Load();

        loaded.Version.Should().Be(1);
        loaded.Records.Should().HaveCount(1);
        loaded.Records[0].DeviceFileId.Should().Be("IMG_0001.JPG:4194304");
        loaded.Records[0].OriginalFileName.Should().Be("IMG_0001.JPG");
        loaded.Records[0].DestinationPath.Should().Be(@"C:\Photos\IMG_0001.JPG");
        loaded.Records[0].FileSize.Should().Be(4194304);
    }

    [Fact]
    public void Load_RecoversTempFile_WhenMainFileMissing()
    {
        // Arrange: save a valid history (writes .tmp then renames to main)
        var history = new ImportHistory();
        history.Records.Add(new ImportRecord
        {
            DeviceFileId = "IMG_0001.JPG:1000",
            OriginalFileName = "IMG_0001.JPG",
            DestinationPath = @"C:\Photos\IMG_0001.JPG",
            ImportedAt = DateTimeOffset.UtcNow,
            FileSize = 1000
        });
        _repo.Save(history);

        // Simulate interrupted write: copy main → .tmp, delete main
        var mainPath = Path.Combine(_tempDir, "history.json");
        var tmpPath = Path.Combine(_tempDir, "history.json.tmp");
        File.Copy(mainPath, tmpPath, overwrite: true);
        File.Delete(mainPath);

        // Act: Load should recover by completing the rename
        var loaded = _repo.Load();

        loaded.Records.Should().HaveCount(1);
        loaded.Records[0].DeviceFileId.Should().Be("IMG_0001.JPG:1000");
        File.Exists(mainPath).Should().BeTrue("recovery should restore main file");
    }

    [Fact]
    public void Save_IsIdempotent_WhenCalledTwice()
    {
        var h = new ImportHistory();
        h.Records.Add(new ImportRecord { DeviceFileId = "A:1", OriginalFileName = "A.jpg",
            DestinationPath = @"C:\A.jpg", ImportedAt = DateTimeOffset.UtcNow, FileSize = 1 });

        _repo.Save(h);
        _repo.Save(h);

        var loaded = _repo.Load();
        loaded.Records.Should().HaveCount(1, "saving twice should not duplicate records");
    }

    [Fact]
    public void MediaFile_BuildId_FormatsCorrectly()
    {
        var id = IPhoneImporter.Models.MediaFile.BuildId("IMG_0001.JPG", 4194304);
        id.Should().Be("IMG_0001.JPG:4194304");
    }
}
