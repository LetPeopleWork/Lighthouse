using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Adapters.GraphQl
{
    [TestFixture]
    public class ConnectionMappingChangeFieldsTest
    {
        private static readonly DbUpdateConcurrencyException AnotherSaveCameFirst = new("Another save came first.");

        private static IEnumerable<TestCaseData> ChangesAnotherSaveCanOvertake()
        {
            yield return Overtaken("removing an item type", fields => fields.RemoveItemType(4, 1, "Bug", "v1", [new UnitKey(1, 7)], MappingsThatAreOvertaken()));
            yield return Overtaken("saving the defaults of a level", fields => fields.SaveLevelDefaults(4, 1, new LevelDefaultsEditInput(StartUpdates: false), DefaultsThatAreOvertaken(), CancellationToken.None));
        }

        [TestCaseSource(nameof(ChangesAnotherSaveCanOvertake))]
        public async Task A_change_that_another_save_overtakes_is_refused_as_changed_meanwhile(Func<ConnectionMappingChangeFields, Task<SetUpPayload>> change)
        {
            var answer = await change(new ConnectionMappingChangeFields());

            Assert.That(answer.Refusal, Is.EqualTo(new SetUpRefusal(SetUpRefusalReason.ChangedMeanwhile, MappingSentences.ChangedMeanwhile)));
        }

        private static TestCaseData Overtaken(string change, Func<ConnectionMappingChangeFields, Task<SetUpPayload>> ask)
            => new TestCaseData(ask).SetName($"Refused_as_changed_meanwhile_when_another_save_overtakes_{change.Replace(' ', '_')}");

        private static IConnectionMappingAdministration MappingsThatAreOvertaken()
        {
            var mappings = new Mock<IConnectionMappingAdministration>();
            mappings.Setup(port => port.Remove(4, LevelId.Team, "Bug", "v1", It.IsAny<IReadOnlyList<UnitId>>())).ThrowsAsync(AnotherSaveCameFirst);
            return mappings.Object;
        }

        private static ILevelDefaultsAdministration DefaultsThatAreOvertaken()
        {
            var defaults = new Mock<ILevelDefaultsAdministration>();
            defaults.Setup(port => port.Set(4, LevelId.Team, It.IsAny<LevelDefaultsEdit>(), null, false, CancellationToken.None)).ThrowsAsync(AnotherSaveCameFirst);
            return defaults.Object;
        }
    }
}
