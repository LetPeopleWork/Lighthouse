using System.Security.Claims;
using Lighthouse.Backend.API;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Tests.TestDoubles;
using Moq;
using static Lighthouse.Backend.Tests.Acceptance.SystemWideAccess.SystemWideAccessScenario;
using SystemWideAccessScenario = Lighthouse.Backend.Tests.Acceptance.SystemWideAccess.SystemWideAccessScenario;

namespace Lighthouse.Backend.Tests.Modules.Access.Application
{
    [TestFixture]
    public class UnitsOpenToReaderLookupTest
    {
        private static readonly string[] AtlasAndComet = ["Atlas", "Comet"];

        private static readonly string[] OnlyZenith = ["Zenith"];

        [Test]
        public async Task With_no_Team_left_every_stored_name_is_shown_while_access_rules_are_off()
        {
            var rulesAreOff = Mock.Of<IRbacAdministrationService>(rights =>
                rights.GetReadableTeamIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()) == Task.FromResult<IReadOnlyList<int>>(Array.Empty<int>()));

            var shown = await new UnitsOpenToReaderLookup(rulesAreOff, TheTeamsStillStored()).AmongStoredLeafUnitNames(new ClaimsPrincipal(), AtlasAndComet, CancellationToken.None);

            Assert.That(shown, Is.EquivalentTo(AtlasAndComet));
        }

        [Test]
        public async Task With_no_Team_left_every_stored_name_is_shown_to_a_System_Admin_and_none_to_a_reader_or_a_key_the_access_rules_limit()
        {
            using var access = new SystemWideAccessScenario();
            await access.AlexAddsViewerOnAllFor(TeamReaders);
            var keyOfTheAdmin = access.AKeyIsStoredFor(Alex, (UserRole.Viewer, PermissionScopeType.Team, TeamZenith));

            var toTheAdmin = await access.StoredTeamNamesShownTo(SignedIn(Alex), TheTeamsStillStored(), AtlasAndComet);
            var toAReaderOfEveryTeam = await access.StoredTeamNamesShownTo(Noor_SignedIn(), TheTeamsStillStored(), AtlasAndComet);
            var toTheLimitedKeyOfTheAdmin = await access.StoredTeamNamesShownTo(TheKey(Alex, keyOfTheAdmin), TheTeamsStillStored(), AtlasAndComet);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(toTheAdmin, Is.EquivalentTo(AtlasAndComet), "nothing limits a System Admin");
                Assert.That(toAReaderOfEveryTeam, Is.Empty, "a Viewer is limited by the access rules, however many Teams they reach");
                Assert.That(toTheLimitedKeyOfTheAdmin, Is.Empty, "a key never shows more than its own limit");
            }
        }

        [Test]
        public async Task A_reader_the_access_rules_limit_is_not_shown_the_name_of_a_Team_that_is_gone_even_while_they_read_every_Team_left()
        {
            using var access = new SystemWideAccessScenario();
            await access.AlexAddsViewerOnAllFor(TeamReaders);

            var shown = await access.StoredTeamNamesShownTo(Noor_SignedIn(), TheTeamsStillStored((TeamZenith, "Zenith")), ["Zenith", "Comet"]);

            Assert.That(shown, Is.EquivalentTo(OnlyZenith));
        }

        [Test]
        public async Task An_answer_without_units_asks_for_no_rights()
        {
            var rights = new Mock<IRbacAdministrationService>(MockBehavior.Strict);

            var openToReader = await new UnitsOpenToReaderLookup(rights.Object, UnitsOfTheTeams.Of([])).For(new ClaimsPrincipal(), [], [], CancellationToken.None);

            Assert.That(openToReader.NamesOfTeams([TeamZenith]), Is.Empty);
        }

        [Test]
        public async Task An_answer_without_stored_Team_names_asks_for_no_rights()
        {
            var rights = new Mock<IRbacAdministrationService>(MockBehavior.Strict);

            var shown = await new UnitsOpenToReaderLookup(rights.Object, TheTeamsStillStored((TeamZenith, "Zenith"))).AmongStoredLeafUnitNames(new ClaimsPrincipal(), [], CancellationToken.None);

            Assert.That(shown, Is.Empty);
        }

        private static IUnitReader TheTeamsStillStored(params (int Id, string Name)[] teams)
            => Mock.Of<IUnitReader>(units => units.AllUnitNamesAndCutoffs() == teams.Select(team => new UnitNameAndCutoff(UnitId.ForTeam(team.Id), team.Name, 0)).ToList());
    }
}
