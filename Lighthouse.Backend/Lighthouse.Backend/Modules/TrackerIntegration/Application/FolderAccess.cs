namespace Lighthouse.Backend.Modules.TrackerIntegration.Application
{
    /// <summary>Whether Lighthouse can read a folder of this machine, and if not, why.</summary>
    public abstract record FolderAccess
    {
        private FolderAccess()
        {
        }

        public sealed record Readable : FolderAccess;

        public sealed record NotThere : FolderAccess;

        public sealed record NoRight : FolderAccess;

        /// <summary>The disk answered with an error, or not at all.</summary>
        public sealed record NotReached : FolderAccess;

        /// <param name="Link">The full path of the part that is a link.</param>
        public sealed record BehindALink(string Link) : FolderAccess;
    }
}
