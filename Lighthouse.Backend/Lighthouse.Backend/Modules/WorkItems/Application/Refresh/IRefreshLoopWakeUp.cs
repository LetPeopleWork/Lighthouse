namespace Lighthouse.Backend.Modules.WorkItems.Application.Refresh
{
    /// <summary>Wakes the refresh loop, so it checks every unit at once instead of at its next check.</summary>
    public interface IRefreshLoopWakeUp
    {
        void Release();
    }
}
