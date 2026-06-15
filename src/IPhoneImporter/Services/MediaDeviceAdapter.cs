using MediaDevices;

namespace IPhoneImporter.Services;

public sealed class MediaDeviceAdapter : IMediaDeviceAdapter
{
    private readonly MediaDevice _device;

    public MediaDeviceAdapter(MediaDevice device) => _device = device;

    public bool DirectoryExists(string path) => _device.DirectoryExists(path);

    public IEnumerable<string> EnumerateDirectories(string path) =>
        _device.EnumerateDirectories(path);

    public IEnumerable<string> EnumerateFiles(string path, string searchPattern, SearchOption searchOption) =>
        _device.EnumerateFiles(path, searchPattern, searchOption);

    public (long Length, DateTime? CreationTime) GetFileInfo(string path)
    {
        var info = _device.GetFileInfo(path);
        return ((long)info.Length, info.CreationTime);
    }

    public void DownloadFile(string devicePath, Stream outputStream) =>
        _device.DownloadFile(devicePath, outputStream);
}
