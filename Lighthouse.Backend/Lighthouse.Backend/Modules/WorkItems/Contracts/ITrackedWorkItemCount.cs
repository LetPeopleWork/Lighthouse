namespace Lighthouse.Backend.Modules.WorkItems.Contracts
{
    /// <summary>
    /// Says how many of a Team's Work Items the current scope holds, whatever their state and whether they are stored yet.
    /// A refresh of the Team reports this as its item count, which is not the number stored.
    /// </summary>
    public interface ITrackedWorkItemCount
    {
        int OfTeam(int teamId);
    }
}
