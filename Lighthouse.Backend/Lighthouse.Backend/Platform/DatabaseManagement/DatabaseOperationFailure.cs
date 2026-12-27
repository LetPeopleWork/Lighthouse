namespace Lighthouse.Backend.Platform.DatabaseManagement
{
    public enum DatabaseOperationFailure
    {
        CredentialsUnreadable,
        WrongPassword,
        BackupChanged,
        BackupNotVerifiable,
    }
}
