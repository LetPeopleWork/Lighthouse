using System.Globalization;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards
{
    /// <summary>
    /// The file that names the states of a workflow and the folders its cards are in. One exists only when it can be used, so no
    /// card is ever judged by a workflow with a mistake in it.
    /// </summary>
    public sealed class WorkflowFile
    {
        public const string FileName = "workflow.md";

        private readonly Dictionary<string, CardState> statesById;

        private readonly HashSet<string> folders;

        private WorkflowFile(string path, string key, IReadOnlyList<CardState> states, IReadOnlyList<string> folders)
        {
            Path = path;
            Key = key;
            statesById = states.ToDictionary(state => state.Id, StringComparer.Ordinal);
            States = states;
            Folders = folders;
            this.folders = new HashSet<string>(folders, StringComparer.Ordinal);
        }

        public string Path { get; }

        /// <summary>The short name every card ID of this workflow starts with.</summary>
        public string Key { get; }

        /// <summary>The states in the order of the board, retired ones included, because old moves name them.</summary>
        public IReadOnlyList<CardState> States { get; }

        /// <summary>The folders with the cards, from the root of the repository. The root itself is empty.</summary>
        public IReadOnlyList<string> Folders { get; }

        /// <summary>
        /// Judges one file. Cards are only read from the connected repository and branch, so a file that keeps them elsewhere
        /// is refused rather than shown half.
        /// </summary>
        /// <param name="file">The file to judge.</param>
        /// <param name="branch">The branch of the connection: empty for the default branch, null for a folder, which has none.</param>
        public static WorkflowFileVerdict From(CardFile file, string? branch) => file switch
        {
            { Name: not FileName } => NotAWorkflowFile(file.Path),
            { Header: CardHeader.Unreadable unreadable } => CannotBeUsed(file.Path, unreadable.Reason),
            { Header: CardHeader.Readable readable } when IsAWorkflow(readable.Fields) => From(file.Path, readable, branch),
            _ => NotAWorkflowFile(file.Path),
        };

        public CardState? StateWithId(string id) => statesById.GetValueOrDefault(id);

        /// <summary>Whether an ID belongs to this workflow.</summary>
        public bool Owns(string id) => id.StartsWith($"{Key}-", StringComparison.Ordinal);

        /// <summary>Whether the file at a path is one of the cards: a markdown file directly in one of the folders.</summary>
        public bool HasCardAt(string path)
            => path.EndsWith(CardFile.Extension, StringComparison.Ordinal) && folders.Contains(CardFile.FolderOf(path));

        internal static WorkflowFileVerdict.Refused CannotBeUsed(string path, string reason) => new($"{path} cannot be used: {reason}.");

        internal static WorkflowFileVerdict.Refused NotAWorkflowFile(string path)
            => new($"{path} is not a workflow file. A workflow file is called {FileName}, and its header has `key` and `states`.", IsAnotherFile: true);

        private static bool IsAWorkflow(HeaderValue.Fields header) => header.TextOf("key") is not null && header.ValueOf("states") is not null;

        private static WorkflowFileVerdict From(string path, CardHeader.Readable readable, string? branch)
        {
            List<string> problems = [];
            var states = StatesIn(readable.Fields, problems);
            CheckTheWipLimits(readable.Fields, states, problems);
            var folders = CardSources.FoldersOf(readable.Fields.ValueOf("sources"), CardFile.FolderOf(path), branch, problems);
            if (!readable.HasTextBelow)
            {
                problems.Add("its text does not say how WIP is controlled and what the policies are");
            }

            return problems.Count == 0
                ? new WorkflowFileVerdict.Usable(new WorkflowFile(path, readable.Fields.TextOf("key")!, states, folders))
                : CannotBeUsed(path, string.Join(", ", problems));
        }

        private static List<CardState> StatesIn(HeaderValue.Fields header, List<string> problems)
        {
            List<CardState> states = [];
            if (header.ValueOf("states") is not HeaderValue.Items items)
            {
                problems.Add("`states` is not a list");
                return states;
            }

            foreach (var state in items.Values.Select(item => item as HeaderValue.Fields))
            {
                if (state?.TextOf("id") is not { } id)
                {
                    problems.Add("a state has no id");
                    continue;
                }

                var category = CategoryOf(state, id, problems);
                states.RemoveAll(earlier => earlier.Id == id);
                states.Add(new CardState(id, state.TextOf("name") ?? id, category));
            }

            return states;
        }

        private static StateCategories CategoryOf(HeaderValue.Fields state, string id, List<string> problems)
        {
            switch (state.ValueOf("category")?.AsTyped)
            {
                case "todo":
                    return StateCategories.ToDo;
                case "doing":
                    return StateCategories.Doing;
                case "done":
                    return StateCategories.Done;
                case null:
                    problems.Add($"state {Quoted.Text(id)} has no category");
                    return StateCategories.Unknown;
                case var other:
                    problems.Add($"state {Quoted.Text(id)} has the category {Quoted.Text(other)}, which is not todo, doing or done");
                    return StateCategories.Unknown;
            }
        }

        private static void CheckTheWipLimits(HeaderValue.Fields header, List<CardState> states, List<string> problems)
        {
            if (header.ValueOf("wip") is not { } wip)
            {
                return;
            }

            if (wip is not HeaderValue.Items limits || !limits.Values.All(limit => limit is HeaderValue.Fields))
            {
                problems.Add("`wip` is not a list of limits");
                return;
            }

            foreach (var limit in limits.Values.Cast<HeaderValue.Fields>())
            {
                CheckTheStatesOf(limit, states, problems);
                CheckTheRangeOf(limit, problems);
            }
        }

        private static void CheckTheStatesOf(HeaderValue.Fields limit, List<CardState> states, List<string> problems)
        {
            if (limit.ValueOf("states") is not (null or HeaderValue.Items))
            {
                problems.Add("the states of a WIP limit are not a list");
                return;
            }

            problems.AddRange(limit.TextsOf("states")
                .Where(id => !states.Exists(state => state.Id == id))
                .Select(id => $"a WIP limit names the unknown state {Quoted.Text(id)}"));
        }

        private static void CheckTheRangeOf(HeaderValue.Fields limit, List<string> problems)
        {
            if (!limit.Values.TryGetValue("min", out var least) || !limit.Values.TryGetValue("max", out var most))
            {
                return;
            }

            if (!int.TryParse(least.AsTyped, NumberStyles.Integer, CultureInfo.InvariantCulture, out var min)
                || !int.TryParse(most.AsTyped, NumberStyles.Integer, CultureInfo.InvariantCulture, out var max))
            {
                problems.Add("a WIP limit is not a whole number");
            }
            else if (min > max)
            {
                problems.Add("a WIP limit has `min` above `max`");
            }
        }
    }
}
