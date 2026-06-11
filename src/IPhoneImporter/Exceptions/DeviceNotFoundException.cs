namespace IPhoneImporter.Exceptions;

public sealed class DeviceNotFoundException : Exception
{
    public DeviceNotFoundException()
        : base("No iPhone detected. Please connect your iPhone and unlock it.") { }
}
