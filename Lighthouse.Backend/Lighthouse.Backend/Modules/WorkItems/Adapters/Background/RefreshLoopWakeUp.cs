using Lighthouse.Backend.Modules.WorkItems.Application.Refresh;

namespace Lighthouse.Backend.Modules.WorkItems.Adapters.Background
{
    public sealed class RefreshLoopWakeUp : IRefreshLoopWakeUp
    {
        private TaskCompletionSource next = NewWakeUp();

        /// <summary>Completes on the next release. The loop takes it before it reads the values, so a save during a check still wakes it.</summary>
        public Task Next => Volatile.Read(ref next).Task;

        public void Release() => Interlocked.Exchange(ref next, NewWakeUp()).TrySetResult();

        private static TaskCompletionSource NewWakeUp() => new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}
