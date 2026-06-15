namespace IPhoneImporter.Services;

public interface IMediaDeviceAdapter
{
    bool DirectoryExists(string path);
    IEnumerable<string> EnumerateDirectories(string path);
    IEnumerable<string> EnumerateFiles(string path, string searchPattern, SearchOption searchOption);
    (long Length, DateTime? CreationTime) GetFileInfo(string path);
    void DownloadFile(string devicePath, Stream outputStream);
}
