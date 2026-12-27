using System.Security.Claims;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.TestHelpers
{
    /// <summary>What the reader of a test's answer may see by name, and the question for it as a test without rights of its own asks it.</summary>
    public static class OpenToTheReader
    {
        public static UnitsOpenToReader Nothing { get; } = Teams([]);

        public static UnitsOpenToReader Teams(IEnumerable<Team> readableTeams, params IEnumerable<int> readableUpperUnitIds)
            => new(readableUpperUnitIds.ToHashSet(), NamesOfTheTeams.Of(readableTeams));

        /// <summary>For a test that is not about rights: its reader may read every unit it is asked about.</summary>
        public static UnitsOpenToReaderLookup EveryUnitOf(IUnitReader units)
        {
            var rights = new Mock<IRbacAdministrationService>();
            rights.Setup(service => service.GetReadableTeamIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IEnumerable<int> asked, CancellationToken _) => [.. asked]);
            rights.Setup(service => service.GetReadableUpperUnitIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IEnumerable<int> asked, CancellationToken _) => [.. asked]);

            return new UnitsOpenToReaderLookup(rights.Object, units);
        }

        public static UnitsOpenToReaderLookup EveryUnitOf(IServiceProvider provider) => EveryUnitOf(provider.GetRequiredService<IUnitReader>());
    }
}
