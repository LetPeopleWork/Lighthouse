using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Moq;

namespace Lighthouse.Backend.Tests.API.DTO
{
    /// <summary>
    /// Sets every settable property of a settings DTO to a value that is not its default, saves it onto a
    /// Team or Portfolio, and reads the DTO back. A property added to the DTO but forgotten in the
    /// Sync*With*Settings helper (or in the DTO's constructor) comes back as its default and fails here.
    /// </summary>
    [TestFixture]
    public class SettingsOwnerDtoRoundTripTest
    {
        private static readonly DateOnly Today = new(2026, 5, 1);

        private static readonly Dictionary<string, string> NotARoundTrippedSetting = new Dictionary<string, string>
        {
            [nameof(SettingsOwnerDtoBase.Id)] = "identity assigned by the database, not a setting",
            [nameof(SettingsOwnerDtoBase.ConcurrencyToken)] = "stamped by the database on save, not taken from the payload",
            [nameof(SettingsOwnerDtoBase.DataRetrievalSchema)] = "derived from the work tracking system of the connection",
            [nameof(TeamSettingDto.Refinement)] = "kept only for states that are in the To Do or Doing lists, so an arbitrary value cannot round-trip",
            [nameof(PortfolioSettingDto.InvolvedTeams)] = "derived from the Features of the Portfolio, never stored from the payload",
            [nameof(TeamSettingDto.AutomaticallyAdjustFeatureWIP)] = "the auto-adjust is gone: still accepted from clients released apart, ignored on save and always read back false",
            [nameof(SettingsOwnerDtoBase.ParentOverrideAdditionalFieldDefinitionId)] = "read back as the first field of ParentSources, and a save that sends the list ignores it",
        };

        [Test]
        public async Task EverySettingOfATeamSurvivesBeingSavedAndReadBack()
        {
            var sent = Populated(new TeamSettingDto());
            var team = new Team();
            var capacities = LeafCapacityFromTheTeam.OfNoTeam;

            team.OnAConnectionWithoutDefaults().SyncTeamWithTeamSettings(sent);
            await capacities.Stage(UnitId.ForTeam(team.Id), sent.RequestedCapacity(), CancellationToken.None);
            var received = new TeamSettingDto(team.OnAConnectionWithoutDefaults(), await capacities.ForTeam(UnitId.ForTeam(team.Id), CancellationToken.None), Today, refinement: null);

            AssertEverySettingCameBack(sent, received);
        }

        [Test]
        public async Task EverySettingOfAPortfolioSurvivesBeingSavedAndReadBack()
        {
            var owningTeam = new Team { Id = 33, Name = "Owner" };
            var teamRepository = new Mock<IUnitReader>();
            teamRepository.Setup(repository => repository.FindTeam(owningTeam.Id)).Returns(owningTeam);

            var sent = Populated(new PortfolioSettingDto());
            var portfolio = new Portfolio();

            var sizeGuesses = new SizeGuessesHeldInMemory();

            portfolio.OnAConnectionWithoutDefaults().SyncWithPortfolioSettings(sent, teamRepository.Object);
            await sizeGuesses.TakeTheSettings(portfolio, sent);
            var received = new PortfolioSettingDto(portfolio.OnAConnectionWithoutDefaults(), await sizeGuesses.For(portfolio, CancellationToken.None), Feature.LeafUnitIdsOf([]), OpenToTheReader.Teams([owningTeam]));

            AssertEverySettingCameBack(sent, received);
        }

        private static T Populated<T>(T dto) where T : SettingsOwnerDtoBase
        {
            var ordinal = 0;
            foreach (var property in SettableProperties(typeof(T)))
            {
                ordinal++;
                property.SetValue(dto, NonDefaultValueFor(property, ordinal));
            }

            return dto;
        }

        private static void AssertEverySettingCameBack(SettingsOwnerDtoBase sent, SettingsOwnerDtoBase received)
        {
            var lost = SettableProperties(sent.GetType())
                .Where(property => Describe(property.GetValue(sent)) != Describe(property.GetValue(received)))
                .Select(property => $"{property.Name} (sent {Describe(property.GetValue(sent))}, read back {Describe(property.GetValue(received))})")
                .ToList();

            Assert.That(
                lost,
                Is.Empty,
                "A setting the DTO carries does not survive a save. Copy it in the Sync*With*Settings helper and in the DTO constructor, " +
                "or, if it is genuinely not a setting taken from the payload, list it in NotARoundTrippedSetting with the reason. Lost: " +
                string.Join("; ", lost));
        }

        private static IEnumerable<PropertyInfo> SettableProperties(Type dtoType)
            => dtoType.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(property => property.SetMethod is { IsPublic: true })
                .Where(property => !NotARoundTrippedSetting.ContainsKey(property.Name))
                .OrderBy(property => property.Name, StringComparer.Ordinal);

        private static object? NonDefaultValueFor(PropertyInfo property, int ordinal)
        {
            var type = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;

            if (type == typeof(int))
            {
                return 10 + ordinal;
            }

            if (type == typeof(bool))
            {
                return true;
            }

            if (type == typeof(string))
            {
                return $"{property.Name}-value";
            }

            if (type == typeof(DateTime))
            {
                return new DateTime(2026, 3, 1 + ordinal, 0, 0, 0, DateTimeKind.Utc);
            }

            if (type == typeof(SettingSource))
            {
                return SettingSource.Own;
            }

            if (type == typeof(List<string>))
            {
                return new List<string> { $"{property.Name}-first", $"{property.Name}-second" };
            }

            if (type == typeof(List<StateMappingDto>))
            {
                return new List<StateMappingDto> { new() { Name = "Mapped", States = ["Review", "Testing"] } };
            }

            if (type == typeof(List<CycleTimeDefinitionDto>))
            {
                return new List<CycleTimeDefinitionDto> { new() { Id = 1, Name = "Lead", StartState = "Review", EndState = "Testing" } };
            }

            if (type == typeof(List<ParentSourceEntryDto?>))
            {
                return new List<ParentSourceEntryDto?>
                {
                    new() { Kind = ParentSourceKind.TrackerParent },
                    new() { Kind = ParentSourceKind.AdditionalField, AdditionalFieldDefinitionId = 10 + ordinal },
                };
            }

            if (type == typeof(EntityReferenceDto))
            {
                return new EntityReferenceDto(33, "Owner");
            }

            throw new NotSupportedException(
                $"{property.DeclaringType!.Name}.{property.Name} has the type {property.PropertyType.Name}, which this test cannot fill. " +
                "Teach NonDefaultValueFor the type, or list the property in NotARoundTrippedSetting with the reason.");
        }

        private static string Describe(object? value) => value switch
        {
            List<CycleTimeDefinitionDto> definitions => JsonSerializer.Serialize(
                definitions.Select(definition => new { definition.Id, definition.Name, definition.StartState, definition.EndState })),
            _ => JsonSerializer.Serialize(value),
        };

        private const int TheDependencyDefault = 31;

        private const int TheSizeDefault = 32;

        private const int TheFeatureOwnerDefault = 33;

        private const int TheOwnDependencyField = 41;

        private const int TheOwnSizeField = 42;

        private const int TheOwnFeatureOwnerField = 43;

        private static Portfolio APortfolioOnAConnectionWithAFieldDefaultForEverySetting(bool owning)
        {
            var connection = new WorkTrackingSystemConnection
            {
                Id = 1,
                ParentOverrideForPortfolios = 21,
                DependencyFieldForPortfolios = TheDependencyDefault,
                SizeEstimateFieldForPortfolios = TheSizeDefault,
                FeatureOwnerFieldForPortfolios = TheFeatureOwnerDefault,
            };
            foreach (var (id, name) in new[] { (21, "Parent Link"), (TheDependencyDefault, "Release Train"), (TheSizeDefault, "Story Points"), (TheFeatureOwnerDefault, "Product Lead"),
                                               (TheOwnDependencyField, "Blocked By"), (TheOwnSizeField, "T-Shirt Size"), (TheOwnFeatureOwnerField, "Product Owner") })
            {
                connection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = id, DisplayName = name, Reference = $"customfield_{id}" });
            }

            var portfolio = new Portfolio { Name = "Card Issuing", StoredOn = connection, WorkTrackingSystemConnectionId = 1 };
            if (owning)
            {
                portfolio.OwnDependencyField(TheOwnDependencyField);
                portfolio.OwnSizeEstimateField(TheOwnSizeField);
                portfolio.OwnFeatureOwnerField(TheOwnFeatureOwnerField);
            }

            return portfolio;
        }

        [TestCase(false, "dependencyField", "Release Train", TheDependencyDefault, "ConnectionDefault")]
        [TestCase(true, "dependencyField", "Release Train", TheOwnDependencyField, "Own")]
        [TestCase(false, "sizeEstimate", "Story Points", TheSizeDefault, "ConnectionDefault")]
        [TestCase(true, "sizeEstimate", "Story Points", TheOwnSizeField, "Own")]
        [TestCase(false, "featureOwner", "Product Lead", TheFeatureOwnerDefault, "ConnectionDefault")]
        [TestCase(true, "featureOwner", "Product Lead", TheOwnFeatureOwnerField, "Own")]
        public void A_Portfolios_settings_page_names_the_default_of_each_field_setting_and_not_a_neighbours(bool owning, string member, string defaultName, int reads, string source)
        {
            var page = JsonSerializer.SerializeToNode(UnitSettingsForms.PortfolioSetting(APortfolioOnAConnectionWithAFieldDefaultForEverySetting(owning).OnItsConnection(), [], OpenToTheReader.Nothing), AsTheWireSendsIt).AsObject();
            var effectiveId = member == "dependencyField" ? "dependencyOverrideAdditionalFieldDefinitionId" : $"{member}AdditionalFieldDefinitionId";

            using (Assert.EnterMultipleScope())
            {
                Assert.That(page[$"{member}Source"]?.ToString(), Is.EqualTo(source));
                Assert.That(page[$"{member}DefaultName"]?.ToString(), Is.EqualTo(defaultName));
                Assert.That(page[effectiveId]?.GetValue<int>(), Is.EqualTo(reads));
            }
        }

        private const int TheTeamsParentDefault = 51;

        private const int TheOwnParentField = 52;

        // The connection's Teams' default names Caused by and its Portfolios' default names nothing.
        [TestCase(false, "ConnectionDefault", null, null)]
        [TestCase(true, "Own", null, TheOwnParentField)]
        public void A_Portfolios_settings_page_names_the_Portfolios_Parent_default_and_never_the_Teams(bool owning, string source, string? defaultName, int? reads)
        {
            var connection = new WorkTrackingSystemConnection { Id = 1, ParentOverrideForTeams = TheTeamsParentDefault };
            foreach (var (id, name) in new[] { (TheTeamsParentDefault, "Caused by"), (TheOwnParentField, "Parent Link") })
            {
                connection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = id, DisplayName = name, Reference = $"customfield_{id}" });
            }

            var portfolio = new Portfolio { Name = "Card Issuing", StoredOn = connection, WorkTrackingSystemConnectionId = 1 };
            if (owning)
            {
                portfolio.OwnParentOverride(TheOwnParentField);
            }

            var page = JsonSerializer.SerializeToNode(UnitSettingsForms.PortfolioSetting(portfolio.OnItsConnection(), Feature.LeafUnitIdsOf([]), OpenToTheReader.Nothing), AsTheWireSendsIt)!.AsObject();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(page["parentOverrideSource"]?.ToString(), Is.EqualTo(source));
                Assert.That(page["parentOverrideDefaultName"]?.ToString(), Is.EqualTo(defaultName));
                Assert.That(page["parentOverrideAdditionalFieldDefinitionId"]?.GetValue<int?>(), Is.EqualTo(reads));
            }
        }

        [Test]
        public void The_settings_page_of_a_leaf_unit_names_the_Parent_default_it_follows_and_the_tracker_it_is_set_on()
        {
            var connection = new WorkTrackingSystemConnection { Id = 1, WorkTrackingSystem = WorkTrackingSystems.ServiceNow, ParentOverrideForTeams = TheTeamsParentDefault };
            connection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = TheTeamsParentDefault, DisplayName = "Caused by", Reference = "caused_by" });
            var leafUnit = new Team { Name = "Fraud Signals", StoredOn = connection, WorkTrackingSystemConnectionId = 1 };

            var page = JsonSerializer.SerializeToNode(UnitSettingsForms.TeamSetting(leafUnit.OnItsConnection(), TestToday.Ambient), AsTheWireSendsIt)!.AsObject();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(page["parentOverrideSource"]?.ToString(), Is.EqualTo("ConnectionDefault"));
                Assert.That(page["parentOverrideDefaultName"]?.ToString(), Is.EqualTo("Caused by"));
                Assert.That(page["parentOverrideAdditionalFieldDefinitionId"]?.GetValue<int?>(), Is.EqualTo(TheTeamsParentDefault));
                Assert.That(page["workTrackingSystem"]?.ToString(), Is.EqualTo("ServiceNow"));
            }
        }

        [Test]
        public void A_connections_page_offers_the_Portfolios_field_defaults_by_name_and_never_Ignore_Dependencies()
        {
            var connection = new WorkTrackingSystemConnection { Id = 1, Name = "Jira DC – Payments", WorkTrackingSystem = WorkTrackingSystems.Jira, DependencyFieldForPortfolios = TheDependencyDefault };
            var page = JsonSerializer.SerializeToNode(new WorkTrackingSystemConnectionDto(connection), AsTheWireSendsIt)!.AsObject();
            var offered = page["supportedDefaults"]!.AsArray().Select(name => name!.ToString()).ToList();
            var defaults = page["defaults"]!.AsObject();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(offered, Does.Contain("dependencyFieldForPortfolios").And.Contain("sizeEstimateFieldForPortfolios").And.Contain("featureOwnerFieldForPortfolios"));
                Assert.That(offered, Has.None.Contain("ignoreDependencies").And.None.Contain("owningTeam"));
                Assert.That(defaults["dependencyFieldForPortfolios"]?.GetValue<int>(), Is.EqualTo(TheDependencyDefault));
                Assert.That(defaults.ContainsKey("ignoreDependenciesForPortfolios"), Is.False);
            }
        }

        private static readonly JsonSerializerOptions AsTheWireSendsIt = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    }
}
