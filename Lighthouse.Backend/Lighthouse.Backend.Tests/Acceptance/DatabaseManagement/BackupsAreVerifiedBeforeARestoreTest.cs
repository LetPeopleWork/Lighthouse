using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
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
    /// An administrator keeps backups outside Lighthouse and must be able to trust that a restore brings back what was
    /// backed up. Every new backup has a salt of its own and is checked in full before the database is touched, and a
    /// refusal says whether the password or the file is the problem.
    /// The backups are made once for the class and only read; every scenario restores into a database of its own.
    /// </summary>
    [TestFixture]
    public class BackupsAreVerifiedBeforeARestoreTest
    {
        private const string BackupPassword = "verified-before-restore";

        private const string AnotherPassword = "not-the-password-of-the-backup";

        private const string PeriodInTheBackup = "Company holiday";

        private const string PeriodAddedAfterTheBackup = "Team offsite";

        private const string ReasonThePasswordIsWrong = "The password is wrong. Nothing has been changed.";

        private const string ReasonTheBackupWasChanged = "This backup was changed or is damaged. Nothing has been changed.";

        private const string ReasonTheHeaderIsNotKnownHere =
            "This backup was changed, is damaged, or was made by a newer version of Lighthouse. Nothing has been changed.";

        // Read as an old backup, a new one decrypts to noise. Its padding is almost always wrong, which gives the first
        // text; about once in 256 times it fits by chance, and the noise is then refused as no zip, with the second.
        private static readonly string[] ReasonsAnUnknownFileIsRefused =
        [
            "Failed to decrypt the backup file. The password may be incorrect or the file may be corrupted.",
            "Failed to extract the backup archive. The file may be corrupted or not a valid backup.",
        ];

        // Random data does not compress, so a backup holding this much of it always has at least four full segments.
        private const int IncompressibleBytes = 4 * ReferenceBackupFile.SegmentLength;

        private byte[] incompressibleData = null!;

        private byte[] backup = null!;

        private byte[] anotherBackup = null!;

        private byte[] archiveThatFillsItsSegments = null!;

        private ServicePortHarness harness = null!;

        private WritesSeen writesDuringTheRestore = null!;

        private DatabaseOperationStatus outcome = null!;

        public enum ChangeToTheFile
        {
            AByteOfTheFirstSegmentChanged,
            AByteOfTheLastSegmentChanged,
            TheEndCutOff,
            TheWholeLastSegmentCutOff,
            ASegmentInTheMiddleRemoved,
            TwoSegmentsExchanged,
            ASegmentRepeated,
            ASegmentTakenFromAnotherBackup,
            BytesAddedAtTheEnd,
            AByteOfTheSaltChanged,
            CutOffInsideTheHeader,
        }

        public enum HeaderValueNotKnownHere
        {
            ANewerFormatVersion,
            AnotherKeyDerivation,
            FewerIterationsThanAccepted,
            MoreIterationsThanAccepted,
        }

        public enum HeaderEditedOnPurpose
        {
            Salt,
            Iterations,
            HeaderTag,
        }

        [OneTimeSetUp]
        public async Task GivenTwoBackupsOfOneDatabaseWithTheSamePassword()
        {
            incompressibleData = new byte[IncompressibleBytes];
            new Random(42).NextBytes(incompressibleData);

            using var origin = ADatabaseOfItsOwn();
            await StoreABlackoutPeriod(origin, PeriodInTheBackup);
            StoreTheIncompressibleData(origin.DatabasePath);

            backup = await CreateABackup(origin);
            anotherBackup = await CreateABackup(origin);
            archiveThatFillsItsSegments = ZipThatFillsItsSegments(await File.ReadAllBytesAsync(origin.DatabasePath));
        }

        [SetUp]
        public async Task GivenALiveDatabaseWithDataTheBackupsDoNotHold()
        {
            harness = ADatabaseOfItsOwn();
            await StoreABlackoutPeriod(harness, PeriodAddedAfterTheBackup);
        }

        [TearDown]
        public void RemoveTheScenariosDatabase()
        {
            harness.Dispose();
        }

        [Test]
        public async Task An_unchanged_backup_restored_with_its_password_brings_back_the_data_it_was_made_from()
        {
            await WhenTheAdministratorRestores(backup, BackupPassword);

            ThenTheRestoreBringsBackTheDataOfTheBackup();
        }

        [Test]
        public void Two_backups_made_with_the_same_password_have_different_salts_and_follow_the_published_format()
        {
            ThenTheFileFollowsThePublishedFormatAndHoldsTheData(backup);
            ThenTheFileFollowsThePublishedFormatAndHoldsTheData(anotherBackup);
            ThenTheirSaltsDiffer();
        }

        [Test]
        public async Task A_file_written_after_the_published_format_restores_even_when_its_last_segment_is_full()
        {
            var file = ReferenceBackupFile.Write(archiveThatFillsItsSegments, BackupPassword);

            await WhenTheAdministratorRestores(file, BackupPassword);

            ThenTheRestoreBringsBackTheDataOfTheBackup();
        }

        [Test]
        public async Task A_wrong_password_is_named_as_such_and_nothing_is_changed()
        {
            await WhenTheAdministratorRestores(backup, AnotherPassword);

            ThenTheRestoreIsRefused("WrongPassword", ReasonThePasswordIsWrong);
            ThenNothingInTheDatabaseChanged();
        }

        [TestCase(ChangeToTheFile.AByteOfTheFirstSegmentChanged)]
        [TestCase(ChangeToTheFile.AByteOfTheLastSegmentChanged)]
        [TestCase(ChangeToTheFile.TheEndCutOff)]
        [TestCase(ChangeToTheFile.TheWholeLastSegmentCutOff)]
        [TestCase(ChangeToTheFile.ASegmentInTheMiddleRemoved)]
        [TestCase(ChangeToTheFile.TwoSegmentsExchanged)]
        [TestCase(ChangeToTheFile.ASegmentRepeated)]
        [TestCase(ChangeToTheFile.ASegmentTakenFromAnotherBackup)]
        [TestCase(ChangeToTheFile.BytesAddedAtTheEnd)]
        [TestCase(ChangeToTheFile.AByteOfTheSaltChanged)]
        [TestCase(ChangeToTheFile.CutOffInsideTheHeader)]
        public async Task A_backup_changed_after_it_was_made_is_named_as_such_and_nothing_is_changed(ChangeToTheFile change)
        {
            var changedBackup = BackupWith(change);

            await WhenTheAdministratorRestores(changedBackup, BackupPassword);

            ThenTheRestoreIsRefused("BackupChanged", ReasonTheBackupWasChanged);
            ThenNothingInTheDatabaseChanged();
        }

        [Test]
        public async Task A_backup_with_an_empty_segment_added_after_a_full_one_is_named_as_changed_and_nothing_is_changed()
        {
            var file = ReferenceBackupFile.WriteWithAnEmptyLastSegment(archiveThatFillsItsSegments, BackupPassword);

            await WhenTheAdministratorRestores(file, BackupPassword);

            ThenTheRestoreIsRefused("BackupChanged", ReasonTheBackupWasChanged);
            ThenNothingInTheDatabaseChanged();
        }

        [TestCase(HeaderValueNotKnownHere.ANewerFormatVersion)]
        [TestCase(HeaderValueNotKnownHere.AnotherKeyDerivation)]
        [TestCase(HeaderValueNotKnownHere.FewerIterationsThanAccepted)]
        [TestCase(HeaderValueNotKnownHere.MoreIterationsThanAccepted)]
        public async Task A_backup_whose_header_this_version_does_not_know_may_come_from_a_newer_one_and_nothing_is_changed(
            HeaderValueNotKnownHere value)
        {
            var file = BackupWith(value);

            await WhenTheAdministratorRestores(file, BackupPassword);

            ThenTheRestoreIsRefused("BackupChanged", ReasonTheHeaderIsNotKnownHere);
            ThenNothingInTheDatabaseChanged();
        }

        // Without the password nobody can tell such a file from one that was made with another password.
        [TestCase(HeaderEditedOnPurpose.Salt)]
        [TestCase(HeaderEditedOnPurpose.Iterations)]
        [TestCase(HeaderEditedOnPurpose.HeaderTag)]
        public async Task A_header_edited_together_with_its_checksum_reads_as_a_wrong_password_and_nothing_is_changed(
            HeaderEditedOnPurpose edited)
        {
            var file = BackupWith(edited);

            await WhenTheAdministratorRestores(file, BackupPassword);

            ThenTheRestoreIsRefused("WrongPassword", ReasonThePasswordIsWrong);
            ThenNothingInTheDatabaseChanged();
        }

        [Test]
        public async Task A_backup_changed_in_its_very_first_byte_is_refused_and_nothing_is_changed()
        {
            await WhenTheAdministratorRestores(WithByteFlippedAt(backup, 0), BackupPassword);

            ThenTheRestoreIsRefusedWithoutACode();
            ThenNothingInTheDatabaseChanged();
        }

        private static ServicePortHarness ADatabaseOfItsOwn()
        {
            ServicePortHarness? created = null;
            created = new ServicePortHarness(services =>
            {
                services.AddSingleton<IEncryptionKeyRingHolder>(new EncryptionKeyRingHolder(new EncryptionKeyRing(
                    new EncryptionKey("key-test", RandomNumberGenerator.GetBytes(EncryptionKey.MaterialLength)))));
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

        private static IDatabaseManagementService DatabaseManagementOf(ServicePortHarness database)
            => database.NewScope().ServiceProvider.GetRequiredService<IDatabaseManagementService>();

        private static async Task StoreABlackoutPeriod(ServicePortHarness database, string description)
        {
            using var scope = database.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.BlackoutPeriods.Add(new BlackoutPeriod(new DateOnly(2026, 12, 24), new DateOnly(2026, 12, 26), description));
            await context.SaveChangesAsync();
        }

        private void StoreTheIncompressibleData(string databasePath)
        {
            using var connection = new SqliteConnection($"Data Source={databasePath};Pooling=False");
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "CREATE TABLE IncompressibleData (Content BLOB NOT NULL); INSERT INTO IncompressibleData (Content) VALUES ($content);";
            command.Parameters.AddWithValue("$content", incompressibleData);
            command.ExecuteNonQuery();
        }

        private static async Task<byte[]> CreateABackup(ServicePortHarness database)
        {
            var service = DatabaseManagementOf(database);
            var created = await service.CreateBackup(BackupPassword);
            Assert.That(created.State, Is.EqualTo(DatabaseOperationState.Completed),
                $"Set-up: creating the backup failed ({created.FailureReason}), so there is nothing to restore.");

            using var file = new MemoryStream();
            await using var artifact = service.GetBackupArtifact(created.OperationId);
            await artifact.CopyToAsync(file);
            Assert.That(file.Length, Is.GreaterThan(StartOfSegment(4)),
                "Set-up: the backup holds fewer than four full segments, so segments cannot be exchanged, repeated or removed.");
            return file.ToArray();
        }

        // The comment at the end of a zip may have any length, so it can fill the last segment without damaging the zip.
        private static byte[] ZipThatFillsItsSegments(byte[] database)
        {
            var missing = ReferenceBackupFile.SegmentLength - (Zip(database, comment: "").Length % ReferenceBackupFile.SegmentLength);
            var archive = Zip(database, new string('.', missing % ReferenceBackupFile.SegmentLength));
            Assert.That(archive.Length % ReferenceBackupFile.SegmentLength, Is.Zero,
                "Set-up: the archive does not fill its segments, so nothing could follow a full last one.");
            return archive;
        }

        private static byte[] Zip(byte[] database, string comment)
        {
            using var file = new MemoryStream();
            using (var archive = new ZipArchive(file, ZipArchiveMode.Create, leaveOpen: true))
            {
                archive.Comment = comment;
                using var entry = archive.CreateEntry("lighthouse.db").Open();
                entry.Write(database);
            }

            return file.ToArray();
        }

        private byte[] BackupWith(ChangeToTheFile change) => change switch
        {
            ChangeToTheFile.AByteOfTheFirstSegmentChanged => WithByteFlippedAt(backup, StartOfSegment(0)),
            ChangeToTheFile.AByteOfTheLastSegmentChanged => WithByteFlippedAt(backup, StartOfTheLastSegment(backup)),
            ChangeToTheFile.TheEndCutOff => backup[..^1],
            ChangeToTheFile.TheWholeLastSegmentCutOff => backup[..StartOfTheLastSegment(backup)],
            ChangeToTheFile.ASegmentInTheMiddleRemoved => [.. backup[..StartOfSegment(1)], .. backup[StartOfSegment(2)..]],
            ChangeToTheFile.TwoSegmentsExchanged =>
                [.. backup[..StartOfSegment(1)], .. Segment(backup, 2), .. Segment(backup, 1), .. backup[StartOfSegment(3)..]],
            ChangeToTheFile.ASegmentRepeated => [.. backup[..StartOfSegment(2)], .. backup[StartOfSegment(1)..]],
            ChangeToTheFile.ASegmentTakenFromAnotherBackup =>
                [.. backup[..StartOfSegment(1)], .. Segment(anotherBackup, 1), .. backup[StartOfSegment(2)..]],
            ChangeToTheFile.BytesAddedAtTheEnd => [.. backup, .. new byte[ReferenceBackupFile.TagLength]],
            ChangeToTheFile.AByteOfTheSaltChanged => WithByteFlippedAt(backup, ReferenceBackupFile.SaltAt),
            ChangeToTheFile.CutOffInsideTheHeader => backup[..(ReferenceBackupFile.HeaderLength - 1)],
            _ => throw new ArgumentOutOfRangeException(nameof(change), change, null),
        };

        // The rest of the layout is unknown for another format version, so its checksum is left as it was. All other
        // values get a fitting checksum, or the file would be refused as damaged before anybody looks at the value.
        private byte[] BackupWith(HeaderValueNotKnownHere value)
        {
            var file = ReferenceBackupFile.Write(archiveThatFillsItsSegments, BackupPassword);

            switch (value)
            {
                case HeaderValueNotKnownHere.ANewerFormatVersion:
                    file[ReferenceBackupFile.FormatVersionAt] = 2;
                    return file;
                case HeaderValueNotKnownHere.AnotherKeyDerivation:
                    file[ReferenceBackupFile.KeyDerivationAt] = 2;
                    break;
                case HeaderValueNotKnownHere.FewerIterationsThanAccepted:
                    SetIterations(file, 599_999);
                    break;
                case HeaderValueNotKnownHere.MoreIterationsThanAccepted:
                    SetIterations(file, 10_000_001);
                    break;
            }

            return ReferenceBackupFile.WithAFittingChecksum(file);
        }

        private byte[] BackupWith(HeaderEditedOnPurpose edited)
        {
            var file = ReferenceBackupFile.Write(archiveThatFillsItsSegments, BackupPassword);

            switch (edited)
            {
                case HeaderEditedOnPurpose.Salt:
                    file[ReferenceBackupFile.SaltAt] ^= 1;
                    break;
                case HeaderEditedOnPurpose.Iterations:
                    SetIterations(file, 600_001);
                    break;
                case HeaderEditedOnPurpose.HeaderTag:
                    file[ReferenceBackupFile.HeaderTagAt] ^= 1;
                    break;
            }

            return ReferenceBackupFile.WithAFittingChecksum(file);
        }

        private static void SetIterations(byte[] file, uint iterations)
            => BinaryPrimitives.WriteUInt32BigEndian(file.AsSpan(ReferenceBackupFile.IterationsAt), iterations);

        private static byte[] WithByteFlippedAt(byte[] file, int position)
        {
            var changed = file.ToArray();
            changed[position] ^= 1;
            return changed;
        }

        private static int StartOfSegment(int index)
            => ReferenceBackupFile.HeaderLength + (index * ReferenceBackupFile.SealedSegmentLength);

        private static int StartOfTheLastSegment(byte[] file)
            => StartOfSegment((file.Length - ReferenceBackupFile.HeaderLength - 1) / ReferenceBackupFile.SealedSegmentLength);

        private static byte[] Segment(byte[] file, int index) => file[StartOfSegment(index)..StartOfSegment(index + 1)];

        private async Task WhenTheAdministratorRestores(byte[] file, string password)
        {
            using var upload = new MemoryStream(file);
            writesDuringTheRestore = await harness.Writes.DuringAsync(async () =>
                outcome = await DatabaseManagementOf(harness).RestoreBackup(upload, password));
        }

        private void ThenTheRestoreBringsBackTheDataOfTheBackup()
        {
            Assert.That(outcome.State, Is.EqualTo(DatabaseOperationState.Completed),
                $"The restore ended {outcome.State} with \"{outcome.FailureReason}\", but the file is unchanged and the password is right. " +
                "Read a file of the published format, a full last segment included, and restore it.");
            ThenTheDatabaseHoldsTheDataOfTheBackup(harness.DatabasePath);
        }

        private void ThenTheFileFollowsThePublishedFormatAndHoldsTheData(byte[] file)
        {
            byte[] archive = [];
            Assert.That(() => archive = ReferenceBackupFile.Read(file, BackupPassword), Throws.Nothing,
                "A reader built only from the published format cannot open this new backup with its password. Later versions rely on that " +
                "format to read the file, so write it exactly as published.");
            Assert.That(ReferenceBackupFile.IterationsOf(file), Is.EqualTo(ReferenceBackupFile.IterationsOfNewBackups),
                "The header names another number of iterations than new backups use. It decides what each guess at the password costs.");

            var extracted = Path.Combine(Path.GetTempPath(), $"verified-backup-{Guid.NewGuid():N}.db");
            try
            {
                using (var zip = new ZipArchive(new MemoryStream(archive)))
                {
                    zip.Entries.Single(entry => entry.Name.EndsWith(".db", StringComparison.Ordinal)).ExtractToFile(extracted);
                }

                ThenTheDatabaseHoldsTheDataOfTheBackup(extracted);
            }
            finally
            {
                File.Delete(extracted);
            }
        }

        private void ThenTheirSaltsDiffer()
        {
            Assert.That(SaltOf(backup), Is.Not.EqualTo(SaltOf(anotherBackup)),
                "Two backups made with the same password carry the same salt, so work spent on guessing the password of one counts for the " +
                "other too. Draw a new random salt for every backup.");
        }

        private static byte[] SaltOf(byte[] file) => file.AsSpan(ReferenceBackupFile.SaltAt, ReferenceBackupFile.SaltLength).ToArray();

        private void ThenTheRestoreIsRefused(string code, string reason)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.State, Is.EqualTo(DatabaseOperationState.Failed),
                    $"The restore ended {outcome.State}, but this file and password do not belong together as they are. Check the whole file " +
                    "before anything is unpacked or restored.");
                Assert.That(outcome.FailureCode?.ToString(), Is.EqualTo(code),
                    "The refusal carries another failure code. The code is what tells a wrong password from a changed file, so each needs its own.");
                Assert.That(outcome.FailureReason, Is.EqualTo(reason),
                    "The administrator reads another text than agreed. It must say what is wrong and that nothing has been changed.");
            }
        }

        // Without its marker the file no longer shows that it is a new backup, so it gets the answer any unknown file gets,
        // and no code that would make the page offer something.
        private void ThenTheRestoreIsRefusedWithoutACode()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.State, Is.EqualTo(DatabaseOperationState.Failed),
                    $"The restore ended {outcome.State}, but the file was changed after it was made. No change to a backup may be restored.");
                Assert.That(outcome.FailureCode, Is.Null,
                    "A file that shows no known marker and cannot be read must be refused without a failure code.");
                Assert.That(ReasonsAnUnknownFileIsRefused, Does.Contain(outcome.FailureReason),
                    "A file that shows no known marker must get the text any unknown file gets. It must not claim that the password is wrong.");
            }
        }

        private void ThenNothingInTheDatabaseChanged()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(BlackoutPeriodsIn(harness.DatabasePath), Is.EqualTo(new[] { PeriodAddedAfterTheBackup }),
                    "The database holds other rows after the refused restore than before it. Verify the whole file first and restore only after that.");
                Assert.That(writesDuringTheRestore.StatementsThatWrote, Is.Empty,
                    "The refused restore wrote to the database. A refusal must come before the database is touched.");
                Assert.That(writesDuringTheRestore.TheFileChanged, Is.False,
                    "The database file changed during a refused restore. A refusal must come before the database is touched.");
            }
        }

        private void ThenTheDatabaseHoldsTheDataOfTheBackup(string databasePath)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(BlackoutPeriodsIn(databasePath), Is.EqualTo(new[] { PeriodInTheBackup }),
                    "The database must hold the rows the backup was made from and nothing added later.");
                Assert.That(Read(databasePath, "SELECT Content FROM IncompressibleData;", reader => reader.GetFieldValue<byte[]>(0)).Single()
                        .AsSpan().SequenceEqual(incompressibleData), Is.True,
                    "The data that spans several segments came back different. Every segment must open to the bytes it was made from, in order.");
            }
        }

        private static List<string> BlackoutPeriodsIn(string databasePath)
            => Read(databasePath, "SELECT Description FROM BlackoutPeriods ORDER BY Description;", reader => reader.GetString(0));

        private static List<T> Read<T>(string databasePath, string query, Func<SqliteDataReader, T> value)
        {
            using var connection = new SqliteConnection($"Data Source={databasePath};Pooling=False");
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = query;
            using var reader = command.ExecuteReader();

            var values = new List<T>();
            while (reader.Read())
            {
                values.Add(value(reader));
            }

            return values;
        }
    }
}
