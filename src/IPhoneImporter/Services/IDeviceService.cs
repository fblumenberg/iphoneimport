using MediaDevices;

namespace IPhoneImporter.Services;

public interface IDeviceService : IDisposable
{
    /// <summary>
    /// Connects to the first available iPhone.
    /// </summary>
    /// <exception cref="IPhoneImporter.Exceptions.DeviceNotFoundException">No iPhone connected.</exception>
    /// <exception cref="IPhoneImporter.Exceptions.DeviceAccessDeniedException">iPhone is locked or not trusted.</exception>
    MediaDevice Connect();
}
