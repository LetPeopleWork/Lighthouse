using Lighthouse.Backend.Tests.TestHelpers;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Moq;
using NUnit.Framework;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Lighthouse.Backend.Tests.API.DTO
{
    /// <summary>
    /// A Portfolio's settings are saved by payloads written before the settings in them existed - the
    /// end-to-end helpers, the command line client, and whatever anyone has scripted against the API.
    /// Every one of those omits any field added since, so a field the server insists on is a field that
    /// turns a working payload into a 400, and the caller learns nothing about which one.
    ///
    /// The guard is deliberately blunt: it saves the payload with EVERY new field left out, rather than
    /// naming them, because the field that breaks the next caller is the one nobody thought to name.
    /// </summary>
    [TestFixture]
    public class PortfolioSettingDtoCompatibilityTest
    {
        // Case-insensitive because the controller's own binding is, and a payload that saves through the
        // route has to read the same way here or the guard is testing a stricter reader than the real one.
        private static readonly JsonSerializerOptions AsTheRouteReadsIt = new() { PropertyNameCaseInsensitive = true };

        private static readonly JsonSerializerOptions AsTheFormReadsIt = new(JsonSerializerDefaults.Web);

        /// <summary>
        /// The shape a client that predates every dependency setting sends: no dependency field, no ignore
        /// switch, and nothing else added since either.
        /// </summary>
        private const string WhatAnOlderClientSends = """
            {
              "id": 0,
              "name": "Platform",
              "workItemTypes": ["Epic"],
              "toDoStates": ["New"],
              "doingStates": ["Active"],
              "doneStates": ["Done"],
              "overrideRealChildCountStates": [],
              "dataRetrievalValue": "[System.WorkItemType] = 'Epic'",
              "usePercentileToCalculateDefaultAmountOfWorkItems": false,
              "defaultWorkItemPercentile": 85,
              "percentileHistoryInDays": 90,
              "defaultAmountOfWorkItemsPerFeature": 10,
              "owningTeam": null,
              "workTrackingSystemConnectionId": 1,
              "serviceLevelExpectationProbability": 80,
              "serviceLevelExpectationRange": 25,
              "systemWIPLimit": 2,
              "stalenessThresholdDays": 0,
              "blockedStalenessThresholdDays": 0,
              "doneItemsCutoffDays": 365,
              "stateMappings": [],
              "cycleTimeDefinitions": [],
              "waitStates": [],
              "estimationCategoryValues": [],
              "involvedTeams": []
            }
            """;

        [Test]
        public void APayloadFromBeforeTheseSettingsExisted_IsStillAccepted()
        {
            Assert.DoesNotThrow(() => Deserialize(),
                "A field the server requires is a field that turns every saved payload into a 400.");
        }

        [Test]
        public void APayloadThatSaysNothingAboutDependencies_LeavesThePortfolioActingOnThem()
        {
            var portfolio = new Portfolio { Name = "Platform" };

            portfolio.OnAConnectionWithoutDefaults().SyncWithPortfolioSettings(Deserialize(), Mock.Of<IUnitReader>());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(portfolio.IgnoreDependencies, Is.False,
                    "Saying nothing has to mean what a Portfolio did before the setting was there.");
                Assert.That(portfolio.OnAConnectionWithoutDefaults().DependencyOverrideAdditionalFieldDefinitionId, Is.Null);
            }
        }

        [Test]
        public void APayloadThatDoesSayWhatItWants_IsTakenAtItsWord()
        {
            var portfolio = new Portfolio { Name = "Platform" };
            var settings = Deserialize();
            settings.IgnoreDependencies = true;
            settings.DependencyOverrideAdditionalFieldDefinitionId = 7;

            portfolio.OnAConnectionWithoutDefaults().SyncWithPortfolioSettings(settings, Mock.Of<IUnitReader>());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(portfolio.IgnoreDependencies, Is.True);
                Assert.That(portfolio.OnAConnectionWithoutDefaults().DependencyOverrideAdditionalFieldDefinitionId, Is.EqualTo(7));
            }
        }

        /// <summary>
        /// Every combination of what the Portfolio holds and what a save says about default Feature sizing.
        /// A payload that never heard of the switch must leave it where it was; only a payload that names it
        /// moves it. A Portfolio nobody has saved yet holds the switch off, so a new Portfolio created by an
        /// older client starts off and one that names the switch keeps what it names.
        /// </summary>
        [Test]
        [TestCase(null, null, false)]
        [TestCase(null, true, true)]
        [TestCase(null, false, false)]
        [TestCase(true, null, true)]
        [TestCase(false, null, false)]
        [TestCase(true, false, false)]
        [TestCase(false, true, true)]
        [TestCase(true, true, true)]
        [TestCase(false, false, false)]
        public void TheDefaultFeatureSizingSwitchAfterASave_FollowsTheWireValueWhenPresentAndTheStoredValueWhenAbsent(bool? heldBefore, bool? sentNow, bool heldAfter)
        {
            var portfolio = new Portfolio { Name = "Platform" };
            if (heldBefore is not null)
            {
                portfolio.OnAConnectionWithoutDefaults().SyncWithPortfolioSettings(Deserialize(AsSentBy(heldBefore)), Mock.Of<IUnitReader>());
            }

            portfolio.OnAConnectionWithoutDefaults().SyncWithPortfolioSettings(Deserialize(AsSentBy(sentNow)), Mock.Of<IUnitReader>());

            Assert.That(TheSwitchTheSettingsFormReads(portfolio), Is.EqualTo(heldAfter),
                $"After a save that {(sentNow is null ? "does not mention" : $"sends {sentNow}")} infersDefaultFeatureSize on a Portfolio that held {(heldBefore?.ToString() ?? "nothing yet")}, "
                + $"the switch should read {heldAfter}, because only an explicit value may move it. Keep the stored value when the field is absent, and start a new Portfolio off.");
        }

        private static PortfolioSettingDto Deserialize()
            => JsonSerializer.Deserialize<PortfolioSettingDto>(WhatAnOlderClientSends, AsTheRouteReadsIt)!;

        private static PortfolioSettingDto Deserialize(string payload)
            => JsonSerializer.Deserialize<PortfolioSettingDto>(payload, AsTheRouteReadsIt)!;

        private static string AsSentBy(bool? infersDefaultFeatureSize)
        {
            var payload = JsonNode.Parse(WhatAnOlderClientSends)!.AsObject();
            if (infersDefaultFeatureSize is not null)
            {
                payload["infersDefaultFeatureSize"] = infersDefaultFeatureSize;
            }

            return payload.ToJsonString();
        }

        private static bool? TheSwitchTheSettingsFormReads(Portfolio portfolio)
            => JsonSerializer.SerializeToNode(UnitSettingsForms.PortfolioSetting(portfolio.OnAConnectionWithoutDefaults(), Feature.LeafUnitIdsOf([]), UnitNames.None), AsTheFormReadsIt)!["infersDefaultFeatureSize"]?.GetValue<bool>();
    }
}
