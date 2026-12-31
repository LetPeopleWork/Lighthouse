using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode;
using Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Domain.Cards
{
    /// <summary>
    /// The rules for cards exist twice: in the checker of the Kanban as Code standard and here. Both judge the same example
    /// files, so a file the checker accepts can be read here, and one it calls an error cannot. Where the files come from is
    /// written in TestData/kanban-as-code/origin.txt.
    /// </summary>
    [TestFixture]
    public class CheckerExampleFilesTest
    {
        private static readonly string Examples = Path.Combine(TestContext.CurrentContext.TestDirectory, "TestData", "kanban-as-code");

        private static IEnumerable<string> ValidExamples() => FoldersBelow("valid");

        private static IEnumerable<string> InvalidExamples() => FoldersBelow("invalid");

        [TestCaseSource(nameof(ValidExamples))]
        public void FilesTheCheckerAccepts_CanAllBeRead(string example)
        {
            Assert.That(WhatIsRefusedIn("valid", example), Is.Empty);
        }

        [TestCaseSource(nameof(InvalidExamples))]
        public void FilesTheCheckerCallsAnError_AreRefusedAndNoOther(string example)
        {
            var expected = File.ReadAllLines(Path.Combine(Examples, "invalid", example, "expected.txt"));

            Assert.That(WhatIsRefusedIn("invalid", example).Keys, Is.EquivalentTo(expected));
        }

        private static IEnumerable<string> FoldersBelow(string kind)
            => Directory.GetDirectories(Path.Combine(Examples, kind)).Select(folder => Path.GetFileName(folder)).Order(StringComparer.Ordinal);

        private static Dictionary<string, string> WhatIsRefusedIn(string kind, string example)
        {
            var root = Path.Combine(Examples, kind, example);
            var files = Directory.GetFiles(root, "*.md", SearchOption.AllDirectories).Select(file => ReadFrom(root, file)).ToList();
            var candidates = files.Where(file => file.Name == WorkflowFile.FileName).ToList();
            Assert.That(candidates, Is.Not.Empty, "An example without a workflow file shows nothing.");

            var workflows = WorkflowFiles.From([.. files.Select(file => file.Path)], candidates, branch: string.Empty);
            var refused = candidates
                .Select(file => (file.Path, Verdict: workflows.At(file.Path) as WorkflowFileVerdict.Refused))
                .Where(file => file.Verdict is not null)
                .ToDictionary(file => file.Path, file => file.Verdict!.Message);
            foreach (var workflow in workflows.Usable)
            {
                switch (CardFolder.From(files, workflow))
                {
                    case CardFolderVerdict.Read read:
                        read.Folder.Unreadable.ToList().ForEach(card => refused.Add(card.File.Path, card.Reason));
                        break;
                    case CardFolderVerdict.Refused noCards:
                        refused.Add(workflow.Path, noCards.Message);
                        break;
                }
            }

            return refused;
        }

        private static CardFile ReadFrom(string root, string file)
            => CardHeaderReader.Read(RepositoryFile.From(Path.GetRelativePath(root, file).Replace('\\', '/'), new FileInfo(file).Length, () => File.OpenRead(file)));
    }
}
