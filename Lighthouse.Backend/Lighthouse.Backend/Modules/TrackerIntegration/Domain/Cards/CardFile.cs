namespace Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards
{
    /// <summary>A markdown file of a card repository. Its path starts at the root of the repository, with <c>/</c> between the folders.</summary>
    public sealed record CardFile(string Path, CardHeader Header)
    {
        public const string Extension = ".md";

        public string Name => Path[(Path.LastIndexOf('/') + 1)..];

        /// <summary>The path of the folder the file is in, empty for the root of the repository.</summary>
        public string Folder => FolderOf(Path);

        public static string FolderOf(string path) => path[..Math.Max(path.LastIndexOf('/'), 0)];

        /// <summary>A file names an item when its name is the ID, or begins with the ID and a hyphen.</summary>
        public bool Names(string id)
        {
            var name = Name.EndsWith(Extension, StringComparison.Ordinal) ? Name[..^Extension.Length] : Name;
            return name.StartsWith(id, StringComparison.Ordinal) && (name.Length == id.Length || name[id.Length] == '-');
        }
    }
}
