namespace Lighthouse.Backend.Modules.TrackerIntegration.Application
{
    /// <summary>Whether Lighthouse may read a folder, or may be allowed to.</summary>
    public abstract record AllowedFolderVerdict
    {
        private AllowedFolderVerdict()
        {
        }

        /// <param name="Folder">The full path, with every <c>..</c> worked out.</param>
        public sealed record Allowed(string Folder) : AllowedFolderVerdict;

        /// <param name="Message">The sentence for the person who entered the folder or set up the connection.</param>
        public sealed record Refused(string Message) : AllowedFolderVerdict;
    }
}
