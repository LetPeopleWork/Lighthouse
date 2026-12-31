using System.Text;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode;
using Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Domain.Cards
{
    /// <summary>Cards and workflow files as people write them, read the way the product reads them.</summary>
    internal static class CardTexts
    {
        public const string TheWorkflowPath = "features/workflow.md";

        public const string States =
            """
            states:
              - { id: backlog, name: Backlog, category: todo }
              - { id: next, name: Next, category: todo }
              - { id: build, name: Implementation, category: doing }
              - { id: test, name: Verification, category: doing }
              - { id: done, name: Done, category: done }

            """;

        public const string Policies = "\nTwo items per person. Done: it is released.\n";

        public static CardFile FileAt(string path, string text)
        {
            var bytes = Encoding.UTF8.GetBytes(text);
            return CardHeaderReader.Read(RepositoryFile.From(path, bytes.Length, () => new MemoryStream(bytes)));
        }

        public static string WithHeader(string header, string body = "") => $"---\n{header.TrimEnd('\n')}\n---\n{body}";

        public static CardFile WorkflowFileAt(string path, string header = $"key: LH1\n{States}", string body = Policies)
            => FileAt(path, WithHeader(header, body));

        public static WorkflowFile TheWorkflow(string header = $"key: LH1\n{States}")
            => WorkflowFile.From(WorkflowFileAt(TheWorkflowPath, header), branch: string.Empty) is WorkflowFileVerdict.Usable usable
                ? usable.File
                : throw new InvalidOperationException("The workflow file of this test cannot be used.");

        /// <summary>A card in the folder of <see cref="TheWorkflow"/> that is in one state since its creation.</summary>
        public static CardFile ACard(string id, string fileName, string state = "next", string moreFields = "")
            => FileAt($"features/cards/{fileName}", WithHeader($"id: {id}\ntitle: Export a report\nstatus: {state}\ntransitions:\n  - {{ to: {state}, at: 2026-11-02T09:00:00Z }}\n{moreFields}"));

        public static CardFolder TheFolderOf(params CardFile[] files)
            => CardFolder.From(files, TheWorkflow()) is CardFolderVerdict.Read read
                ? read.Folder
                : throw new InvalidOperationException("The folder of this test holds no card.");
    }
}
