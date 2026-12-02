using FluentAssertions;
using IPhoneImporter.Models;
using IPhoneImporter.Services;
using Moq;

namespace IPhoneImporter.Tests;

[Trait("Category", "WP02")]
public sealed class MediaFileEnumeratorTests
{
    private readonly MediaFileEnumerator _enumerator = new();

    [Theory]
    [InlineData(@"\Internal Storage\202601_a")]
    [InlineData(@"\Internal Storage\202601_a\")]
    public void EnumerateFiles_FilterSkipsOutOfRangeDirectory(string oldDirectory)
    {
        var adapter = new Mock<IMediaDeviceAdapter>();
        adapter.Setup(a => a.DirectoryExists(@"\Internal Storage")).Returns(true);
        adapter.Setup(a => a.EnumerateDirectories(@"\Internal Storage"))
            .Returns([oldDirectory, @"\Internal Storage\202606_a"]);
        adapter.Setup(a => a.EnumerateFiles(@"\Internal Storage\202606_a", "*", SearchOption.AllDirectories))
            .Returns([@"\Internal Storage\202606_a\IMG_0001.JPG"]);
        adapter.Setup(a => a.GetFileInfo(It.IsAny<string>()))
            .Returns((1000L, (DateTime?)null));

        var files = _enumerator.EnumerateFiles(adapter.Object, filter: new DateRangeFilter("202606", "202606")).ToList();

        files.Should().ContainSingle().Which.FileName.Should().Be("IMG_0001.JPG");
        adapter.Verify(a => a.EnumerateFiles(oldDirectory, It.IsAny<string>(), It.IsAny<SearchOption>()), Times.Never);
    }

    [Fact]
    public void EnumerateFiles_ReturnsPhotosAndVideos_WhenDcimExists()
    {
        var adapter = new Mock<IMediaDeviceAdapter>();
        adapter.Setup(a => a.DirectoryExists(@"\Internal Storage\DCIM")).Returns(true);
        adapter.Setup(a => a.DirectoryExists(@"\Internal Storage\Videos")).Returns(false);
        adapter.Setup(a => a.DirectoryExists(@"\Phone\DCIM")).Returns(false);
        adapter.Setup(a => a.EnumerateFiles(@"\Internal Storage\DCIM", "*", SearchOption.AllDirectories))
               .Returns([@"\Internal Storage\DCIM\100APPLE\IMG_0001.JPG",
                          @"\Internal Storage\DCIM\100APPLE\IMG_0002.MOV"]);
        adapter.Setup(a => a.GetFileInfo(@"\Internal Storage\DCIM\100APPLE\IMG_0001.JPG"))
               .Returns((4_000_000L, (DateTime?)null));
        adapter.Setup(a => a.GetFileInfo(@"\Internal Storage\DCIM\100APPLE\IMG_0002.MOV"))
               .Returns((45_000_000L, (DateTime?)null));

        var files = _enumerator.EnumerateFiles(adapter.Object).ToList();

        files.Should().HaveCount(2);
        files[0].FileName.Should().Be("IMG_0001.JPG");
        files[0].DeviceFileId.Should().Be("IMG_0001.JPG:4000000");
        files[1].FileName.Should().Be("IMG_0002.MOV");
    }

    [Fact]
    public void EnumerateFiles_ExcludesNonMediaFiles()
    {
        var adapter = new Mock<IMediaDeviceAdapter>();
        adapter.Setup(a => a.DirectoryExists(@"\Internal Storage\DCIM")).Returns(true);
        adapter.Setup(a => a.DirectoryExists(It.IsNotIn(@"\Internal Storage\DCIM"))).Returns(false);
        adapter.Setup(a => a.EnumerateFiles(@"\Internal Storage\DCIM", "*", SearchOption.AllDirectories))
               .Returns([@"\Internal Storage\DCIM\100APPLE\IMG_0001.AAE",
                          @"\Internal Storage\DCIM\100APPLE\IMG_0001.JPG"]);
        adapter.Setup(a => a.GetFileInfo(@"\Internal Storage\DCIM\100APPLE\IMG_0001.JPG"))
               .Returns((1000L, (DateTime?)null));

        var files = _enumerator.EnumerateFiles(adapter.Object).ToList();

        files.Should().HaveCount(1);
        files[0].FileName.Should().Be("IMG_0001.JPG");
    }

    [Fact]
    public void EnumerateFiles_ReturnsEmpty_WhenNoDcimFolder()
    {
        var adapter = new Mock<IMediaDeviceAdapter>();
        adapter.Setup(a => a.DirectoryExists(It.IsAny<string>())).Returns(false);

        var files = _enumerator.EnumerateFiles(adapter.Object).ToList();

        files.Should().BeEmpty();
    }

    [Fact]
    public void EnumerateFiles_DeviceFileId_IsCorrectlyFormatted()
    {
        var adapter = new Mock<IMediaDeviceAdapter>();
        adapter.Setup(a => a.DirectoryExists(@"\Internal Storage\DCIM")).Returns(true);
        adapter.Setup(a => a.DirectoryExists(It.IsNotIn(@"\Internal Storage\DCIM"))).Returns(false);
        adapter.Setup(a => a.EnumerateFiles(@"\Internal Storage\DCIM", "*", SearchOption.AllDirectories))
               .Returns([@"\Internal Storage\DCIM\100APPLE\IMG_0001.HEIC"]);
        adapter.Setup(a => a.GetFileInfo(It.IsAny<string>())).Returns((2_000_000L, (DateTime?)null));

        var files = _enumerator.EnumerateFiles(adapter.Object).ToList();

        files.Should().HaveCount(1);
        files[0].DeviceFileId.Should().Be("IMG_0001.HEIC:2000000");
    }
}
