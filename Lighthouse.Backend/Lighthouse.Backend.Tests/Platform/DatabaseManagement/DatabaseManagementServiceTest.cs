using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Encryption;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Platform.DatabaseManagement;
using Lighthouse.Backend.Platform.UpdateQueue;
using Microsoft.Extensions.Logging;
using Moq;
using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Lighthouse.Backend.Data;
using Microsoft.EntityFrameworkCore;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.Time.Testing;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Lighthouse.Backend.Tests.Platform.DatabaseManagement
{
    [TestFixture]
    public class DatabaseManagementServiceTest
    {
        private Mock<IDatabaseManagementProvider> providerMock;
        private Mock<IServiceProvider> serviceProviderMock;
        private DatabaseMaintenanceGate gate;
        private DatabaseOperationTracker tracker;
        private ConcurrentDictionary<UpdateKey, UpdateStatus> updateStatuses;
        private DatabaseManagementService subject;
        private Mock<ISeeder> seederMock;
        private Mock<ILogger<DatabaseManagementService>> loggerMock;

        private static readonly DateTimeOffset BackupInstant = new(2026, 7, 27, 23, 30, 0, TimeSpan.Zero);

        [SetUp]
        public void SetUp()
        {
            providerMock = new Mock<IDatabaseManagementProvider>();
            providerMock.Setup(p => p.ProviderName).Returns("sqlite");
            providerMock.Setup(p => p.IsToolingAvailable()).Returns(true);
            providerMock.Setup(p => p.RecycleConnection());
            providerMock.Setup(p => p.StageBackup(It.IsAny<string>())).ReturnsAsync(ABackupWithNoCredentialTables());

            serviceProviderMock = new Mock<IServiceProvider>();
            seederMock = new Mock<ISeeder>();
            seederMock.Setup(s => s.Seed()).Returns(Task.CompletedTask);

            // MigrateAndSeedDatabase creates a scope — wire up IServiceScope + IServiceScopeFactory
            var scopeMock = new Mock<IServiceScope>();
            var scopeFactoryMock = new Mock<IServiceScopeFactory>();
            scopeMock.Setup(s => s.ServiceProvider).Returns(serviceProviderMock.Object);
            scopeFactoryMock.Setup(f => f.CreateScope()).Returns(scopeMock.Object);
            serviceProviderMock
                .Setup(sp => sp.GetService(typeof(IServiceScopeFactory)))
                .Returns(scopeFactoryMock.Object);


            var optionsBuilder = new DbContextOptionsBuilder<LighthouseAppContext>();
            optionsBuilder.UseSqlite("Data Source=lighthouse.db", options =>
            {
                options.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery);
                options.MigrationsAssembly("Lighthouse.Migrations.Sqlite");
            });

            serviceProviderMock
                .Setup(sp => sp.GetService(typeof(LighthouseAppContext)))
                .Returns(new LighthouseAppContext(
                    optionsBuilder.Options, Mock.Of<ICryptoService>(), Mock.Of<ILogger<LighthouseAppContext>>()));

            serviceProviderMock
                .Setup(sp => sp.GetService(typeof(ILogger<Program>)))
                .Returns(Mock.Of<ILogger<Program>>());

            serviceProviderMock
                .Setup(sp => sp.GetService(typeof(IEnumerable<ISeeder>)))
                .Returns(new[] { seederMock.Object });

            updateStatuses = new ConcurrentDictionary<UpdateKey, UpdateStatus>();
            gate = new DatabaseMaintenanceGate(new InProcessUpdateStatusStore(updateStatuses, Clocks.SystemUtc));
            tracker = new DatabaseOperationTracker();

            loggerMock = new Mock<ILogger<DatabaseManagementService>>();
            subject = new DatabaseManagementService(
                providerMock.Object,
                gate,
                tracker,
                loggerMock.Object,
                serviceProviderMock.Object,
                new FakeTimeProvider(BackupInstant),
                new EncryptionKeyRingHolder(new EncryptionKeyRing(new EncryptionKey("key-test", RandomNumberGenerator.GetBytes(EncryptionKey.MaterialLength)))));
        }

        // An empty in-memory database holds none of the credential tables, so the credential check cannot tell
        // and lets every restore in this class go ahead, as it did before the check existed.
        private static IStagedBackup ABackupWithNoCredentialTables()
        {
            var staged = new Mock<IStagedBackup>();
            staged.Setup(s => s.OpenConnection()).Returns(() => new Microsoft.Data.Sqlite.SqliteConnection("Data Source=:memory:"));
            staged.Setup(s => s.DisposeAsync()).Returns(ValueTask.CompletedTask);
            return staged.Object;
        }

        [Test]
        public void GetCapabilityStatus_ReturnsProviderName()
        {
            var status = subject.GetCapabilityStatus();

            Assert.That(status.Provider, Is.EqualTo("sqlite"));
        }

        [Test]
        public void GetCapabilityStatus_NoActiveWork_IsNotBlocked()
        {
            var status = subject.GetCapabilityStatus();

            Assert.That(status.IsOperationBlocked, Is.False);
        }

        [Test]
        public void GetCapabilityStatus_BackgroundWorkActive_IsBlocked()
        {
            var key = new UpdateKey(UpdateType.Team, 1);
            updateStatuses[key] = new UpdateStatus { UpdateType = UpdateType.Team, Id = 1, Status = UpdateProgress.InProgress };

            var status = subject.GetCapabilityStatus();

            Assert.That(status.IsOperationBlocked, Is.True);
        }

        [Test]
        public void GetCapabilityStatus_ToolingAvailable_ReportsAvailable()
        {
            var status = subject.GetCapabilityStatus();

            Assert.That(status.IsToolingAvailable, Is.True);
        }

        [Test]
        public void GetCapabilityStatus_ToolingNotAvailable_ReportsNotAvailable()
        {
            providerMock.Setup(p => p.IsToolingAvailable()).Returns(false);
            providerMock.Setup(p => p.GetToolingGuidanceMessage()).Returns("Install pg_dump");
            providerMock.Setup(p => p.GetToolingGuidanceUrl()).Returns("https://docs.example.com/install");

            var status = subject.GetCapabilityStatus();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(status.IsToolingAvailable, Is.False);
                Assert.That(status.ToolingGuidanceMessage, Is.EqualTo("Install pg_dump"));
                Assert.That(status.ToolingGuidanceUrl, Is.EqualTo("https://docs.example.com/install"));
            }
        }

        [Test]
        public async Task CreateBackup_NoActiveWork_ReturnsCompletedStatus()
        {
            providerMock.Setup(p => p.CreateBackup(It.IsAny<string>())).ReturnsAsync("backup.db");

            var status = await subject.CreateBackup("password123");

            Assert.That(status.State, Is.EqualTo(DatabaseOperationState.Completed));
        }

        [Test]
        public async Task CreateBackup_NoActiveWork_SetsOperationTypeToBackup()
        {
            providerMock.Setup(p => p.CreateBackup(It.IsAny<string>())).ReturnsAsync("backup.db");

            var status = await subject.CreateBackup("password123");

            Assert.That(status.OperationType, Is.EqualTo(DatabaseOperationType.Backup));
        }

        [Test]
        public async Task CreateBackup_BackgroundWorkActive_ReturnsFailedWithBlockedReason()
        {
            var key = new UpdateKey(UpdateType.Team, 1);
            updateStatuses[key] = new UpdateStatus { UpdateType = UpdateType.Team, Id = 1, Status = UpdateProgress.InProgress };

            var status = await subject.CreateBackup("password123");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(status.State, Is.EqualTo(DatabaseOperationState.Failed));
                Assert.That(status.FailureReason, Is.Not.Null.And.Not.Empty);
            }
        }

        [Test]
        public async Task RestoreBackup_AnotherOperationHoldsTheGate_ReturnsFailedWithBlockedReasonAndLeavesTheDatabaseAlone()
        {
            var held = gate.TryAcquire(DatabaseOperationType.Backup, "another-operation");
            Assert.That(held.Acquired, Is.True);

            using var backupFile = new MemoryStream([1, 2, 3]);
            var status = await subject.RestoreBackup(backupFile, "password123", UnreadableCredentials.Remove);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(status.OperationType, Is.EqualTo(DatabaseOperationType.Restore));
                Assert.That(status.State, Is.EqualTo(DatabaseOperationState.Failed));
                Assert.That(status.FailureReason, Is.EqualTo(gate.BlockedReason));
                Assert.That(gate.IsBlocked, Is.True);
            }

            providerMock.Verify(p => p.StageBackup(It.IsAny<string>()), Times.Never);
            providerMock.Verify(p => p.RestoreBackup(It.IsAny<string>()), Times.Never);
        }

        [Test]
        public async Task CreateBackup_ProviderThrows_ReturnsFailedStatus()
        {
            providerMock.Setup(p => p.CreateBackup(It.IsAny<string>())).ThrowsAsync(new InvalidOperationException("Disk full"));

            var status = await subject.CreateBackup("password123");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(status.State, Is.EqualTo(DatabaseOperationState.Failed));
                Assert.That(status.FailureReason, Does.Contain("Disk full"));
            }
        }

        [Test]
        public async Task CreateBackup_ReleasesGateAfterCompletion()
        {
            providerMock.Setup(p => p.CreateBackup(It.IsAny<string>())).ReturnsAsync("backup.db");

            await subject.CreateBackup("password123");

            Assert.That(gate.IsBlocked, Is.False);
        }

        [Test]
        public async Task CreateBackup_ReleasesGateAfterFailure()
        {
            providerMock.Setup(p => p.CreateBackup(It.IsAny<string>())).ThrowsAsync(new Exception("fail"));

            await subject.CreateBackup("password123");

            Assert.That(gate.IsBlocked, Is.False);
        }

        [Test]
        public async Task CreateBackup_Success_DoesNotRecycleConnection()
        {
            providerMock.Setup(p => p.CreateBackup(It.IsAny<string>())).ReturnsAsync("backup.db");

            await subject.CreateBackup("password123");

            providerMock.Verify(p => p.RecycleConnection(), Times.Never);
        }

        [Test]
        public async Task RestoreBackup_NoActiveWork_SetsOperationTypeToRestore()
        {
            providerMock.Setup(p => p.RestoreBackup(It.IsAny<string>())).Returns(Task.CompletedTask);

            using var stream = EncryptedBackupStream.Create("password123");
            var status = await subject.RestoreBackup(stream, "password123");

            Assert.That(status.OperationType, Is.EqualTo(DatabaseOperationType.Restore));
        }

        [Test]
        public async Task RestoreBackup_Success_SetsCompletedState()
        {
            providerMock.Setup(p => p.RestoreBackup(It.IsAny<string>())).Returns(Task.CompletedTask);

            using var stream = EncryptedBackupStream.Create("password123");
            var status = await subject.RestoreBackup(stream, "password123");

            Assert.That(status.State, Is.EqualTo(DatabaseOperationState.Completed));
        }

        [Test]
        public async Task RestoreBackup_Success_RecyclesConnectionBeforeMigrating()
        {
            providerMock.Setup(p => p.RestoreBackup(It.IsAny<string>())).Returns(Task.CompletedTask);

            using var stream = EncryptedBackupStream.Create("password123");
            await subject.RestoreBackup(stream, "password123");

            providerMock.Verify(p => p.RecycleConnection(), Times.Once);
        }

        [Test]
        public async Task RestoreBackup_BackgroundWorkActive_ReturnsFailedStatus()
        {
            var key = new UpdateKey(UpdateType.Team, 1);
            updateStatuses[key] = new UpdateStatus { UpdateType = UpdateType.Team, Id = 1, Status = UpdateProgress.InProgress };

            using var stream = new MemoryStream([1, 2, 3]);
            var status = await subject.RestoreBackup(stream, "password123");

            Assert.That(status.State, Is.EqualTo(DatabaseOperationState.Failed));
        }

        [Test]
        public async Task RestoreBackup_ReleasesGateAfterCompletion()
        {
            providerMock.Setup(p => p.RestoreBackup(It.IsAny<string>())).Returns(Task.CompletedTask);

            using var stream = EncryptedBackupStream.Create("password123");
            await subject.RestoreBackup(stream, "password123");

            Assert.That(gate.IsBlocked, Is.False);
        }

        [Test]
        public async Task RestoreBackup_ReleasesGateAfterFailure()
        {
            providerMock.Setup(p => p.RestoreBackup(It.IsAny<string>())).ThrowsAsync(new Exception("fail"));

            using var stream = EncryptedBackupStream.Create("password123");
            await subject.RestoreBackup(stream, "password123");

            Assert.That(gate.IsBlocked, Is.False);
        }

        [Test]
        public async Task RestoreBackup_Failure_DoesNotRecycleConnection()
        {
            providerMock.Setup(p => p.RestoreBackup(It.IsAny<string>())).ThrowsAsync(new Exception("fail"));

            using var stream = EncryptedBackupStream.Create("password123");
            await subject.RestoreBackup(stream, "password123");

            providerMock.Verify(p => p.RecycleConnection(), Times.Never);
        }

        [Test]
        public async Task ClearDatabase_NoActiveWork_SetsOperationTypeToClear()
        {
            providerMock.Setup(p => p.ClearDatabase()).Returns(Task.CompletedTask);

            var status = await subject.ClearDatabase();

            Assert.That(status.OperationType, Is.EqualTo(DatabaseOperationType.Clear));
        }

        [Test]
        public async Task ClearDatabase_Success_SetsCompletedState()
        {
            providerMock.Setup(p => p.ClearDatabase()).Returns(Task.CompletedTask);

            var status = await subject.ClearDatabase();

            Assert.That(status.State, Is.EqualTo(DatabaseOperationState.Completed));
        }

        [Test]
        public async Task ClearDatabase_Success_RecyclesConnectionBeforeMigrating()
        {
            providerMock.Setup(p => p.ClearDatabase()).Returns(Task.CompletedTask);

            await subject.ClearDatabase();

            providerMock.Verify(p => p.RecycleConnection(), Times.Once);
        }

        [Test]
        public async Task ClearDatabase_BackgroundWorkActive_ReturnsFailedStatus()
        {
            var key = new UpdateKey(UpdateType.Team, 1);
            updateStatuses[key] = new UpdateStatus { UpdateType = UpdateType.Team, Id = 1, Status = UpdateProgress.InProgress };

            var status = await subject.ClearDatabase();

            Assert.That(status.State, Is.EqualTo(DatabaseOperationState.Failed));
        }

        [Test]
        public async Task ClearDatabase_ReleasesGateAfterCompletion()
        {
            providerMock.Setup(p => p.ClearDatabase()).Returns(Task.CompletedTask);

            await subject.ClearDatabase();

            Assert.That(gate.IsBlocked, Is.False);
        }

        [Test]
        public async Task ClearDatabase_ReleasesGateAfterFailure()
        {
            providerMock.Setup(p => p.ClearDatabase()).ThrowsAsync(new Exception("fail"));

            await subject.ClearDatabase();

            Assert.That(gate.IsBlocked, Is.False);
        }

        [Test]
        public async Task ClearDatabase_Failure_DoesNotRecycleConnection()
        {
            providerMock.Setup(p => p.ClearDatabase()).ThrowsAsync(new Exception("fail"));

            await subject.ClearDatabase();

            providerMock.Verify(p => p.RecycleConnection(), Times.Never);
        }

        [Test]
        public void GetOperationStatus_ExistingOperation_ReturnsStatus()
        {
            providerMock.Setup(p => p.CreateBackup(It.IsAny<string>())).ReturnsAsync("backup.db");
            var createResult = subject.CreateBackup("password123").GetAwaiter().GetResult();

            var status = subject.GetOperationStatus(createResult.OperationId);

            Assert.That(status, Is.Not.Null);
        }

        [Test]
        public void GetOperationStatus_NonExistent_ReturnsNull()
        {
            var status = subject.GetOperationStatus("nonexistent");

            Assert.That(status, Is.Null);
        }

        private const string Password = "password123";

        private const string WrongPasswordReason = "Failed to decrypt the backup file. The password may be incorrect or the file may be corrupted.";

        private static readonly string[] EveryBackedUpFile = ["lighthouse.db", "nested/wal.log", "manifest.json"];

        private static readonly string[] ManifestKeysWithoutServerVersion = ["provider", "createdAt", "appVersion"];

        private const string NotABackupReason = "Failed to extract the backup archive. The file may be corrupted or not a valid backup.";

        [Test]
        public async Task CreateBackup_ThenRestoringIt_HandsTheProviderBackExactlyWhatItBackedUp()
        {
            providerMock.Setup(p => p.GetServerVersion()).Returns("16.2");

            var restored = await BackUpAndRestore();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(restored.Restore.State, Is.EqualTo(DatabaseOperationState.Completed));
                Assert.That(restored.Files.Keys, Is.EquivalentTo(EveryBackedUpFile));
                Assert.That(restored.Files["lighthouse.db"], Is.EqualTo("database bytes"));
                Assert.That(restored.Files["nested/wal.log"], Is.EqualTo("write-ahead log"));
            }
        }

        [Test]
        public async Task CreateBackup_WritesAManifestNamingTheProviderTheInstantTheVersionAndTheServer()
        {
            providerMock.Setup(p => p.GetServerVersion()).Returns("16.2");

            var restored = await BackUpAndRestore();
            var manifest = JsonSerializer.Deserialize<Dictionary<string, string>>(restored.Files["manifest.json"])!;

            Assert.That(manifest, Is.EquivalentTo(new Dictionary<string, string>
            {
                ["provider"] = "sqlite",
                ["createdAt"] = BackupInstant.UtcDateTime.ToString("O"),
                ["appVersion"] = typeof(DatabaseManagementService).Assembly.GetName().Version!.ToString(),
                ["serverVersion"] = "16.2",
            }));
        }

        [Test]
        public async Task CreateBackup_ProviderWithoutAServerVersion_LeavesItOutOfTheManifest()
        {
            providerMock.Setup(p => p.GetServerVersion()).Returns((string?)null);

            var restored = await BackUpAndRestore();
            var manifest = JsonSerializer.Deserialize<Dictionary<string, string?>>(restored.Files["manifest.json"])!;

            Assert.That(manifest.Keys, Is.EquivalentTo(ManifestKeysWithoutServerVersion));
        }

        [Test]
        public async Task BackupAndRestore_LeaveNoWorkingFilesBehind()
        {
            var restored = await BackUpAndRestore();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Directory.Exists(restored.BackupWorkingDirectory), Is.False, "folder with the copied database and the plain zip");
                Assert.That(Directory.Exists(restored.RestoreWorkingDirectory), Is.False, "folder with the opened zip and the unpacked files");
            }
        }

        [Test]
        public async Task CreateBackup_ProviderFailsAfterWritingItsFile_LeavesNoWorkingFolder()
        {
            var contentFolder = GivenAProviderThatWritesItsFileAndThen(_ => throw new InvalidOperationException("Disk full"));

            await subject.CreateBackup(Password);

            Assert.That(Directory.Exists(Path.GetDirectoryName(contentFolder())), Is.False,
                "The copy of the database stayed behind in plain form. Delete the working folder on every path, also when the backup fails.");
        }

        [Test]
        public async Task CreateBackup_WorkingFolderCannotBeDeleted_KeepsTheReasonOfTheFailureAndLogsAWarning()
        {
            GivenAProviderThatWritesItsFileAndThen(folder =>
            {
                Directory.Delete(Path.GetDirectoryName(folder)!, recursive: true);
                throw new InvalidOperationException("Disk full");
            });

            var status = await subject.CreateBackup(Password);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(status.FailureReason, Is.EqualTo("Disk full"));
                loggerMock.Verify(logger => logger.Log(
                    LogLevel.Warning,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((message, _) => message.ToString()!.Contains("Could not delete the working folder")),
                    It.IsAny<DirectoryNotFoundException>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Once);
            }
        }

        [Test]
        [Platform(Exclude = "Win", Reason = "Windows has no such file modes; there the temp folder itself belongs to the account.")]
        public async Task CreateBackup_KeepsTheCopiedDatabaseWhereOnlyTheAccountOfTheServerCanReadIt()
        {
            UnixFileMode? mode = null;
            GivenAProviderThatWritesItsFileAndThen(folder =>
            {
                if (!OperatingSystem.IsWindows())
                {
                    mode = File.GetUnixFileMode(Path.GetDirectoryName(folder)!);
                }
            });

            await subject.CreateBackup(Password);

            Assert.That(mode, Is.EqualTo(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute));
        }

        [Test]
        public async Task BackupAndRestore_ReportThemselvesAsExecutingWhileTheProviderWorks()
        {
            var restored = await BackUpAndRestore();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(restored.StateWhileBackingUp, Is.EqualTo(DatabaseOperationState.Executing));
                Assert.That(restored.StateWhileRestoring, Is.EqualTo(DatabaseOperationState.Executing));
            }
        }

        [Test]
        public async Task ClearDatabase_ReportsItselfAsExecutingWhileTheProviderWorks()
        {
            DatabaseOperationState? stateWhileClearing = null;
            providerMock.Setup(p => p.ClearDatabase())
                .Callback(() => stateWhileClearing = subject.GetCapabilityStatus().ActiveOperation?.State)
                .Returns(Task.CompletedTask);

            await subject.ClearDatabase();

            Assert.That(stateWhileClearing, Is.EqualTo(DatabaseOperationState.Executing));
        }

        [Test]
        public async Task ClearDatabase_Success_SeedsTheFreshDatabase()
        {
            providerMock.Setup(p => p.ClearDatabase()).Returns(Task.CompletedTask);

            await subject.ClearDatabase();

            seederMock.Verify(s => s.Seed(), Times.Once);
        }

        [Test]
        public async Task RestoreBackup_ProviderThrows_ReportsTheFailureAndItsReason()
        {
            providerMock.Setup(p => p.RestoreBackup(It.IsAny<string>())).ThrowsAsync(new InvalidOperationException("Disk full"));

            using var stream = EncryptedBackupStream.Create(Password);
            var status = await subject.RestoreBackup(stream, Password);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(status.State, Is.EqualTo(DatabaseOperationState.Failed));
                Assert.That(status.FailureReason, Is.EqualTo("Disk full"));
            }
        }

        [Test]
        public async Task ClearDatabase_ProviderThrows_ReportsTheFailureAndItsReason()
        {
            providerMock.Setup(p => p.ClearDatabase()).ThrowsAsync(new InvalidOperationException("Disk full"));

            var status = await subject.ClearDatabase();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(status.State, Is.EqualTo(DatabaseOperationState.Failed));
                Assert.That(status.FailureReason, Is.EqualTo("Disk full"));
            }
        }

        [Test]
        public async Task RestoreBackup_WrongPassword_FailsWithoutTouchingTheDatabase()
        {
            using var stream = EncryptedBackupStream.Create(Password);

            var status = await subject.RestoreBackup(stream, "not the password");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(status.State, Is.EqualTo(DatabaseOperationState.Failed));
                // A wrong key usually breaks the padding, but now and then the padding survives and the zip is what fails.
                Assert.That(status.FailureReason, Is.AnyOf(WrongPasswordReason, NotABackupReason));
                providerMock.Verify(p => p.RestoreBackup(It.IsAny<string>()), Times.Never);
            }
        }

        [Test]
        public async Task RestoreBackup_EncryptedFileThatIsNotAZip_FailsAsNotAValidBackup()
        {
            using var stream = new MemoryStream(Encrypt(Encoding.UTF8.GetBytes("this is not a zip archive at all"), Password));

            var status = await subject.RestoreBackup(stream, Password);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(status.State, Is.EqualTo(DatabaseOperationState.Failed));
                Assert.That(status.FailureReason, Is.EqualTo(NotABackupReason));
                providerMock.Verify(p => p.RestoreBackup(It.IsAny<string>()), Times.Never);
            }
        }

        [Test]
        public async Task RestoreBackup_FileTooShortToCarryTheEncryptionHeader_FailsSayingSo()
        {
            using var stream = new MemoryStream([1, 2, 3]);

            var status = await subject.RestoreBackup(stream, Password);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(status.State, Is.EqualTo(DatabaseOperationState.Failed));
                Assert.That(status.FailureReason, Is.EqualTo("Invalid backup file: too short to contain encryption header."));
            }
        }

        [Test]
        public async Task RestoreBackup_ArchiveWithAnEntryEscapingTheTargetDirectory_IsRefused()
        {
            using var stream = new MemoryStream(Encrypt(ZipWithEntry("../escaped.txt"), Password));

            var status = await subject.RestoreBackup(stream, Password);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(status.State, Is.EqualTo(DatabaseOperationState.Failed));
                Assert.That(status.FailureReason, Is.EqualTo("Zip Slip detected: ../escaped.txt"));
                providerMock.Verify(p => p.RestoreBackup(It.IsAny<string>()), Times.Never);
            }
        }

        [Test]
        public void GetBackupArtifact_UnknownOperation_IsNotFound()
        {
            var thrown = Assert.Throws<FileNotFoundException>(() => subject.GetBackupArtifact("no-such-op"));

            Assert.That(thrown.Message, Is.EqualTo("Backup artifact for operation no-such-op not found."));
        }

        [Test]
        public async Task GetBackupArtifact_ArtifactGoneFromDisk_IsNotFound()
        {
            providerMock.Setup(p => p.CreateBackup(It.IsAny<string>())).ReturnsAsync("backup.db");
            var backup = await subject.CreateBackup(Password);
            string artifactPath;
            using (var artifact = (FileStream)subject.GetBackupArtifact(backup.OperationId))
            {
                artifactPath = artifact.Name;
            }

            File.Delete(artifactPath);

            var thrown = Assert.Throws<FileNotFoundException>(() => subject.GetBackupArtifact(backup.OperationId));
            Assert.That(thrown.Message, Is.EqualTo($"Backup artifact for operation {backup.OperationId} not found."));
        }

        [Test]
        public async Task CreateBackup_KeepsThePlainZipInTheWorkingFolder()
        {
            var contentFolder = GivenAProviderThatWritesItsFileAndThen(_ => { });
            var zipsSeen = new List<string>();
            loggerMock.Setup(logger => logger.Log(
                    It.IsAny<LogLevel>(),
                    It.IsAny<EventId>(),
                    It.IsAny<It.IsAnyType>(),
                    It.IsAny<Exception?>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()))
                .Callback(() => zipsSeen.AddRange(ZipsBeside(contentFolder())));

            await subject.CreateBackup(Password);

            Assert.That(zipsSeen, Is.Not.Empty,
                "The zip that is not encrypted yet was not in the working folder. Anywhere else other accounts can read it, and it stays behind when the backup fails.");
        }

        [Test]
        public async Task RestoreBackup_KeepsTheOpenedZipInTheWorkingFolder()
        {
            using var upload = new UploadThatWatchesForAZip(ReferenceBackupFile.Write(ZipWithEntry("lighthouse.db"), Password));

            var status = await subject.RestoreBackup(upload, Password);

            Assert.That(status.State, Is.EqualTo(DatabaseOperationState.Completed), status.FailureReason);
            Assert.That(async () => await upload.ZipCreatedInTheWorkingFolder.WaitAsync(TimeSpan.FromSeconds(10)), Throws.Nothing,
                "The decrypted zip was not made in the working folder. Anywhere else other accounts can read it, and it stays behind when the restore fails.");
        }

        private static string[] ZipsBeside(string contentFolder)
        {
            var workingFolder = Path.GetDirectoryName(contentFolder);

            return Directory.Exists(workingFolder) ? Directory.GetFiles(workingFolder, "*.zip") : [];
        }

        // The product deletes the opened zip before it calls anybody, so only watching the folder shows that it was there.
        // The folder's name is known from the file the upload is copied into.
        private sealed class UploadThatWatchesForAZip(byte[] file) : MemoryStream(file)
        {
            private readonly TaskCompletionSource zipCreated = new(TaskCreationOptions.RunContinuationsAsynchronously);

            private FileSystemWatcher? watcher;

            public Task ZipCreatedInTheWorkingFolder => zipCreated.Task;

            public override Task CopyToAsync(Stream destination, int bufferSize, CancellationToken cancellationToken)
            {
                watcher = new FileSystemWatcher(Path.GetDirectoryName(((FileStream)destination).Name)!, "*.zip");
                watcher.Created += (_, _) => zipCreated.TrySetResult();
                watcher.EnableRaisingEvents = true;

                return base.CopyToAsync(destination, bufferSize, cancellationToken);
            }

            protected override void Dispose(bool disposing)
            {
                watcher?.Dispose();
                base.Dispose(disposing);
            }
        }

        private Func<string> GivenAProviderThatWritesItsFileAndThen(Action<string> next)
        {
            var contentFolder = string.Empty;
            providerMock.Setup(p => p.CreateBackup(It.IsAny<string>()))
                .Returns<string>(async folder =>
                {
                    contentFolder = folder;
                    await File.WriteAllTextAsync(Path.Combine(folder, "lighthouse.db"), "database bytes");
                    next(folder);
                    return "lighthouse.db";
                });

            return () => contentFolder;
        }

        private sealed record RoundTrip(
            DatabaseOperationStatus Restore,
            Dictionary<string, string> Files,
            string BackupWorkingDirectory,
            string RestoreWorkingDirectory,
            DatabaseOperationState? StateWhileBackingUp,
            DatabaseOperationState? StateWhileRestoring);

        private async Task<RoundTrip> BackUpAndRestore()
        {
            var backupDirectory = string.Empty;
            DatabaseOperationState? stateWhileBackingUp = null;
            providerMock.Setup(p => p.CreateBackup(It.IsAny<string>()))
                .Returns<string>(async directory =>
                {
                    backupDirectory = Path.GetDirectoryName(directory)!;
                    stateWhileBackingUp = subject.GetCapabilityStatus().ActiveOperation?.State;
                    await File.WriteAllTextAsync(Path.Combine(directory, "lighthouse.db"), "database bytes");
                    Directory.CreateDirectory(Path.Combine(directory, "nested"));
                    await File.WriteAllTextAsync(Path.Combine(directory, "nested", "wal.log"), "write-ahead log");
                    Directory.CreateDirectory(Path.Combine(directory, "empty"));
                    return "lighthouse.db";
                });

            var files = new Dictionary<string, string>();
            var restoreDirectory = string.Empty;
            DatabaseOperationState? stateWhileRestoring = null;
            providerMock.Setup(p => p.RestoreBackup(It.IsAny<string>()))
                .Returns<string>(async directory =>
                {
                    restoreDirectory = Path.GetDirectoryName(directory)!;
                    stateWhileRestoring = subject.GetCapabilityStatus().ActiveOperation?.State;
                    foreach (var file in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories))
                    {
                        var relative = Path.GetRelativePath(directory, file).Replace(Path.DirectorySeparatorChar, '/');
                        files[relative] = await File.ReadAllTextAsync(file);
                    }
                });

            var backup = await subject.CreateBackup(Password);
            Assert.That(backup.State, Is.EqualTo(DatabaseOperationState.Completed), backup.FailureReason);

            using var copy = new MemoryStream();
            await using (var artifact = subject.GetBackupArtifact(backup.OperationId))
            {
                await artifact.CopyToAsync(copy);
            }

            copy.Position = 0;
            var restore = await subject.RestoreBackup(copy, Password);

            return new RoundTrip(restore, files, backupDirectory, restoreDirectory, stateWhileBackingUp, stateWhileRestoring);
        }

        private static byte[] ZipWithEntry(string entryName)
        {
            using var buffer = new MemoryStream();
            using (var archive = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
            {
                var entry = archive.CreateEntry(entryName);
                using var writer = new StreamWriter(entry.Open());
                writer.Write("payload");
            }

            return buffer.ToArray();
        }

        private static byte[] Encrypt(byte[] content, string password)
        {
            var key = Rfc2898DeriveBytes.Pbkdf2(password, Encoding.UTF8.GetBytes("LighthouseDbBackup"), 100_000, HashAlgorithmName.SHA256, 32);
            using var aes = Aes.Create();
            aes.Key = key;

            using var output = new MemoryStream();
            output.Write(aes.IV);
            using (var crypto = new CryptoStream(output, aes.CreateEncryptor(), CryptoStreamMode.Write, leaveOpen: true))
            {
                crypto.Write(content);
            }

            return output.ToArray();
        }
    }
}
