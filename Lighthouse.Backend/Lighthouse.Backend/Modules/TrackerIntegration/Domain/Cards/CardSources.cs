namespace Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards
{
    /// <summary>The part of a workflow file that says where its cards are.</summary>
    internal static class CardSources
    {
        private const string FolderWithoutSources = "cards";

        public static IReadOnlyList<string> FoldersOf(HeaderValue? sources, string folderOfTheWorkflow, string? branch, List<string> problems)
        {
            if (sources is null)
            {
                return [Below(folderOfTheWorkflow, FolderWithoutSources)!];
            }

            if (sources is not HeaderValue.Items entries || !entries.Values.All(entry => entry is HeaderValue.Fields))
            {
                problems.Add("`sources` is not a list of places");
                return [];
            }

            List<string> folders = [];
            foreach (var source in entries.Values.Cast<HeaderValue.Fields>())
            {
                CheckThatItIsConnected(source, branch, problems);
                folders.AddRange(FoldersOf(source, folderOfTheWorkflow, branch is null ? "the connected folder" : "the repository", problems));
            }

            return [.. folders.Distinct(StringComparer.Ordinal)];
        }

        /// <summary>What a sentence calls the branch that is read.</summary>
        public static string NameOf(string branch) => branch.Length == 0 ? "the default branch" : $"the branch {Quoted.Text(branch)}";

        private static void CheckThatItIsConnected(HeaderValue.Fields source, string? branch, List<string> problems)
        {
            if (source.ValueOf("repo") is { } repository)
            {
                problems.Add($"it keeps cards in the repository {Quoted.Text(repository.AsTyped)}, and Lighthouse reads only {(branch is null ? "the connected folder" : "the connected one")}, without `repo`");
            }

            // A folder has no branch, so a branch the file names says nothing there.
            if (branch is not null && source.ValueOf("branch")?.AsTyped is { } named && named != branch)
            {
                problems.Add($"it keeps cards on the branch {Quoted.Text(named)}, and the connection reads {NameOf(branch)}");
            }
        }

        private static List<string> FoldersOf(HeaderValue.Fields source, string folderOfTheWorkflow, string place, List<string> problems)
        {
            if (!source.Values.TryGetValue("paths", out var paths))
            {
                return [Below(folderOfTheWorkflow, FolderWithoutSources)!];
            }

            if (paths is not HeaderValue.Items { Values.Count: > 0 } items || !items.Values.All(path => path is HeaderValue.Text { Value.Length: > 0 }))
            {
                problems.Add("`paths` is not a list of folders");
                return [];
            }

            List<string> folders = [];
            foreach (var written in items.Values.Cast<HeaderValue.Text>().Select(path => path.Value))
            {
                if (Below(folderOfTheWorkflow, written) is { } folder)
                {
                    folders.Add(folder);
                }
                else
                {
                    problems.Add($"the folder {Quoted.Text(written)} is outside {place}");
                }
            }

            return folders;
        }

        /// <summary>The folder a path means when it starts at the workflow file, or nothing when it leaves the repository or the connected folder.</summary>
        private static string? Below(string start, string path)
        {
            if (path.StartsWith('/'))
            {
                return null;
            }

            List<string> steps = [.. start.Split('/', StringSplitOptions.RemoveEmptyEntries)];
            foreach (var step in path.Split('/', StringSplitOptions.RemoveEmptyEntries).Where(step => step != "."))
            {
                if (step != "..")
                {
                    steps.Add(step);
                }
                else if (steps.Count > 0)
                {
                    steps.RemoveAt(steps.Count - 1);
                }
                else
                {
                    return null;
                }
            }

            return string.Join('/', steps);
        }
    }
}
