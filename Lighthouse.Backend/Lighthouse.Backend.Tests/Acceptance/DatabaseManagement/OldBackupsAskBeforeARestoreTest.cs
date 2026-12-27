using System.IO.Compression;
using System.Text;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Encryption;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup;
using Lighthouse.Backend.Platform.DatabaseManagement;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace Lighthouse.Backend.Tests.Acceptance.DatabaseManagement
{
    /// <summary>
    /// A backup made by an older version of Lighthouse cannot show whether it was changed. Restoring one stops first and
    /// says so, and goes ahead only when the administrator chooses to restore it anyway. That choice answers nothing else:
    /// credentials nobody here can read are still asked about, and a new backup is checked as always. A file that is not
    /// an old backup never brings up the question.
    /// The files are made once for the class and only read; every scenario restores into a database of its own.
    /// </summary>
    [TestFixture]
    public class OldBackupsAskBeforeARestoreTest
    {
        private const string BackupPassword = "made-by-an-older-version";

        private const string AnotherPassword = "not-the-password-of-the-backup";

        private const string PeriodInTheBackup = "Company holiday";

        private const string PeriodAddedAfterTheBackup = "Summer party";

        private const string ConnectionInTheBackup = "Contoso Board";

        private const string ReasonTheBackupCannotBeVerified =
            "It was made by an older version of Lighthouse, which did not protect backups against changes. Nothing has been changed yet.";

        private const string ReasonNoCredentialCanBeRead =
            "None of the stored credentials in this backup can be read with this installation's encryption key. Nothing has been changed.";

        private const string ReasonTheBackupWasChanged = "This backup was changed or is damaged. Nothing has been changed.";

        private const string ReasonTheFileCannotBeDecrypted =
            "Failed to decrypt the backup file. The password may be incorrect or the file may be corrupted.";

        private const string ReasonTheFileIsNoValidBackup =
            "Failed to extract the backup archive. The file may be corrupted or not a valid backup.";

        private const int MarkerLength = 16;

        private const int SeedOfTheAlterations = 42;

        private const int NumberOfCuts = 70;

        private static readonly EncryptionKey KeyOfTheInstallationThatMadeTheBackup =
            new("key-backup-origin", Convert.FromBase64String("jcZatOnLrOP2HUMH4s43VB5Ci7uiCipa3odpR0edbKg="));

        private static readonly EncryptionKey AnotherKey =
            new("key-this-installation", Convert.FromBase64String("2gMy+eBfMpbvIUlN9fyFHwpBNlNBpw+SVuAOmMVXsaE="));

        private byte[] oldBackup = null!;

        private byte[] newBackup = null!;

        private List<string> rowsInTheBackup = null!;

        private EncryptionKeyRingHolder keyInUse = null!;

        private ServicePortHarness harness = null!;

        private WritesSeen writesDuringTheRestore = null!;

        private DatabaseOperationStatus outcome = null!;

        [Flags]
        public enum Confirmations
        {
            None = 0,
            RestoreAnyway = 1,
            RestoreWithoutCredentials = 2,
        }

        public enum ChangeToTheStart
        {
            FirstByteChanged,
            MarkerRemoved,
            WholeHeaderRemoved,
        }

        [OneTimeSetUp]
        public async Task GivenAnOldAndANewBackupOfOneDatabaseWithACredential()
        {
            using var origin = ADatabaseOfItsOwn(new EncryptionKeyRingHolder(new EncryptionKeyRing(KeyOfTheInstallationThatMadeTheBackup)));
            await StoreABlackoutPeriod(origin, PeriodInTheBackup);
            await StoreAConnectionWithACredential(origin);

            var archive = Zip(await File.ReadAllBytesAsync(origin.DatabasePath));
            oldBackup = OldBackupFileWriter.Write(archive, BackupPassword);
            newBackup = ReferenceBackupFile.Write(archive, BackupPassword);
            rowsInTheBackup = RowsIn(origin.DatabasePath);
        }

        [SetUp]
        public async Task GivenALiveDatabaseWithDataTheBackupsDoNotHold()
        {
            keyInUse = new EncryptionKeyRingHolder(new EncryptionKeyRing(KeyOfTheInstallationThatMadeTheBackup));
            harness = ADatabaseOfItsOwn(keyInUse);
            await StoreABlackoutPeriod(harness, PeriodAddedAfterTheBackup);
        }

        [TearDown]
        public void RemoveTheScenariosDatabase()
        {
            harness.Dispose();
        }

        [Test]
        public async Task An_old_backup_is_not_restored_before_the_administrator_was_told_that_it_cannot_be_verified()
        {
            await WhenTheAdministratorRestores(oldBackup, BackupPassword, Confirmations.None);

            ThenTheRestoreStops("BackupNotVerifiable", ReasonTheBackupCannotBeVerified);
            ThenNothingInTheDatabaseChanged();
        }

        [Test]
        public async Task An_old_backup_brings_back_its_data_when_the_administrator_restores_it_anyway()
        {
            await WhenTheAdministratorRestores(oldBackup, BackupPassword, Confirmations.RestoreAnyway);

            ThenTheRestoreBringsBackEverythingInTheBackup();
        }

        [Test]
        public async Task The_question_about_an_old_backup_comes_before_the_one_about_its_unreadable_credentials()
        {
            GivenThisInstallationCannotReadTheCredentialsOfTheBackup();

            await WhenTheAdministratorRestores(oldBackup, BackupPassword, Confirmations.None);

            ThenTheRestoreStops("BackupNotVerifiable", ReasonTheBackupCannotBeVerified);
            ThenNothingInTheDatabaseChanged();
        }

        [Test]
        public async Task Restoring_an_old_backup_anyway_still_asks_about_credentials_that_cannot_be_read_here()
        {
            GivenThisInstallationCannotReadTheCredentialsOfTheBackup();

            await WhenTheAdministratorRestores(oldBackup, BackupPassword, Confirmations.RestoreAnyway);

            ThenTheRestoreStops("CredentialsUnreadable", ReasonNoCredentialCanBeRead);
            ThenNothingInTheDatabaseChanged();
        }

        [Test]
        public async Task An_old_backup_is_restored_without_its_unreadable_credentials_once_both_questions_are_confirmed()
        {
            GivenThisInstallationCannotReadTheCredentialsOfTheBackup();

            await WhenTheAdministratorRestores(
                oldBackup, BackupPassword, Confirmations.RestoreAnyway | Confirmations.RestoreWithoutCredentials);

            ThenTheRestoreBringsBackEverythingButTheCredentials();
        }

        [Test]
        public async Task Agreeing_to_lose_unreadable_credentials_does_not_confirm_that_an_old_backup_cannot_be_verified()
        {
            GivenThisInstallationCannotReadTheCredentialsOfTheBackup();

            await WhenTheAdministratorRestores(oldBackup, BackupPassword, Confirmations.RestoreWithoutCredentials);

            ThenTheRestoreStops("BackupNotVerifiable", ReasonTheBackupCannotBeVerified);
            ThenNothingInTheDatabaseChanged();
        }

        [Test]
        public async Task A_file_with_the_right_password_that_holds_no_backup_is_refused_without_a_question()
        {
            var file = OldBackupFileWriter.Write(Encoding.UTF8.GetBytes("Minutes of the last meeting"), BackupPassword);

            await WhenTheAdministratorRestores(file, BackupPassword, Confirmations.None);

            ThenTheRestoreIsRefusedWithoutAQuestion(ReasonTheFileIsNoValidBackup);
            ThenNothingInTheDatabaseChanged();
        }

        [Test]
        public async Task Restoring_an_old_backup_anyway_does_not_help_with_a_wrong_password()
        {
            await WhenTheAdministratorRestores(oldBackup, AnotherPassword, Confirmations.RestoreAnyway);

            ThenTheRestoreIsRefusedWithoutAQuestion(ReasonTheFileCannotBeDecrypted, ReasonTheFileIsNoValidBackup);
            ThenNothingInTheDatabaseChanged();
        }

        [Test]
        public async Task An_unchanged_new_backup_is_restored_also_when_restore_anyway_was_confirmed()
        {
            await WhenTheAdministratorRestores(newBackup, BackupPassword, Confirmations.RestoreAnyway);

            ThenTheRestoreBringsBackEverythingInTheBackup();
        }

        [Test]
        public async Task A_changed_new_backup_is_refused_also_when_restore_anyway_was_confirmed()
        {
            var changedBackup = WithByteChangedAt(newBackup, ReferenceBackupFile.HeaderLength, 1);

            await WhenTheAdministratorRestores(changedBackup, BackupPassword, Confirmations.RestoreAnyway);

            ThenTheRestoreStops("BackupChanged", ReasonTheBackupWasChanged);
            ThenNothingInTheDatabaseChanged();
        }

        [TestCase(ChangeToTheStart.FirstByteChanged, Confirmations.RestoreAnyway)]
        [TestCase(ChangeToTheStart.MarkerRemoved, Confirmations.None)]
        [TestCase(ChangeToTheStart.MarkerRemoved, Confirmations.RestoreAnyway)]
        [TestCase(ChangeToTheStart.WholeHeaderRemoved, Confirmations.None)]
        [TestCase(ChangeToTheStart.WholeHeaderRemoved, Confirmations.RestoreAnyway)]
        public async Task A_new_backup_that_lost_its_marker_is_refused_and_never_taken_for_an_old_one(
            ChangeToTheStart change, Confirmations confirmed)
        {
            await WhenTheAdministratorRestores(NewBackupWith(change), BackupPassword, confirmed);

            ThenTheRestoreIsRefusedWithoutAQuestion(ReasonTheFileCannotBeDecrypted, ReasonTheFileIsNoValidBackup);
            ThenNothingInTheDatabaseChanged();
        }

        [Test]
        public async Task However_the_start_of_a_new_backup_is_changed_or_cut_it_is_refused_and_never_taken_for_an_old_one()
        {
            var alterations = AlterationsOfTheStart();

            var answers = await WhenTheAdministratorRestoresEachOf(alterations);

            ThenEachIsRefusedWithoutAQuestion(answers);
            ThenNothingInTheDatabaseChanged();
        }

        private static ServicePortHarness ADatabaseOfItsOwn(EncryptionKeyRingHolder keys)
        {
            ServicePortHarness? created = null;
            created = new ServicePortHarness(services =>
            {
                services.AddSingleton<IEncryptionKeyRingHolder>(keys);
                services.AddSingleton<ICryptoService, CryptoService>();
                services.AddScoped<ISeeder, TerminologySeeder>();
                services.AddSingleton<IUpdateStatusStore>(provider =>
                    new InProcessUpdateStatusStore(new(), provider.GetRequiredService<ILighthouseClock>()));
                services.AddSingleton<DatabaseMaintenanceGate>();
                services.AddSingleton<DatabaseOperationTracker>();
                services.AddSingleton<TimeProvider>(new FakeTimeProvider(TestToday.FrozenNow));
                services.AddSingleton<IDatabaseManagementProvider>(_ => new SqliteDatabaseManagementProvider(
                    Options.Create(new DatabaseConfiguration { Provider = "Sqlite", ConnectionString = $"Data Source={created!.DatabasePath}" }),
                    NullLogger<SqliteDatabaseManagementProvider>.Instance));
                services.AddSingleton<IDatabaseManagementService, DatabaseManagementService>();
            });
            return created;
        }

        private static async Task StoreABlackoutPeriod(ServicePortHarness database, string description)
        {
            using var scope = database.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.BlackoutPeriods.Add(new BlackoutPeriod(new DateOnly(2026, 12, 24), new DateOnly(2026, 12, 26), description));
            await context.SaveChangesAsync();
        }

        private static async Task StoreAConnectionWithACredential(ServicePortHarness database)
        {
            using var scope = database.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = new WorkTrackingSystemConnection { Name = ConnectionInTheBackup, WorkTrackingSystem = WorkTrackingSystems.AzureDevOps };
            connection.Options.Add(new WorkTrackingSystemConnectionOption
            {
                Key = "PersonalAccessToken",
                Value = "not-a-real-token",
                IsSecret = true,
            });
            context.WorkTrackingSystemConnections.Add(connection);
            await context.SaveChangesAsync();
        }

        private static byte[] Zip(byte[] database)
        {
            using var file = new MemoryStream();
            using (var archive = new ZipArchive(file, ZipArchiveMode.Create, leaveOpen: true))
            {
                using var entry = archive.CreateEntry("lighthouse.db").Open();
                entry.Write(database);
            }

            return file.ToArray();
        }

        private void GivenThisInstallationCannotReadTheCredentialsOfTheBackup()
        {
            keyInUse.Replace(new EncryptionKeyRing(AnotherKey));
        }

        private byte[] NewBackupWith(ChangeToTheStart change) => change switch
        {
            ChangeToTheStart.FirstByteChanged => WithByteChangedAt(newBackup, 0, 1),
            ChangeToTheStart.MarkerRemoved => newBackup[MarkerLength..],
            ChangeToTheStart.WholeHeaderRemoved => newBackup[ReferenceBackupFile.HeaderLength..],
            _ => throw new ArgumentOutOfRangeException(nameof(change), change, null),
        };

        // Every byte of the marker after the first, each with both answers, then cuts of different lengths with the two
        // answers in turn. The first byte and the two cuts at a border of the header have scenarios of their own.
        private List<Alteration> AlterationsOfTheStart()
        {
            var random = new Random(SeedOfTheAlterations);
            var alterations = new List<Alteration>();

            for (var position = 1; position < MarkerLength; position++)
            {
                foreach (var confirmed in new[] { Confirmations.None, Confirmations.RestoreAnyway })
                {
                    var difference = (byte)random.Next(1, 256);
                    alterations.Add(new Alteration(
                        $"byte {position} changed by {difference}", WithByteChangedAt(newBackup, position, difference), confirmed));
                }
            }

            var cuts = Enumerable.Range(1, ReferenceBackupFile.HeaderLength - 1).Where(length => length != MarkerLength).ToArray();
            random.Shuffle(cuts);
            alterations.AddRange(cuts.Take(NumberOfCuts).Select((length, index) => new Alteration(
                $"the first {length} bytes cut off",
                newBackup[length..],
                index % 2 == 0 ? Confirmations.None : Confirmations.RestoreAnyway)));

            return alterations;
        }

        private static byte[] WithByteChangedAt(byte[] file, int position, byte difference)
        {
            var changed = file.ToArray();
            changed[position] ^= difference;
            return changed;
        }

        private async Task WhenTheAdministratorRestores(byte[] file, string password, Confirmations confirmed)
        {
            writesDuringTheRestore = await harness.Writes.DuringAsync(async () => outcome = await Restore(file, password, confirmed));
        }

        private async Task<List<Answer>> WhenTheAdministratorRestoresEachOf(List<Alteration> alterations)
        {
            var answers = new List<Answer>();
            writesDuringTheRestore = await harness.Writes.DuringAsync(async () =>
            {
                foreach (var alteration in alterations)
                {
                    answers.Add(new Answer(alteration, await Restore(alteration.File, BackupPassword, alteration.Confirmed)));
                }
            });
            return answers;
        }

        private async Task<DatabaseOperationStatus> Restore(byte[] file, string password, Confirmations confirmed)
        {
            using var scope = harness.NewScope();
            var service = scope.ServiceProvider.GetRequiredService<IDatabaseManagementService>();
            var onUnreadable = confirmed.HasFlag(Confirmations.RestoreWithoutCredentials)
                ? UnreadableCredentials.Remove
                : UnreadableCredentials.StopRestore;
            using var upload = new MemoryStream(file);

            return confirmed.HasFlag(Confirmations.RestoreAnyway)
                ? await RestoreAnyway(service, upload, password, onUnreadable)
                : await service.RestoreBackup(upload, password, onUnreadable);
        }

        // Looked up by name, so a version that has no such choice yet fails here with a sentence and still compiles.
        private static Task<DatabaseOperationStatus> RestoreAnyway(
            IDatabaseManagementService service, Stream upload, string password, UnreadableCredentials onUnreadable)
        {
            var restore = typeof(IDatabaseManagementService).GetMethod(nameof(IDatabaseManagementService.RestoreBackup))!;
            var choice = restore.GetParameters().SingleOrDefault(parameter => parameter.Name == "onUnverifiable")?.ParameterType;
            object? restoreIt = null;
            var canBeConfirmed = choice is { IsEnum: true } && Enum.TryParse(choice, "Restore", out restoreIt);
            Assert.That(canBeConfirmed, Is.True,
                "A restore offers no way to confirm that a backup which cannot be verified is restored anyway. Without it an " +
                "administrator could never restore an old backup knowingly. Let RestoreBackup take that choice as onUnverifiable, " +
                "with the answer Restore.");

            return (Task<DatabaseOperationStatus>)restore.Invoke(service, [upload, password, onUnreadable, restoreIt])!;
        }

        private void ThenTheRestoreStops(string code, string reason)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.State, Is.EqualTo(DatabaseOperationState.Failed),
                    $"The restore ended {outcome.State}, but it must stop before the database is touched and tell the administrator why.");
                Assert.That(outcome.FailureCode?.ToString(), Is.EqualTo(code),
                    "The stopped restore carries another failure code. The page decides on the code alone which question it asks, if any.");
                Assert.That(outcome.FailureReason, Is.EqualTo(reason),
                    "The administrator reads another text than agreed. It must say why the restore stopped and that nothing has been changed.");
            }
        }

        private void ThenTheRestoreIsRefusedWithoutAQuestion(params string[] possibleReasons)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.State, Is.EqualTo(DatabaseOperationState.Failed),
                    $"The restore ended {outcome.State}, but this file is no backup that can be opened with this password.");
                Assert.That(outcome.FailureCode, Is.Null,
                    "The refusal carries a failure code, so the page would offer or claim something about a file nobody could open. Ask " +
                    "about an old backup only after it was decrypted and unpacked.");
                Assert.That(possibleReasons, Does.Contain(outcome.FailureReason),
                    "A file that cannot be opened as an old backup must get the text such files have always got.");
            }
        }

        private static void ThenEachIsRefusedWithoutAQuestion(List<Answer> answers)
        {
            var wronglyAnswered = answers
                .Where(answer => answer.Status.State != DatabaseOperationState.Failed || answer.Status.FailureCode is not null)
                .Select(answer => $"{answer.To.Description}, confirmed {answer.To.Confirmed}: " +
                                  $"{answer.Status.State}, code {answer.Status.FailureCode?.ToString() ?? "none"}");

            Assert.That(wronglyAnswered, Is.Empty,
                $"Some of {answers.Count} new backups with a changed start (seed {SeedOfTheAlterations}) were restored or got a failure code. " +
                "Such a file no longer shows what it is: refuse it like any unknown file and never offer to restore it anyway.");
        }

        private void ThenNothingInTheDatabaseChanged()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(RowsIn(harness.DatabasePath), Is.EqualTo(new[] { PeriodAddedAfterTheBackup }),
                    "The database holds other rows after the restore stopped than before it. Ask every question before restoring anything.");
                Assert.That(writesDuringTheRestore.StatementsThatWrote, Is.Empty,
                    "The stopped restore wrote to the database. It must stop before the database is touched.");
                Assert.That(writesDuringTheRestore.TheFileChanged, Is.False,
                    "The database file changed during a restore that stopped. It must stop before the database is touched.");
            }
        }

        private void ThenTheRestoreBringsBackEverythingInTheBackup()
        {
            ThenTheRestoreCompleted();
            Assert.That(RowsIn(harness.DatabasePath), Is.EqualTo(rowsInTheBackup),
                "The database must hold what the backup was made from, its credential included, and nothing added later.");
        }

        private void ThenTheRestoreBringsBackEverythingButTheCredentials()
        {
            ThenTheRestoreCompleted();
            Assert.That(RowsIn(harness.DatabasePath), Is.EqualTo(new[] { PeriodInTheBackup, ConnectionInTheBackup, "PersonalAccessToken=" }),
                "The database must hold the data of the backup with its Connection kept and the credential nobody here can read emptied.");
        }

        private void ThenTheRestoreCompleted()
        {
            Assert.That(outcome.State, Is.EqualTo(DatabaseOperationState.Completed),
                $"The restore ended {outcome.State} with \"{outcome.FailureReason}\", but the password is right and every question " +
                "this backup raises was confirmed.");
        }

        private static List<string> RowsIn(string databasePath)
        {
            using var connection = new SqliteConnection($"Data Source={databasePath};Pooling=False;Mode=ReadOnly");
            connection.Open();

            return
            [
                .. Read(connection, "SELECT Description FROM BlackoutPeriods ORDER BY Description;"),
                .. Read(connection, "SELECT Name FROM WorkTrackingSystemConnections ORDER BY Name;"),
                .. Read(connection, "SELECT Key || '=' || Value FROM WorkTrackingSystemConnectionOption ORDER BY Key;"),
            ];
        }

        private static List<string> Read(SqliteConnection connection, string query)
        {
            using var command = connection.CreateCommand();
            command.CommandText = query;
            using var reader = command.ExecuteReader();

            var values = new List<string>();
            while (reader.Read())
            {
                values.Add(reader.GetString(0));
            }

            return values;
        }

        private sealed record Alteration(string Description, byte[] File, Confirmations Confirmed);

        private sealed record Answer(Alteration To, DatabaseOperationStatus Status);
    }
}
