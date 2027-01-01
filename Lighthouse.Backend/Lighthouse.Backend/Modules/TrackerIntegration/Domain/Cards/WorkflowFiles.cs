namespace Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards
{
    /// <summary>
    /// All workflow files of one read. A key starts the ID of every card, so two files with the same key would mix their cards;
    /// both are refused.
    /// </summary>
    public sealed class WorkflowFiles
    {
        private readonly HashSet<string> paths;

        private readonly string branch;

        private readonly Dictionary<string, WorkflowFileVerdict> verdicts;

        private WorkflowFiles(IEnumerable<string> paths, string branch, Dictionary<string, WorkflowFileVerdict> verdicts)
        {
            this.paths = new HashSet<string>(paths, StringComparer.Ordinal);
            this.branch = branch;
            this.verdicts = verdicts;
            Mistakes = [.. verdicts.OrderBy(entry => entry.Key, StringComparer.Ordinal)
                .Select(entry => entry.Value)
                .OfType<WorkflowFileVerdict.Refused>()
                .Where(refused => !refused.IsAnotherFile)
                .Select(refused => refused.Message)];
            Usable = [.. verdicts.Values.OfType<WorkflowFileVerdict.Usable>().Select(verdict => verdict.File).OrderBy(file => file.Path, StringComparer.Ordinal)];
        }

        /// <summary>The files a unit can read, in the order of their paths.</summary>
        public IReadOnlyList<WorkflowFile> Usable { get; }

        /// <summary>Why the files that are meant to be workflow files cannot be used. Prose in a file of that name is no mistake.</summary>
        public IReadOnlyList<string> Mistakes { get; }

        /// <summary>
        /// Takes every Markdown file of the repository, together with the branch of the connection, which is empty for the
        /// default branch.
        /// </summary>
        public static WorkflowFiles From(IReadOnlyCollection<CardFile> markdownFiles, string? branch)
        {
            var verdicts = markdownFiles.Where(file => file.Name == WorkflowFile.FileName).ToDictionary(file => file.Path, file => WorkflowFile.From(file, branch), StringComparer.Ordinal);
            foreach (var sameKey in verdicts.Values.OfType<WorkflowFileVerdict.Usable>()
                .Select(verdict => verdict.File)
                .GroupBy(file => file.Key, StringComparer.Ordinal)
                .Where(group => group.Skip(1).Any())
                .ToList())
            {
                foreach (var file in sameKey)
                {
                    var others = string.Join(", ", sameKey.Where(other => other != file).Select(other => other.Path).Order(StringComparer.Ordinal));
                    verdicts[file.Path] = WorkflowFile.CannotBeUsed(file.Path, $"its key {Quoted.Text(file.Key)} is also the key of {others}");
                }
            }

            return new WorkflowFiles(markdownFiles.Select(file => file.Path), branch ?? throw new NotImplementedException("A folder has no branch, and its sentences are not written yet."), verdicts);
        }

        /// <summary>The path a person entered, without spaces around it and without a <c>/</c> at its start.</summary>
        public static string PathIn(string entered) => entered.Trim().TrimStart('/');

        /// <summary>The file at a path a person entered.</summary>
        public WorkflowFileVerdict At(string entered)
        {
            var path = PathIn(entered);
            if (verdicts.TryGetValue(path, out var verdict))
            {
                return verdict;
            }

            // Only Markdown files are known, and a path that does not end like one names no workflow file, whether it is there or not.
            if (paths.Contains(path) || !path.EndsWith(CardFile.Extension, StringComparison.Ordinal))
            {
                return WorkflowFile.NotAWorkflowFile(path);
            }

            var read = branch.Length == 0 ? "the default branch" : $"the branch {Quoted.Text(branch)}";
            return new WorkflowFileVerdict.Refused($"There is no file {path} on {read} of this repository.");
        }
    }
}
