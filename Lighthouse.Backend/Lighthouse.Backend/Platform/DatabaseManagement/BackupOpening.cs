namespace Lighthouse.Backend.Platform.DatabaseManagement
{
    internal enum BackupOpening
    {
        Opened,
        WrongPassword,
        Changed,
        UnknownFormat,
    }
}
