using Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards;
using static Lighthouse.Backend.Tests.Modules.TrackerIntegration.Domain.Cards.CardTexts;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Domain.Cards
{
    [TestFixture]
    public class WorkflowFilesTest
    {
        [TestCase("features/workflow.md")]
        [TestCase("  /features/workflow.md ")]
        public void AFileIsFound_AlsoWithSpacesAroundItsPathAndASlashAtItsStart(string entered)
        {
            Assert.That((TheFiles().At(entered) as WorkflowFileVerdict.Usable)?.File.Path, Is.EqualTo("features/workflow.md"));
        }

        [TestCase("features/Workflow.md", "", "There is no file features/Workflow.md on the default branch of this repository.")]
        [TestCase("old/workflow.md", "kanban", "There is no file old/workflow.md on the branch 'kanban' of this repository.")]
        [TestCase("old/workflow.md", null, "There is no file old/workflow.md in this folder.")]
        [TestCase("README.md", "", "README.md is not a workflow file. A workflow file is called workflow.md, and its header has `key` and `states`.")]
        [TestCase("src/app.cs", "", "src/app.cs is not a workflow file. A workflow file is called workflow.md, and its header has `key` and `states`.")]
        public void APathThatNamesNoWorkflowFile_IsRefusedWithThePlainReason(string entered, string? branch, string message)
        {
            Assert.That(MessageAt(TheFiles(branch), entered), Is.EqualTo(message));
        }

        [Test]
        public void FilesWithTheSameKey_AreAllRefusedAndNamed()
        {
            CardFile[] files =
            [
                WorkflowFileAt("c/workflow.md"),
                WorkflowFileAt("a/workflow.md"),
                WorkflowFileAt("b/workflow.md"),
                WorkflowFileAt("d/workflow.md", $"key: PORT\n{States}"),
            ];

            var workflows = WorkflowFiles.From(files, branch: string.Empty);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(workflows.Usable.Select(file => file.Path), Is.EqualTo((string[])["d/workflow.md"]));
            Assert.That(MessageAt(workflows, "a/workflow.md"), Is.EqualTo("a/workflow.md cannot be used: its key 'LH1' is also the key of b/workflow.md, c/workflow.md."));
            Assert.That(MessageAt(workflows, "c/workflow.md"), Is.EqualTo("c/workflow.md cannot be used: its key 'LH1' is also the key of a/workflow.md, b/workflow.md."));
        }

        [Test]
        public void TheFilesAUnitCanRead_ComeInTheOrderOfTheirPathsWithoutBrokenOnes()
        {
            CardFile[] files =
            [
                WorkflowFileAt("stories/workflow.md", $"key: ST\n{States}"),
                WorkflowFileAt("features/workflow.md"),
                WorkflowFileAt("broken/workflow.md", "key: BR\nstates: [{ id: next }]"),
            ];

            var workflows = WorkflowFiles.From(files, branch: string.Empty);

            Assert.That(workflows.Usable.Select(file => file.Path), Is.EqualTo((string[])["features/workflow.md", "stories/workflow.md"]));
        }

        [Test]
        public void TheMistakes_AreThoseOfBrokenWorkflowFilesInTheOrderOfTheirPaths_AndProseIsNone()
        {
            CardFile[] files =
            [
                WorkflowFileAt("stories/workflow.md", "key: ST\nstates: [{ id: next }]"),
                FileAt("docs/workflow.md", "How we work, in prose."),
                WorkflowFileAt("features/workflow.md", "key: LH1\nstates: next"),
            ];

            var workflows = WorkflowFiles.From(files, branch: string.Empty);

            Assert.That(
                workflows.Mistakes,
                Is.EqualTo((string[])["features/workflow.md cannot be used: `states` is not a list.", "stories/workflow.md cannot be used: state 'next' has no category."]));
        }

        private static WorkflowFiles TheFiles(string? branch = "")
            => WorkflowFiles.From([FileAt("README.md", "Welcome."), WorkflowFileAt("features/workflow.md")], branch);

        private static string? MessageAt(WorkflowFiles workflows, string entered) => (workflows.At(entered) as WorkflowFileVerdict.Refused)?.Message;
    }
}
