using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards;
using static Lighthouse.Backend.Tests.Modules.TrackerIntegration.Domain.Cards.CardTexts;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Domain.Cards
{
    [TestFixture]
    public class WorkflowFileTest
    {
        [Test]
        public void TheStates_KeepTheirOrderAndAreCalledByTheirIdWithoutAName()
        {
            var workflow = TheWorkflow("key: LH1\nstates:\n  - { id: next, name: Up next, category: todo }\n  - { id: build, category: doing }\n  - { id: old, category: doing, retired: true }\n  - { id: live, category: done }");

            Assert.That(
                workflow.States,
                Is.EqualTo(new[]
                {
                    new CardState("next", "Up next", StateCategories.ToDo),
                    new CardState("build", "build", StateCategories.Doing),
                    new CardState("old", "old", StateCategories.Doing),
                    new CardState("live", "live", StateCategories.Done),
                }));
        }

        [Test]
        public void AStateThatIsThereTwice_CountsAsItWasWrittenLast()
        {
            var workflow = TheWorkflow("key: LH1\nstates:\n  - { id: next, name: Next, category: todo }\n  - { id: live, category: done }\n  - { id: next, name: Up next, category: doing }");

            Assert.That(workflow.States, Is.EqualTo(new[] { new CardState("live", "live", StateCategories.Done), new CardState("next", "Up next", StateCategories.Doing) }));
        }

        private static IEnumerable<TestCaseData> WhereTheCardsAre()
        {
            yield return new TestCaseData("features/workflow.md", "", (string[])["features/cards"]).SetArgDisplayNames("nothing said");
            yield return new TestCaseData("workflow.md", "", (string[])["cards"]).SetArgDisplayNames("nothing said, at the root");
            yield return new TestCaseData("features/workflow.md", "sources: [{ paths: [a/, ./b/c, ../d, a] }]", (string[])["features/a", "features/b/c", "d"]).SetArgDisplayNames("several folders");
            yield return new TestCaseData("features/workflow.md", "sources: [{ paths: [..] }]", (string[])[""]).SetArgDisplayNames("the root itself");
            yield return new TestCaseData("features/workflow.md", "sources: [{ branch: kanban }, { paths: [b] }]", (string[])["features/cards", "features/b"]).SetArgDisplayNames("the connected branch");
        }

        [TestCaseSource(nameof(WhereTheCardsAre))]
        public void TheFolders_StartAtTheWorkflowFile(string path, string sources, string[] folders)
        {
            var verdict = WorkflowFile.From(WorkflowFileAt(path, $"key: LH1\n{States}{sources}"), branch: "kanban");

            Assert.That((verdict as WorkflowFileVerdict.Usable)?.File.Folders, Is.EqualTo(folders));
        }

        [Test]
        public void InAFolder_ABranchThatTheFileNamesSaysNothing()
        {
            var verdict = WorkflowFile.From(WorkflowFileAt(TheWorkflowPath, $"key: LH1\n{States}sources: [{{ branch: kanban, paths: [a] }}]"), branch: null);

            Assert.That((verdict as WorkflowFileVerdict.Usable)?.File.Folders, Is.EqualTo((string[])["features/a"]));
        }

        [TestCase("{ repo: acme/payments }", "'acme/payments'")]
        [TestCase("{ paths: [../../cards] }", "'../../cards'")]
        public void InAFolder_CardsThatAreSomewhereElseAreStillRefused(string source, string named)
        {
            var message = MessageFor(WorkflowFileAt(TheWorkflowPath, $"key: LH1\n{States}sources: [{source}]"), branch: null);

            Assert.That(message, Does.StartWith("features/workflow.md cannot be used: ").And.Contains(named).And.Not.Contains("outside the repository"));
        }

        private static IEnumerable<TestCaseData> Mistakes()
        {
            yield return Mistake("a state without a category", "key: LH1\nstates: [{ id: next }]", "state 'next' has no category");
            yield return Mistake("two mistakes", "key: LH1\nstates: [{ name: Next }, { id: build, category: busy }]", "a state has no id, state 'build' has the category 'busy', which is not todo, doing or done");
            yield return Mistake("a WIP limit", $"key: LH1\n{States}wip: [{{ states: [review], min: 3, max: 2 }}]", "a WIP limit names the unknown state 'review', a WIP limit has `min` above `max`");
            yield return Mistake("a WIP limit in words", $"key: LH1\n{States}wip: [{{ states: review, min: one, max: two }}]", "the states of a WIP limit are not a list, a WIP limit is not a whole number");
            yield return Mistake("WIP limits as text", $"key: LH1\n{States}wip: three", "`wip` is not a list of limits");
            yield return Mistake("one WIP limit that is a text", $"key: LH1\n{States}wip: [{{ states: [build], max: 2 }}, three]", "`wip` is not a list of limits");
            yield return Mistake("another repository", $"key: LH1\n{States}sources: [{{ repo: acme/payments }}]", "it keeps cards in the repository 'acme/payments', and Lighthouse reads only the connected one, without `repo`");
            yield return Mistake("another branch", $"key: LH1\n{States}sources: [{{ branch: kanban }}]", "it keeps cards on the branch 'kanban', and the connection reads the default branch");
            yield return Mistake("another branch than the named one", $"key: LH1\n{States}sources: [{{ branch: main }}]", "it keeps cards on the branch 'main', and the connection reads the branch 'kanban'", branch: "kanban");
            yield return Mistake("a folder outside", $"key: LH1\n{States}sources: [{{ paths: [../../cards] }}]", "the folder '../../cards' is outside the repository");
            yield return Mistake("a folder of the server", $"key: LH1\n{States}sources: [{{ paths: [/etc] }}]", "the folder '/etc' is outside the repository");
            yield return Mistake("no folder", $"key: LH1\n{States}sources: [{{ paths: [] }}]", "`paths` is not a list of folders");
            yield return Mistake("sources as text", $"key: LH1\n{States}sources: cards", "`sources` is not a list of places");
            yield return Mistake("one source that is a text", $"key: LH1\n{States}sources: [{{ paths: [cards] }}, more-cards]", "`sources` is not a list of places");
            yield return Mistake("one folder without a name", $"key: LH1\n{States}sources: [{{ paths: [cards, ''] }}]", "`paths` is not a list of folders");
        }

        [TestCaseSource(nameof(Mistakes))]
        public void AFileWithAMistake_IsRefusedWithEveryReason(string header, string reasons, string branch)
        {
            Assert.That(MessageFor(WorkflowFileAt(TheWorkflowPath, header), branch), Is.EqualTo($"features/workflow.md cannot be used: {reasons}."));
        }

        [Test]
        public void AFileWithoutText_IsRefusedBecauseItsPoliciesAreMissing()
        {
            Assert.That(
                MessageFor(WorkflowFileAt(TheWorkflowPath, body: " \n")),
                Is.EqualTo("features/workflow.md cannot be used: its text does not say how WIP is controlled and what the policies are."));
        }

        [Test]
        public void AWipLimitOfExactlyOneNumber_IsNoMistake()
        {
            Assert.That(MessageFor(WorkflowFileAt(TheWorkflowPath, $"key: LH1\n{States}wip: [{{ states: [build], min: 2, max: 2 }}]")), Is.Null);
        }

        [Test]
        public void AFileWhoseHeaderIsNoYaml_IsRefusedWithTheLine()
        {
            Assert.That(MessageFor(WorkflowFileAt(TheWorkflowPath, "key: LH1\nstates: [")), Does.StartWith("features/workflow.md cannot be used: the header is not valid YAML, see line "));
        }

        [TestCase("features/README.md", $"key: LH1\n{States}", TestName = "A file of another name is not a workflow file")]
        [TestCase("features/workflow.md", "key: LH1", TestName = "A file without states is not a workflow file")]
        [TestCase("features/workflow.md", States, TestName = "A file without a key is not a workflow file")]
        public void AnotherFile_IsNotAWorkflowFile(string path, string header)
        {
            Assert.That(
                MessageFor(WorkflowFileAt(path, header)),
                Is.EqualTo($"{path} is not a workflow file. A workflow file is called workflow.md, and its header has `key` and `states`."));
        }

        [TestCase("features/cards/LH1-1.md", true)]
        [TestCase("features/cards/README.md", true)]
        [TestCase("features/cards/old/LH1-1.md", false)]
        [TestCase("features/cards/LH1-1.txt", false)]
        [TestCase("cards/LH1-1.md", false)]
        public void OnlyMarkdownFilesDirectlyInTheFolder_AreCards(string path, bool isACard)
        {
            Assert.That(TheWorkflow().HasCardAt(path), Is.EqualTo(isACard));
        }

        private static TestCaseData Mistake(string name, string header, string reasons, string branch = "") => new TestCaseData(header, reasons, branch).SetArgDisplayNames(name);

        private static string? MessageFor(CardFile file, string? branch = "") => (WorkflowFile.From(file, branch) as WorkflowFileVerdict.Refused)?.Message;
    }
}
