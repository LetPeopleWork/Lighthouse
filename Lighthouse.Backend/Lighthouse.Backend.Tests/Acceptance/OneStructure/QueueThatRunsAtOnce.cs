using Lighthouse.Backend.Models;
using Lighthouse.Backend.Platform.UpdateQueue;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Acceptance.OneStructure
{
    /// <summary>
    /// The product's queue runs each update in a scope of its own and the caller of an awaited update continues once
    /// it is done. This one runs it at once, in a fresh scope of the scenario's container, and lets whatever it throws
    /// reach the caller. Two callers run their updates side by side, as two requests do. The container is built after
    /// the queue is registered, so it is handed over once it exists.
    ///
    /// Like the product's queue, an update asked for while the same update runs is not started beside it: the newest
    /// request is kept and runs once when the running one is done, however often it was asked for meanwhile.
    /// Every update it takes is noted, by its kind and id, in the timeline a scenario hands it.
    /// </summary>
    internal sealed class QueueThatRunsAtOnce : IUpdateQueueService
    {
        private readonly Lock guard = new();

        private readonly HashSet<UpdateKey> running = [];

        private readonly Dictionary<UpdateKey, Func<IServiceProvider, Task>> followUps = [];

        private Func<IServiceScope>? newScope;

        private UnitEventsSeen? timeline;

        public void RunIn(Func<IServiceScope> scopes) => newScope = scopes;

        public void NoteIn(UnitEventsSeen seen) => timeline = seen;

        public void EnqueueUpdate(UpdateType updateType, int id, Func<IServiceProvider, Task> updateTask)
            => EnqueueAndAwaitAsync(updateType, id, updateTask).GetAwaiter().GetResult();

        public async Task EnqueueAndAwaitAsync(UpdateType updateType, int id, Func<IServiceProvider, Task> updateTask, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(updateTask);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);
            var scopes = newScope ?? throw new InvalidOperationException("An update was queued before the scenario's container existed.");
            var key = new UpdateKey(updateType, id);

            timeline?.QueueTook($"{updateType} {id}");

            lock (guard)
            {
                if (!running.Add(key))
                {
                    followUps[key] = updateTask;
                    return;
                }
            }

            try
            {
                var next = updateTask;

                while (next != null)
                {
                    using (var scope = scopes())
                    {
                        await next(scope.ServiceProvider);
                    }

                    lock (guard)
                    {
                        next = followUps.Remove(key, out var followUp) ? followUp : null;
                    }
                }
            }
            finally
            {
                lock (guard)
                {
                    running.Remove(key);
                    followUps.Remove(key);
                }
            }
        }

        public void HoldUntilQueuedWorkClears(UpdateKey heldFor, IReadOnlyCollection<UpdateKey> waitingOn, Action onQueuedWorkCleared)
            => throw new InvalidOperationException("Nothing in these scenarios waits for queued work: every update runs as soon as it is queued.");

        public bool IsHeld(UpdateKey heldFor) => false;

        public Task CancelAsync(UpdateKey key) => Task.CompletedTask;

        public Task CancelAllAsync() => Task.CompletedTask;

        public Task DrainAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
