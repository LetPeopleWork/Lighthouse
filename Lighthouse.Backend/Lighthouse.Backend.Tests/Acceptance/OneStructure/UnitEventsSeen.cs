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
    /// <summary>What Organisation set-up announced, in the order it did.</summary>
    internal sealed class UnitEventsSeen : IDomainEventHandler<UnitCreated>, IDomainEventHandler<UnitDeleted>
    {
        private readonly List<string> announcements = [];

        private readonly Lock guard = new();

        public IReadOnlyList<string> Announcements
        {
            get
            {
                lock (guard)
                {
                    return [.. announcements];
                }
            }
        }

        public void Forget()
        {
            lock (guard)
            {
                announcements.Clear();
            }
        }

        public Task HandleAsync(UnitCreated domainEvent, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(domainEvent);
            Note($"created {domainEvent.Unit}");
            return Task.CompletedTask;
        }

        public Task HandleAsync(UnitDeleted domainEvent, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(domainEvent);
            ArgumentNullException.ThrowIfNull(domainEvent.UnitsThatReferencedIt);
            var referredBy = domainEvent.UnitsThatReferencedIt.OrderBy(unit => unit.Level, StringComparer.Ordinal).ThenBy(unit => unit.Number);
            Note($"deleted {domainEvent.Unit} referred to by [{string.Join(", ", referredBy)}]");
            return Task.CompletedTask;
        }

        private void Note(string announcement)
        {
            lock (guard)
            {
                announcements.Add(announcement);
            }
        }
    }
}
