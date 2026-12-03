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

    private static MediaFile MakeFile(string name, long size, DateTime? createdAt) =>
        new() { FileName = name, DevicePath = $@"\DCIM\{name}", FileSize = size,
                DeviceFileId = MediaFile.BuildId(name, size), CreatedAt = createdAt };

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
    public void Import_SetsDestinationTimestamps_FromDeviceCreatedAt()
    {
        var histMock = new Mock<IImportHistoryService>();
        var devMock = new Mock<IMediaDeviceAdapter>();
        histMock.Setup(h => h.IsAlreadyImported(It.IsAny<MediaFile>())).Returns(false);

        // Use a fixed, distinctive date far from "now" so the test can't
        // accidentally pass because the copy happened to run at that instant.
        var deviceDate = new DateTime(2024, 3, 15, 8, 30, 0, DateTimeKind.Local);
        var file = MakeFile("A.jpg", 1000, deviceDate);

        var importer = new FileImporter(histMock.Object);
        var outputFolder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

        try
        {
            var result = importer.Import(new[] { file }, outputFolder, devMock.Object, dryRun: false);

            result.Copied.Should().Be(1);

            var dest = Path.Combine(outputFolder, "A.jpg");
            File.GetCreationTime(dest).Should().Be(deviceDate);
            File.GetLastWriteTime(dest).Should().Be(deviceDate);
        }
        finally
        {
            if (Directory.Exists(outputFolder))
                Directory.Delete(outputFolder, recursive: true);
        }
    }

    [Fact]
    public void Import_NullCreatedAt_KeepsCopyTimeTimestamp_AndStillSucceeds()
    {
        var histMock = new Mock<IImportHistoryService>();
        var devMock = new Mock<IMediaDeviceAdapter>();
        histMock.Setup(h => h.IsAlreadyImported(It.IsAny<MediaFile>())).Returns(false);

        var file = MakeFile("A.jpg", 1000, createdAt: null);

        var importer = new FileImporter(histMock.Object);
        var outputFolder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

        try
        {
            var before = DateTime.Now;
            var result = importer.Import(new[] { file }, outputFolder, devMock.Object, dryRun: false);
            var after = DateTime.Now;

            result.Copied.Should().Be(1);
            result.Failed.Should().Be(0);

            var dest = Path.Combine(outputFolder, "A.jpg");
            // No device date available -> destination keeps the OS-assigned
            // copy-time timestamp, which must fall within the test's own window.
            // Small buffers on both ends absorb DateTime.Now/file-system clock
            // resolution differences (Windows DateTime.Now ticks in ~15ms steps
            // and can occasionally read a hair after the file system's own
            // higher-resolution timestamp), without weakening the intent of the
            // assertion (copy-time behavior, not a device date far in the past/future).
            File.GetLastWriteTime(dest).Should().BeOnOrAfter(before.AddSeconds(-2)).And.BeOnOrBefore(after.AddSeconds(2));
        }
        finally
        {
            if (Directory.Exists(outputFolder))
                Directory.Delete(outputFolder, recursive: true);
        }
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

        // Give every file a distinctive device date so we can prove the
        // failed file's destination (if any artifact exists at all) was
        // never stamped with it.
        var deviceDate = new DateTime(2024, 3, 15, 8, 30, 0, DateTimeKind.Local);
        var importer = new FileImporter(histMock.Object);
        var files = new[]
        {
            MakeFile("A.jpg", 1000, deviceDate),
            MakeFile("B.jpg", 1000, deviceDate),
            MakeFile("C.jpg", 1000, deviceDate),
        };
        var outputFolder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

        try
        {
            var processed = new List<int>();
            var result = importer.Import(files, outputFolder, devMock.Object, dryRun: false,
                onProcessed: (_, current, _) => processed.Add(current));

            result.Copied.Should().Be(2);
            result.Failed.Should().Be(1);
            processed.Should().Equal(1, 2, 3);
            result.Failures.Should().HaveCount(1);
            result.Failures[0].FileName.Should().Be("B.jpg");

            // B.jpg must NOT be recorded in history (FR-015)
            histMock.Verify(h => h.RecordImport(
                It.Is<MediaFile>(f => f.FileName == "B.jpg"), It.IsAny<string>()), Times.Never);

            // The failed download must never reach the timestamp-setting logic.
            // File.OpenWrite may still leave a zero-byte artifact behind for B.jpg
            // (pre-existing behavior, unrelated to this fix), but that artifact's
            // creation time must NOT have been stamped with the device date -
            // proving the new timestamp code never ran on the failure path.
            var failedDest = Path.Combine(outputFolder, "B.jpg");
            if (File.Exists(failedDest))
                File.GetCreationTime(failedDest).Should().NotBe(deviceDate);
        }
        finally
        {
            if (Directory.Exists(outputFolder))
                Directory.Delete(outputFolder, recursive: true);
        }
    }

    [Fact]
    public void Import_AlreadyImportedFile_IsSkipped()
    {
        var histMock = new Mock<IImportHistoryService>();
        var devMock = new Mock<IMediaDeviceAdapter>();
        var file = MakeFile("A.jpg");
        histMock.Setup(h => h.IsAlreadyImported(file)).Returns(true);

        var importer = new FileImporter(histMock.Object);
        var outputFolder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

        try
        {
            var result = importer.Import(new[] { file }, outputFolder, devMock.Object, dryRun: false);

            result.Skipped.Should().Be(1);
            result.Copied.Should().Be(0);
            devMock.Verify(d => d.DownloadFile(It.IsAny<string>(), It.IsAny<Stream>()), Times.Never);

            // A skipped file must never reach File.OpenWrite, let alone the new
            // timestamp-setting logic - no destination file should exist at all.
            var dest = Path.Combine(outputFolder, "A.jpg");
            File.Exists(dest).Should().BeFalse();
        }
        finally
        {
            if (Directory.Exists(outputFolder))
                Directory.Delete(outputFolder, recursive: true);
        }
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
    public void Import_OnProcessed_IncludesSkippedFiles()
    {
        var histMock = new Mock<IImportHistoryService>();
        var devMock = new Mock<IMediaDeviceAdapter>();
        histMock.Setup(h => h.IsAlreadyImported(It.Is<MediaFile>(file => file.FileName == "A.jpg")))
            .Returns(true);
        var processed = new List<int>();

        var result = new FileImporter(histMock.Object).Import(
            [MakeFile("A.jpg"), MakeFile("B.jpg")], Path.GetTempPath(), devMock.Object,
            dryRun: true, onProcessed: (_, current, _) => processed.Add(current));

        processed.Should().Equal(1, 2);
        result.Skipped.Should().Be(1);
        result.Copied.Should().Be(1);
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
