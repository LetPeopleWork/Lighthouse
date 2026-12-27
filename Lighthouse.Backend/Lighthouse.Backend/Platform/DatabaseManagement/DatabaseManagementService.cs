using Lighthouse.Backend.Data;
using Lighthouse.Backend.Platform.Encryption;
using System.IO.Compression;
using System.Text.Json;

namespace Lighthouse.Backend.Platform.DatabaseManagement
{
    public class DatabaseManagementService(
        IDatabaseManagementProvider provider,
        DatabaseMaintenanceGate gate,
        DatabaseOperationTracker tracker,
        ILogger<DatabaseManagementService> logger,
        IServiceProvider serviceProvider,
        TimeProvider timeProvider,
        IEncryptionKeyRingHolder keyRingHolder)
        : IDatabaseManagementService
    {
        private const string CredentialsUnreadableReason =
            "None of the stored credentials in this backup can be read with this installation's encryption key. Nothing has been changed.";

        private const string WrongPasswordReason = "The password is wrong. Nothing has been changed.";

        private const string BackupChangedReason = "This backup was changed or is damaged. Nothing has been changed.";

        private const string UnknownFormatReason =
            "This backup was changed, is damaged, or was made by a newer version of Lighthouse. Nothing has been changed.";

        private const string BackupNotVerifiableReason =
            "It was made by an older version of Lighthouse, which did not protect backups against changes. Nothing has been changed yet.";

        private readonly Dictionary<string, string> backupArtifacts = new();

        public DatabaseCapabilityStatus GetCapabilityStatus()
        {
            return new DatabaseCapabilityStatus(
                Provider: provider.ProviderName,
                IsOperationBlocked: gate.IsBlocked,
                BlockedReason: gate.BlockedReason,
                IsToolingAvailable: provider.IsToolingAvailable(),
                ToolingGuidanceMessage: provider.GetToolingGuidanceMessage(),
                ToolingGuidanceUrl: provider.GetToolingGuidanceUrl(),
                ActiveOperation: tracker.GetLatestStatus());
        }

        public DatabaseOperationStatus? GetOperationStatus(string operationId)
        {
            return tracker.GetStatus(operationId);
        }

        public async Task<DatabaseOperationStatus> CreateBackup(string password)
        {
            var operationId = GenerateOperationId();

            var acquisition = gate.TryAcquire(DatabaseOperationType.Backup, operationId);
            if (!acquisition.Acquired)
            {
                logger.LogWarning("Backup operation {OperationId} blocked: {Reason}", operationId, acquisition.BlockedReason);
                return new DatabaseOperationStatus(operationId, DatabaseOperationType.Backup, DatabaseOperationState.Failed, acquisition.BlockedReason);
            }

            _ = tracker.StartOperation(operationId, DatabaseOperationType.Backup);

            try
            {
                tracker.TransitionTo(operationId, DatabaseOperationState.Executing);
                logger.LogInformation("Starting backup operation {OperationId} for provider {Provider}", operationId, provider.ProviderName);

                var workingFolder = CreateWorkingFolder();

                try
                {
                    var contentFolder = Directory.CreateDirectory(Path.Combine(workingFolder, "content")).FullName;
                    _ = await provider.CreateBackup(contentFolder);
                    var manifest = CreateManifest();
                    var manifestPath = Path.Combine(contentFolder, "manifest.json");
                    await File.WriteAllTextAsync(manifestPath, JsonSerializer.Serialize(manifest));

                    backupArtifacts[operationId] = await SealBackup(contentFolder, workingFolder, password);

                    tracker.TransitionTo(operationId, DatabaseOperationState.Completed);
                    logger.LogInformation("Backup operation {OperationId} completed successfully", operationId);

                    return tracker.GetStatus(operationId)!;
                }
                finally
                {
                    DeleteWorkingFolder(workingFolder);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Backup operation {OperationId} failed", operationId);
                tracker.TransitionToFailed(operationId, ex.Message);
                return tracker.GetStatus(operationId)!;
            }
            finally
            {
                gate.Release(operationId);
            }
        }

        public async Task<DatabaseOperationStatus> RestoreBackup(
            Stream backupFile,
            string password,
            UnreadableCredentials onUnreadable = UnreadableCredentials.StopRestore,
            UnverifiableBackup onUnverifiable = UnverifiableBackup.StopRestore)
        {
            var operationId = GenerateOperationId();

            var acquisition = gate.TryAcquire(DatabaseOperationType.Restore, operationId);
            if (!acquisition.Acquired)
            {
                logger.LogWarning("Restore operation {OperationId} blocked: {Reason}", operationId, acquisition.BlockedReason);
                return new DatabaseOperationStatus(operationId, DatabaseOperationType.Restore, DatabaseOperationState.Failed, acquisition.BlockedReason);
            }

            _ = tracker.StartOperation(operationId, DatabaseOperationType.Restore);

            try
            {
                tracker.TransitionTo(operationId, DatabaseOperationState.Executing);
                logger.LogInformation("Starting restore operation {OperationId} for provider {Provider}", operationId, provider.ProviderName);

                var workingFolder = CreateWorkingFolder();

                try
                {
                    var uploadPath = await KeepUpload(backupFile, workingFolder);
                    var archivePath = Path.Combine(workingFolder, "opened.zip");
                    var canBeVerified = SealedBackupFile.IsOne(uploadPath);
                    var opening = canBeVerified
                        ? SealedBackupFile.Open(uploadPath, archivePath, password)
                        : OpenOldBackup(uploadPath, archivePath, password);

                    if (opening != BackupOpening.Opened)
                    {
                        return Refuse(operationId, opening);
                    }

                    // Only a file that was decrypted and unpacked is known to be an old backup, so the question waits until here.
                    var extractDir = ExtractArchive(archivePath, workingFolder);

                    if (!canBeVerified && onUnverifiable == UnverifiableBackup.StopRestore)
                    {
                        return Stop(operationId, DatabaseOperationFailure.BackupNotVerifiable, BackupNotVerifiableReason);
                    }

                    var nothingReadable = await NoStoredCredentialCanBeRead(extractDir);

                    if (nothingReadable && onUnreadable == UnreadableCredentials.StopRestore)
                    {
                        return Stop(operationId, DatabaseOperationFailure.CredentialsUnreadable, CredentialsUnreadableReason);
                    }

                    await provider.RestoreBackup(extractDir);

                    if (nothingReadable)
                    {
                        RemoveTheCredentialsNoKeyHereCanRead(operationId);
                    }

                    MigrateAndSeedDatabase();

                    tracker.TransitionTo(operationId, DatabaseOperationState.Completed);
                    logger.LogInformation("Restore operation {OperationId} completed successfully", operationId);

                    return tracker.GetStatus(operationId)!;
                }
                finally
                {
                    DeleteWorkingFolder(workingFolder);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Restore operation {OperationId} failed", operationId);
                tracker.TransitionToFailed(operationId, ex.Message);
                return tracker.GetStatus(operationId)!;
            }
            finally
            {
                gate.Release(operationId);
            }
        }

        // Restoring a backup whose credentials the running key reads none of leaves a database the next start refuses,
        // so that one answer stops the restore; any other answer, including not being able to tell, lets it go ahead,
        // exactly as the start itself decides.
        private async Task<bool> NoStoredCredentialCanBeRead(string extractDir)
        {
            await using var staged = await provider.StageBackup(extractDir);

            var finding = new DatabaseSecretReadabilityProbe(staged.OpenConnection).Look(keyRingHolder.Current);

            return finding.Readability == StoredSecretReadability.NothingReadable;
        }

        // The operator chose to restore anyway, so the credentials the running key cannot read are given up before the
        // next start sees them and refuses; each one is entered again in its Connection.
        private void RemoveTheCredentialsNoKeyHereCanRead(string operationId)
        {
            logger.LogWarning("Restore operation {OperationId} removes the stored credentials this installation's key cannot read, as the operator chose", operationId);

            using var live = provider.CreateConnection();
            new UnreadableStoredSecrets(keyRingHolder.Current).RemoveFrom(live);
        }

        private static async Task<string> KeepUpload(Stream backupFile, string workingFolder)
        {
            var uploadPath = Path.Combine(workingFolder, "upload");
            await using var upload = File.Create(uploadPath);
            await backupFile.CopyToAsync(upload);
            return uploadPath;
        }

        private static BackupOpening OpenOldBackup(string uploadPath, string archivePath, string password)
        {
            OldBackupFile.Decrypt(uploadPath, archivePath, password);
            return BackupOpening.Opened;
        }

        private DatabaseOperationStatus Refuse(string operationId, BackupOpening opening)
        {
            var (failureCode, reason) = opening switch
            {
                BackupOpening.WrongPassword => (DatabaseOperationFailure.WrongPassword, WrongPasswordReason),
                BackupOpening.Changed => (DatabaseOperationFailure.BackupChanged, BackupChangedReason),
                BackupOpening.UnknownFormat => (DatabaseOperationFailure.BackupChanged, UnknownFormatReason),
                _ => throw new ArgumentOutOfRangeException(nameof(opening), opening, "Only a backup that was not opened can be refused."),
            };

            return Stop(operationId, failureCode, reason);
        }

        private DatabaseOperationStatus Stop(string operationId, DatabaseOperationFailure failureCode, string reason)
        {
            logger.LogWarning("Restore operation {OperationId} stopped before the database was touched: {FailureCode}", operationId, failureCode);
            tracker.TransitionToFailed(operationId, reason, failureCode);
            return tracker.GetStatus(operationId)!;
        }

        public async Task<DatabaseOperationStatus> ClearDatabase()
        {
            var operationId = GenerateOperationId();

            var acquisition = gate.TryAcquire(DatabaseOperationType.Clear, operationId);
            if (!acquisition.Acquired)
            {
                logger.LogWarning("Clear operation {OperationId} blocked: {Reason}", operationId, acquisition.BlockedReason);
                return new DatabaseOperationStatus(operationId, DatabaseOperationType.Clear, DatabaseOperationState.Failed, acquisition.BlockedReason);
            }

            _ = tracker.StartOperation(operationId, DatabaseOperationType.Clear);

            try
            {
                tracker.TransitionTo(operationId, DatabaseOperationState.Executing);
                logger.LogInformation("Starting clear operation {OperationId} for provider {Provider}", operationId, provider.ProviderName);

                await provider.ClearDatabase();

                MigrateAndSeedDatabase();

                tracker.TransitionTo(operationId, DatabaseOperationState.Completed);
                logger.LogInformation("Clear operation {OperationId} completed successfully", operationId);

                return tracker.GetStatus(operationId)!;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Clear operation {OperationId} failed", operationId);
                tracker.TransitionToFailed(operationId, ex.Message);
                return tracker.GetStatus(operationId)!;
            }
            finally
            {
                gate.Release(operationId);
            }
        }

        public Stream GetBackupArtifact(string operationId)
        {
            if (!backupArtifacts.TryGetValue(operationId, out var path) || !File.Exists(path))
            {
                throw new FileNotFoundException($"Backup artifact for operation {operationId} not found.");
            }

            return File.OpenRead(path);
        }

        private void MigrateAndSeedDatabase()
        {
            using var scope = serviceProvider.CreateScope();
            var scopedProvider = scope.ServiceProvider;

            try
            {
                provider.RecycleConnection();

                DatabaseConfigurator.ApplyMigrations(scopedProvider);

                DatabaseConfigurator.SeedDatabase(scopedProvider);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error during database migration and seeding after restore");
            }
        }

        private static string GenerateOperationId()
        {
            return Guid.NewGuid().ToString("N")[..12];
        }

        private Dictionary<string, string> CreateManifest()
        {
            var manifest = new Dictionary<string, string>
            {
                ["provider"] = provider.ProviderName,
                ["createdAt"] = timeProvider.GetUtcNow().UtcDateTime.ToString("O"),
                ["appVersion"] = GetAppVersion(),
            };

            var serverVersion = provider.GetServerVersion();
            if (serverVersion != null)
            {
                manifest["serverVersion"] = serverVersion;
            }

            return manifest;
        }

        private static string GetAppVersion()
        {
            return typeof(DatabaseManagementService).Assembly.GetName().Version?.ToString() ?? "unknown";
        }

        // Everything in plain form lives in here. On Linux and macOS only the account of the server can read it.
        private static string CreateWorkingFolder() => Directory.CreateTempSubdirectory("lighthouse-db-").FullName;

        private void DeleteWorkingFolder(string path)
        {
            try
            {
                Directory.Delete(path, recursive: true);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Could not delete the working folder {WorkingFolder}. It can hold database content that is not encrypted, so delete it by hand", path);
            }
        }

        private static async Task<string> SealBackup(string contentFolder, string workingFolder, string password)
        {
            var archivePath = Path.Combine(workingFolder, "content.zip");
            await ZipFile.CreateFromDirectoryAsync(contentFolder, archivePath);

            var sealedPath = Path.Combine(Path.GetTempPath(), $"lighthouse-backup-{Guid.NewGuid():N}.zip");
            await using var archive = File.OpenRead(archivePath);
            SealedBackupFile.Write(archive, sealedPath, password);
            return sealedPath;
        }

        private static string ExtractArchive(string archivePath, string workingFolder)
        {
            var extractDir = Directory.CreateDirectory(Path.Combine(workingFolder, "extracted")).FullName;

            try
            {
                ExtractToDirectorySafely(archivePath, extractDir);
            }
            catch (InvalidDataException ex)
            {
                throw new InvalidOperationException(
                    "Failed to extract the backup archive. The file may be corrupted or not a valid backup.", ex);
            }

            File.Delete(archivePath);
            return extractDir;
        }

        private static void ExtractToDirectorySafely(string zipPath, string destinationDir)
        {
            var fullDestination = Path.GetFullPath(destinationDir);

            using var archive = ZipFile.OpenRead(zipPath);
            foreach (var entry in archive.Entries)
            {
                // Skip directory entries
                if (string.IsNullOrEmpty(entry.Name))
                    continue;

                var destinationPath = Path.GetFullPath(Path.Combine(fullDestination, entry.FullName));

                // Ensure the entry resolves inside the destination directory
                if (!destinationPath.StartsWith(fullDestination + Path.DirectorySeparatorChar, StringComparison.Ordinal))
                    throw new InvalidOperationException($"Zip Slip detected: {entry.FullName}");

                Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);
                entry.ExtractToFile(destinationPath, overwrite: true);
            }
        }
    }
}
