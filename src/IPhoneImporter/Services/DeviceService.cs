using MediaDevices;
using IPhoneImporter.Exceptions;

namespace IPhoneImporter.Services;

public sealed class DeviceService : IDeviceService
{
    private readonly IDeviceListProvider _provider;

    // Production constructor
    public DeviceService() : this(new DefaultDeviceListProvider()) { }

    // Test constructor
    public DeviceService(IDeviceListProvider provider) => _provider = provider;

    public MediaDevice Connect()
    {
        var devices = _provider.GetDevices().ToList();

        if (devices.Count == 0)
            throw new DeviceNotFoundException();

        var iPhone = devices.FirstOrDefault(d =>
            d.Description.Contains("iPhone", StringComparison.OrdinalIgnoreCase) ||
            d.FriendlyName.Contains("iPhone", StringComparison.OrdinalIgnoreCase));

        if (iPhone is null)
            throw new DeviceNotFoundException();

        try
        {
            iPhone.Connect();
            return iPhone;
        }
        catch (Exception ex) when (IsAccessDenied(ex))
        {
            iPhone.Dispose();
            throw new DeviceAccessDeniedException();
        }
    }

    private static bool IsAccessDenied(Exception ex) =>
        ex.Message.Contains("Access", StringComparison.OrdinalIgnoreCase) ||
        ex.HResult == unchecked((int)0x80070005);

    public void Dispose() { }
}
