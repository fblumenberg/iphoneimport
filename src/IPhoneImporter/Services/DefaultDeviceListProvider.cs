using MediaDevices;

namespace IPhoneImporter.Services;

public sealed class DefaultDeviceListProvider : IDeviceListProvider
{
    public IEnumerable<MediaDevice> GetDevices() => MediaDevice.GetDevices();
}
