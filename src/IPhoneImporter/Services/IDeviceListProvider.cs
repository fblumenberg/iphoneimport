using MediaDevices;

namespace IPhoneImporter.Services;

public interface IDeviceListProvider
{
    IEnumerable<MediaDevice> GetDevices();
}
