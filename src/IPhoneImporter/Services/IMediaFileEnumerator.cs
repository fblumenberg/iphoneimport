using IPhoneImporter.Models;

namespace IPhoneImporter.Services;

public interface IMediaFileEnumerator
{
    IEnumerable<MediaFile> EnumerateFiles(
        IMediaDeviceAdapter device,
        Action<string>? onDebug = null,
        DateRangeFilter? filter = null);
}
