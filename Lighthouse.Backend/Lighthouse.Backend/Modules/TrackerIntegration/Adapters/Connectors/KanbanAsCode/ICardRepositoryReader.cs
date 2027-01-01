namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>Reads the headers of the markdown files of a card repository as they are in the newest commit of one branch.</summary>
    public interface ICardRepositoryReader
    {
        /// <param name="address">Where the repository is, and the token for it.</param>
        /// <param name="branch">The branch to read, empty for the default branch of the repository.</param>
        /// <param name="cancellationToken">Stops the read, also while the server is silent.</param>
        /// <exception cref="KanbanAsCodeReadException">The repository could not be read. The message is for the person who set it up.</exception>
        Task<CardRepositoryFiles> ReadAsync(CardRepositoryAddress address, string branch, CancellationToken cancellationToken);
    }
}
