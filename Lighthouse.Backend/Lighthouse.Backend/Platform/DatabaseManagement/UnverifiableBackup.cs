namespace Lighthouse.Backend.Platform.DatabaseManagement
{
    // What a restore does with a backup from an older version, whose file cannot show whether it was changed: stop, and
    // change nothing, or restore it because the administrator trusts where it comes from.
    public enum UnverifiableBackup
    {
        StopRestore,
        Restore,
    }
}
