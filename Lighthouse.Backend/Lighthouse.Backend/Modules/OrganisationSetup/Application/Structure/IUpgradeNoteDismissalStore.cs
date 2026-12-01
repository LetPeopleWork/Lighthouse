namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure
{
    public interface IUpgradeNoteDismissalStore
    {
        /// <summary>Stores the dismissal of a type line once for every admin; false when the pair was dismissed already, in any case.</summary>
        Task<bool> Dismiss(int connectionId, string type, CancellationToken cancellationToken);

        Task<IReadOnlyList<(int ConnectionId, string Type)>> All(CancellationToken cancellationToken);
    }
}
