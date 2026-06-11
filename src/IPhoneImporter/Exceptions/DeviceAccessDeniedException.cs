namespace IPhoneImporter.Exceptions;

public sealed class DeviceAccessDeniedException : Exception
{
    public DeviceAccessDeniedException()
        : base("iPhone found but access denied. Unlock your iPhone and tap 'Trust' if prompted.") { }
}
