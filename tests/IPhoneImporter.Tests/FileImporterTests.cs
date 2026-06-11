using FluentAssertions;
using IPhoneImporter.Models;
using IPhoneImporter.Services;
using Moq;

namespace IPhoneImporter.Tests;

[Trait("Category", "WP03")]
public sealed class FileImporterTests
{
    private static MediaFile MakeFile(string name, long size = 1000) =>
        new() { FileName = name, DevicePath = $@"\DCIM\{name}", FileSize = size,
                DeviceFileId = MediaFile.BuildId(name, size) };

    [Fact]
    public void Import_AllSucceed_CountsCorrect()
    {
        var histMock = new Mock<IImportHistoryService>();
        var devMock = new Mock<IMediaDeviceAdapter>();
        histMock.Setup(h => h.IsAlreadyImported(It.IsAny<MediaFile>())).Returns(false);

        var importer = new FileImporter(histMock.Object);
        var files = new[] { MakeFile("A.jpg"), MakeFile("B.jpg"), MakeFile("C.jpg") };

        var result = importer.Import(files, Path.GetTempPath(), devMock.Object, dryRun: false);

        result.Copied.Should().Be(3);
        result.Failed.Should().Be(0);
        result.Skipped.Should().Be(0);
        histMock.Verify(h => h.RecordImport(It.IsAny<MediaFile>(), It.IsAny<string>()), Times.Exactly(3));
    }

    [Fact]
    public void Import_SecondFileFails_LoopContinues_AndFailedNotRecorded()
    {
        var histMock = new Mock<IImportHistoryService>();
        var devMock = new Mock<IMediaDeviceAdapter>();
        histMock.Setup(h => h.IsAlreadyImported(It.IsAny<MediaFile>())).Returns(false);

        // Second file throws on DownloadFile
        devMock.Setup(d => d.DownloadFile(It.Is<string>(p => p.Contains("B.jpg")), It.IsAny<Stream>()))
               .Throws(new IOException("read error"));

        var importer = new FileImporter(histMock.Object);
        var files = new[] { MakeFile("A.jpg"), MakeFile("B.jpg"), MakeFile("C.jpg") };

        var result = importer.Import(files, Path.GetTempPath(), devMock.Object, dryRun: false);

        result.Copied.Should().Be(2);
        result.Failed.Should().Be(1);
        result.Failures.Should().HaveCount(1);
        result.Failures[0].FileName.Should().Be("B.jpg");

        // B.jpg must NOT be recorded in history (FR-015)
        histMock.Verify(h => h.RecordImport(
            It.Is<MediaFile>(f => f.FileName == "B.jpg"), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public void Import_AlreadyImportedFile_IsSkipped()
    {
        var histMock = new Mock<IImportHistoryService>();
        var devMock = new Mock<IMediaDeviceAdapter>();
        var file = MakeFile("A.jpg");
        histMock.Setup(h => h.IsAlreadyImported(file)).Returns(true);

        var importer = new FileImporter(histMock.Object);
        var result = importer.Import(new[] { file }, Path.GetTempPath(), devMock.Object, dryRun: false);

        result.Skipped.Should().Be(1);
        result.Copied.Should().Be(0);
        devMock.Verify(d => d.DownloadFile(It.IsAny<string>(), It.IsAny<Stream>()), Times.Never);
    }

    [Fact]
    public void Import_DryRun_NothingCopied_NothingRecorded()
    {
        var histMock = new Mock<IImportHistoryService>();
        var devMock = new Mock<IMediaDeviceAdapter>();
        histMock.Setup(h => h.IsAlreadyImported(It.IsAny<MediaFile>())).Returns(false);

        var importer = new FileImporter(histMock.Object);
        var files = new[] { MakeFile("A.jpg"), MakeFile("B.jpg") };
        var result = importer.Import(files, Path.GetTempPath(), devMock.Object, dryRun: true);

        result.Copied.Should().Be(2);
        devMock.Verify(d => d.DownloadFile(It.IsAny<string>(), It.IsAny<Stream>()), Times.Never);
        histMock.Verify(h => h.RecordImport(It.IsAny<MediaFile>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public void Import_OnProgressCallback_InvokedPerFile()
    {
        var histMock = new Mock<IImportHistoryService>();
        var devMock = new Mock<IMediaDeviceAdapter>();
        histMock.Setup(h => h.IsAlreadyImported(It.IsAny<MediaFile>())).Returns(false);

        var importer = new FileImporter(histMock.Object);
        var files = new[] { MakeFile("A.jpg"), MakeFile("B.jpg") };
        int callCount = 0;

        importer.Import(files, Path.GetTempPath(), devMock.Object, dryRun: false,
            onProgress: (_, _, _) => callCount++);

        callCount.Should().Be(2);
    }
}
