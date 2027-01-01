using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>Reads cards from a folder on the disk. It only reads: nothing is ever written there.</summary>
    public sealed class CardFolderReader(CardRepositoryReadSettings settings, TimeProvider clock) : ICardFolderReader
    {
        public Task<FolderAccess> AccessTo(string folder, string allowedFolder, CancellationToken cancellationToken)
            => throw new NotImplementedException($"{folder} in {allowedFolder} is not looked at within {settings.LongestTime} by {clock} yet.");

        public Task<IReadOnlyList<CardFile>> ReadAsync(string folder, CancellationToken cancellationToken)
            => throw new NotImplementedException($"{folder} is not read within {settings.LongestTime} by {clock} yet.");
    }
}
