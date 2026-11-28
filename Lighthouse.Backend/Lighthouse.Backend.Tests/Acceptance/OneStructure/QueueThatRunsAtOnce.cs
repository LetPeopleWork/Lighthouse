using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.FlowMetrics;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Tests.Integration.Containers;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.Acceptance.OneStructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.OrganisationSetup;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Implementation.Seeding;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Services.Interfaces.Update;
using Lighthouse.Backend.Services.Implementation.BackgroundServices.Update;
using Lighthouse.Backend.Tests.Architecture;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.OneStructure
{
    /// <summary>
    /// The product's queue runs each update in a scope of its own and the caller of an awaited update continues once
    /// it is done. This one runs it at once, in a fresh scope of the scenario's container, and lets whatever it throws
    /// reach the caller. Two callers run their updates side by side, as two requests do. The container is built after
    /// the queue is registered, so it is handed over once it exists.
    /// </summary>
    internal sealed class QueueThatRunsAtOnce : IUpdateQueueService
    {
        private Func<IServiceScope>? newScope;

        public void RunIn(Func<IServiceScope> scopes) => newScope = scopes;

        public void EnqueueUpdate(UpdateType updateType, int id, Func<IServiceProvider, Task> updateTask)
            => EnqueueAndAwaitAsync(updateType, id, updateTask).GetAwaiter().GetResult();

        public async Task EnqueueAndAwaitAsync(UpdateType updateType, int id, Func<IServiceProvider, Task> updateTask, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(updateTask);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);
            var scopes = newScope ?? throw new InvalidOperationException("An update was queued before the scenario's container existed.");

            using var scope = scopes();
            await updateTask(scope.ServiceProvider);
        }

        public void HoldUntilQueuedWorkClears(UpdateKey heldFor, IReadOnlyCollection<UpdateKey> waitingOn, Action onQueuedWorkCleared)
            => throw new InvalidOperationException("Creating or deleting a unit never waits for queued work.");

        public bool IsHeld(UpdateKey heldFor) => false;

        public Task CancelAsync(UpdateKey key) => Task.CompletedTask;

        public Task CancelAllAsync() => Task.CompletedTask;

        public Task DrainAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
