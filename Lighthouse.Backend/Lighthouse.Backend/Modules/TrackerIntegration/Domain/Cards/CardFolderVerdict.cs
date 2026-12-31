namespace Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards
{
    /// <summary>Whether every folder a workflow file names holds a card.</summary>
    public abstract record CardFolderVerdict
    {
        private CardFolderVerdict()
        {
        }

        public sealed record Read(CardFolder Folder) : CardFolderVerdict;

        /// <summary>A folder is missing or empty. It would look as if every card had been deleted, so nothing is read at all.</summary>
        public sealed record Refused(string Message) : CardFolderVerdict;
    }
}
