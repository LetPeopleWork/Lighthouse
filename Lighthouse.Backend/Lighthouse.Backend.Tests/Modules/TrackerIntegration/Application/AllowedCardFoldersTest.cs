using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Application
{
    /// <summary>Which folder is inside an allowed one. Paths are written as on Linux here and turned into full paths of the system the test runs on.</summary>
    [TestFixture]
    public class AllowedCardFoldersTest
    {
        private FolderListInMemory list = null!;

        private DiskInMemory disk = null!;

        private AllowedCardFolders folders = null!;

        [SetUp]
        public void SetUp()
        {
            list = new FolderListInMemory();
            disk = new DiskInMemory();
            folders = new AllowedCardFolders(list, disk);
        }

        [TestCase("/storage/repos", "/storage/repos", "/storage/repos", TestName = "The allowed folder itself may be read")]
        [TestCase("/storage/repos", "/storage/repos/team/backlog/", "/storage/repos/team/backlog", TestName = "A folder far below the allowed one may be read")]
        [TestCase("/storage/repos", "/storage/repos/team/../backlog", "/storage/repos/backlog", TestName = "A way up that stays inside the allowed folder may be read")]
        [TestCase("/", "/storage/repos", "/storage/repos", TestName = "Everything may be read when the root is allowed")]
        public async Task AFolderInsideAnAllowedOne_MayBeRead(string allowed, string asked, string read)
        {
            list.Folders = [Full(allowed)];

            var verdict = await folders.Judge(Full(asked), CancellationToken.None);

            Assert.That(verdict, Is.EqualTo(new AllowedFolderVerdict.Allowed(Full(read))));
        }

        [TestCase("/storage/repos-old", TestName = "A folder beside the allowed one with the same beginning is not looked at")]
        [TestCase("/storage/repos/../private", TestName = "A way up that leaves the allowed folder is not looked at")]
        [TestCase("/storage", TestName = "The folder above the allowed one is not looked at")]
        public async Task AFolderOutsideEveryAllowedOne_IsRefusedWithoutALookAtTheDisk(string asked)
        {
            list.Folders = [Full("/storage/repos")];

            var verdict = await folders.Judge(Full(asked), CancellationToken.None);

            using var _ = Assert.EnterMultipleScope();
            Assert.That((verdict as AllowedFolderVerdict.Refused)?.Message, Does.StartWith("Lighthouse may not read the folder '"));
            Assert.That(disk.LookedAt, Is.Empty);
        }

        [Test]
        public async Task UpperAndLowerCase_AreTheSameOnWindowsOnly()
        {
            list.Folders = [Full("/storage/repos")];

            var verdict = await folders.Judge(Full("/storage/Repos/backlog"), CancellationToken.None);

            Assert.That(verdict is AllowedFolderVerdict.Allowed, Is.EqualTo(OperatingSystem.IsWindows()));
        }

        [Test]
        public async Task AnAllowedLinkInsideAnotherAllowedFolder_MayBeRead()
        {
            var repos = Full("/storage/repos");
            var link = Full("/storage/repos/shared");
            list.Folders = [repos, link];
            disk.Answer = (_, allowed) => allowed == repos ? new FolderAccess.BehindALink(link) : new FolderAccess.Readable();

            var verdict = await folders.Judge(Full("/storage/repos/shared/backlog"), CancellationToken.None);

            Assert.That(verdict, Is.EqualTo(new AllowedFolderVerdict.Allowed(Full("/storage/repos/shared/backlog"))));
        }

        [Test]
        public async Task ADiskThatAnswersWithAnError_IsNamedByItsFolder()
        {
            var folder = Full("/storage/repos");
            disk.Answer = (_, _) => new FolderAccess.NotReached();

            var verdict = await folders.Add(folder, CancellationToken.None);

            Assert.That(verdict, Is.EqualTo(new AllowedFolderVerdict.Refused($"The folder '{folder}' could not be read. Check that its drive is connected.")));
        }

        [TestCase("  {0} ", TestName = "Spaces around a new folder are dropped")]
        [TestCase("\"{0}\"", TestName = "The quotes that Windows puts around a copied path are dropped")]
        [TestCase("{0}/", TestName = "A slash at the end of a new folder is dropped")]
        public async Task ANewFolder_IsStoredAsAPlainPathAndOnlyOnce(string entered)
        {
            var folder = Full("/storage/repos");

            await folders.Add(string.Format(null, entered, folder), CancellationToken.None);
            await folders.Add(folder, CancellationToken.None);

            Assert.That(await folders.List(), Is.EqualTo(new[] { folder }));
        }

        private static string Full(string path) => OperatingSystem.IsWindows() ? $"C:{path.Replace('/', '\\')}" : path;
    }

    /// <summary>The list of allowed folders without a database.</summary>
    internal sealed class FolderListInMemory : IAllowedFolders
    {
        public IReadOnlyList<string> Folders { get; set; } = [];

        public Task<IReadOnlyList<string>> Read() => Task.FromResult(Folders);

        public Task Store(IReadOnlyList<string> folders)
        {
            Folders = [.. folders];
            return Task.CompletedTask;
        }
    }

    /// <summary>A disk on which every folder can be read, unless a test says otherwise. Like the real one it takes full paths only.</summary>
    internal sealed class DiskInMemory : ICardFolderReader
    {
        public Func<string, string, FolderAccess> Answer { get; set; } = (_, _) => new FolderAccess.Readable();

        public IReadOnlyList<CardFile> Files { get; set; } = [];

        public List<string> LookedAt { get; } = [];

        public List<string> ReadFrom { get; } = [];

        public Task<FolderAccess> AccessTo(string folder, string allowedFolder, CancellationToken cancellationToken)
        {
            LookedAt.Add(FullPath(folder));
            return Task.FromResult(Answer(folder, FullPath(allowedFolder)));
        }

        public Task<IReadOnlyList<CardFile>> ReadAsync(string folder, CancellationToken cancellationToken)
        {
            ReadFrom.Add(FullPath(folder));
            return Task.FromResult(Files);
        }

        private static string FullPath(string folder)
            => Path.IsPathFullyQualified(folder) ? folder : throw new ArgumentException($"'{folder}' is not a full path.", nameof(folder));
    }
}
