using System.Text;

namespace Lighthouse.Backend.Tests.Acceptance.KanbanAsCode
{
    /// <summary>One throwaway repository. Every change is a commit, because Lighthouse reads commits and not files.</summary>
    public sealed class CardRepository
    {
        public const string FeaturesWorkflow =
            """
            ---
            key: LH1
            states:
              - { id: backlog, name: Backlog, category: todo }
              - { id: next, name: Next, category: todo }
              - { id: parked, name: Parked, category: todo, retired: true }
              - { id: implementation, name: Implementation, category: doing }
              - { id: verification, name: Verification, category: doing }
              - { id: done, name: Done, category: done }
            sle: { days: 2, probability: 85 }
            ---

            ## How we control WIP

            At most 3 items in Implementation and Verification together.

            ## Policies

            Done: it is released.
            """;

        private readonly string directory;

        private readonly string noSettings;

        internal CardRepository(string address, string directory, string noSettings, string defaultBranch, string format)
        {
            Address = address;
            this.directory = directory;
            this.noSettings = noSettings;
            Git("init", "--quiet", $"--initial-branch={defaultBranch}", $"--object-format={format}");
        }

        public string Address { get; }

        public string NewestCommit => Encoding.UTF8.GetString(Git("rev-parse", "HEAD")).Trim();

        /// <summary>A workflow file with one card, enough for a connection.</summary>
        public CardRepository CommitABoardOfFeatures()
            => Commit("features/workflow.md", FeaturesWorkflow)
                .CommitCard("LH1-1", "Export a report", "backlog", ["backlog 2026-09-01T08:00:00Z"]);

        /// <summary>A card in the folder of the features. Each move is the state it went to and when.</summary>
        public CardRepository CommitCard(string id, string title, string status, string[] moves, params string[] moreFields)
            => Commit($"features/cards/{id}.md", ACard(id, title, status, moves, moreFields));

        public CardRepository Commit(string path, string content) => Commit(path, Encoding.UTF8.GetBytes(content.ReplaceLineEndings("\n")));

        public CardRepository Commit(string path, byte[] content)
        {
            var file = Path.Combine([directory, .. path.Split('/')]);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllBytes(file, content);
            return CommitAll($"Write {path}");
        }

        public CardRepository Remove(string path)
        {
            Git("rm", "-r", "--quiet", path);
            return CommitAll($"Remove {path}");
        }

        public void SwitchTo(string branch) => Git("switch", "--quiet", BranchExists(branch) ? "--no-guess" : "--create", branch);

        public static string ACard(string id, string title, string status, string[] moves, params string[] moreFields)
        {
            var transitions = moves.Select(move => move.Split(' ')).Select(move => $"  - {{ to: {move[0]}, at: {move[1]} }}");
            return string.Join('\n', ["---", $"id: {id}", $"title: {title}", $"status: {status}", .. moreFields, "transitions:", .. transitions, "---", "", "What we want and why.", ""]);
        }

        /// <summary>The workflow file of another level than that of the features. Each state is written as in the file.</summary>
        public static string AWorkflow(string key, params string[] states)
            => $"---\nkey: {key}\nstates:\n{string.Join('\n', states.Select(state => $"  - {state}"))}\nsle: {{ days: 30, probability: 85 }}\n---\n\nOne at a time.\n";

        private bool BranchExists(string branch)
            => Encoding.UTF8.GetString(Git("branch", "--list", branch)).Length > 0;

        private CardRepository CommitAll(string message)
        {
            Git("add", "--all");
            Git("commit", "--quiet", "--message", message);
            return this;
        }

        private byte[] Git(params string[] arguments) => GitHost.Git(directory, noSettings, null, null, arguments).GetAwaiter().GetResult();
    }
}
