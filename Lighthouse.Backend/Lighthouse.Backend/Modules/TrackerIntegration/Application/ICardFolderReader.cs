using Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Application
{
    /// <summary>Reads the headers of the markdown files in a folder of this machine, as they are now. It changes nothing there.</summary>
    public interface ICardFolderReader
    {
        /// <param name="folder">The full path of the folder to read.</param>
        /// <param name="allowedFolder">The allowed folder it is in. This one may be a link; no part of the path below it may be.</param>
        /// <param name="cancellationToken">Stops the question, also while the disk is silent.</param>
        Task<FolderAccess> AccessTo(string folder, string allowedFolder, CancellationToken cancellationToken);

        /// <summary>Every markdown file in the folder and below it, with its path from there.</summary>
        /// <exception cref="WorkTrackingReadException">The folder could not be read. The message is for the person who set it up.</exception>
        Task<IReadOnlyList<CardFile>> ReadAsync(string folder, CancellationToken cancellationToken);
    }
}
