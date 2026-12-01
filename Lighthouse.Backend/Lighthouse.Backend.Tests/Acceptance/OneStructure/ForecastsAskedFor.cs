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
using Lighthouse.Backend.Services.Implementation.BackgroundServices.Update;
using Lighthouse.Backend.Tests.Architecture;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.OneStructure
{
    /// <summary>The Portfolios asked to refresh again; the refresh itself does not run here, and a Team asked for is not recorded.</summary>
    internal sealed class ForecastsAskedFor : IUnitRefresh
    {
        private readonly List<int> portfolios = [];

        private readonly Lock guard = new();

        public IReadOnlyList<int> Portfolios
        {
            get
            {
                lock (guard)
                {
                    return [.. portfolios];
                }
            }
        }

        public void TriggerUpdate(UnitId unit)
        {
            if (!unit.IsPortfolio)
            {
                return;
            }

            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(unit.Number);
            lock (guard)
            {
                portfolios.Add(unit.Number);
            }
        }
    }
}
