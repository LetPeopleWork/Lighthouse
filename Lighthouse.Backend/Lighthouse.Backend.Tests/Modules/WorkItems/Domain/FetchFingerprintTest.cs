using Lighthouse.Backend.Models;
using Lighthouse.Backend.Tests.TestHelpers;
using Lighthouse.Backend.Modules.WorkItems.Domain;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Domain
{
    /// <summary>
    /// The fingerprint decides whether the next cycle downloads everything, so the two failure modes it
    /// has to be tested against are opposites: too sensitive means every cycle is full again and delta
    /// updates buy nothing, too blunt means delta serves stale records with
    /// every other test still green.
    /// </summary>
    public class FetchFingerprintTest
    {
        [Test]
        public void For_ATeam_ReturnsAFingerprint()
        {
            var fingerprint = FetchFingerprint.For(ATeam());

            Assert.That(fingerprint, Is.Not.Empty);
        }

        [Test]
        public void For_APortfolio_ReturnsAFingerprint()
        {
            var fingerprint = FetchFingerprint.For(APortfolio());

            Assert.That(fingerprint, Is.Not.Empty);
        }

        /// <summary>
        /// The column is <c>string?</c> with no declared length, so the output has to be a digest rather
        /// than the rendered input - a portfolio with a long query would otherwise write an unbounded row.
        /// </summary>
        [Test]
        public void For_AnOwnerWithAVerboseQuery_StaysAsShortAsAnyOtherOwner()
        {
            var terse = APortfolio();
            var verbose = APortfolio();
            verbose.DataRetrievalValue = new string('x', 5000);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(FetchFingerprint.For(verbose), Has.Length.EqualTo(FetchFingerprint.For(terse).Length));
                Assert.That(FetchFingerprint.For(verbose), Has.Length.LessThanOrEqualTo(64));
            }
        }

        /// <summary>
        /// Two structurally identical owners are the same fetch. A digest over object identity would pass
        /// every "changes the hash" case below and fail only here.
        /// </summary>
        [Test]
        public void For_TwoSeparatelyBuiltButIdenticalOwners_ProducesTheSameFingerprint()
        {
            var onePortfolio = APortfolio();
            var anIdenticalPortfolio = APortfolio();

            Assert.That(FetchFingerprint.For(onePortfolio), Is.EqualTo(FetchFingerprint.For(anIdenticalPortfolio)));
        }

        /// <summary>
        /// Order carries no meaning in any of these collections, and EF hands them back in
        /// whatever order the query produced - so an order-sensitive hash would make cycles full at random.
        /// </summary>
        [Test]
        public void For_EveryCollectionReversed_ProducesTheSameFingerprint()
        {
            Assert.That(
                FetchFingerprint.For(APortfolio(everyCollectionReversed: true)),
                Is.EqualTo(FetchFingerprint.For(APortfolio())));
        }

        [TestCaseSource(nameof(EveryRegisteredProperty))]
        public void For_ARegisteredPropertyChanges_ProducesADifferentFingerprint(string property, Action<Portfolio> anOperatorEdit)
        {
            var portfolio = APortfolio();
            var before = FetchFingerprint.For(portfolio);

            anOperatorEdit(portfolio);

            Assert.That(FetchFingerprint.For(portfolio), Is.Not.EqualTo(before), $"{property} shapes a fetch but the fingerprint did not move.");
        }

        /// <summary>
        /// Keeps the table below honest against the registry the guard test pins: a property registered
        /// but never exercised here is a property nothing proves the hash actually reads.
        /// </summary>
        [Test]
        public void EveryRegisteredPropertyHasACaseInThisFile()
        {
            var exercised = EveryRegisteredProperty().Select(testCase => (string)testCase.Arguments[0]!);

            Assert.That(exercised, Is.EquivalentTo(FetchFingerprint.RegisteredProperties));
        }

        [TestCaseSource(nameof(ARepresentativeOfEveryExcludedGroup))]
        public void For_AnExcludedPropertyChanges_ProducesTheSameFingerprint(string property, Action<Portfolio> anOperatorEdit)
        {
            var portfolio = APortfolio();
            var before = FetchFingerprint.For(portfolio);

            anOperatorEdit(portfolio);

            Assert.That(FetchFingerprint.For(portfolio), Is.EqualTo(before), $"{property} costs nothing remote, so hashing it makes every cycle full for free.");
        }

        /// <summary>
        /// Asserted on its own because the reflex is the opposite one: the dependency field sitting beside it
        /// on the same settings form does belong in the fingerprint, so leaving this out looks like an
        /// oversight. It is not. Setting a Portfolio's dependencies aside changes nothing about what is asked
        /// for or what is stored - only whether the stored edges are acted on when somebody reads them - and
        /// a fingerprint entry would re-download the whole Portfolio every time somebody tried a what-if.
        /// </summary>
        [Test]
        public void For_APortfolioSettingItsDependenciesAside_ProducesTheSameFingerprint()
        {
            var portfolio = APortfolio();
            var before = FetchFingerprint.For(portfolio);

            portfolio.IgnoreDependencies = true;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(FetchFingerprint.For(portfolio), Is.EqualTo(before));
                Assert.That(FetchFingerprint.RegisteredProperties, Does.Not.Contain(nameof(Portfolio.IgnoreDependencies)));
            }
        }

        [Test]
        public void For_ATeamOnlyExcludedPropertyChanges_ProducesTheSameFingerprint()
        {
            var team = ATeam();
            var before = FetchFingerprint.For(team);

            team.FeatureWIP = 42;
            team.ForecastFilterRuleSetJson = "{}";

            Assert.That(FetchFingerprint.For(team), Is.EqualTo(before));
        }

        /// <summary>
        /// The function reads the connection the owner points at, not only the owner: field definitions
        /// are connection-scoped, so nothing on the portfolio moves when an operator adds one.
        /// </summary>
        [Test]
        public void For_AFieldDefinitionAddedToTheConnection_ProducesADifferentFingerprintWithoutTouchingTheOwner()
        {
            var portfolio = APortfolio();
            var before = FetchFingerprint.For(portfolio);

            portfolio.WorkTrackingSystemConnection.AdditionalFieldDefinitions.Add(
                new AdditionalFieldDefinition { Id = 9, DisplayName = "Risk", Reference = "customfield_10009" });

            Assert.That(FetchFingerprint.For(portfolio), Is.Not.EqualTo(before));
        }

        /// <summary>
        /// An owner whose connection was never loaded still has to hash. The connection is a navigation
        /// property, so any query that does not include it hands back null - and throwing there would take
        /// the whole update cycle down instead of costing one full fetch.
        /// </summary>
        [Test]
        public void For_AnOwnerWhoseConnectionWasNotLoaded_StillProducesAFingerprintAndADifferentOne()
        {
            var portfolio = APortfolio();
            var withTheConnectionLoaded = FetchFingerprint.For(portfolio);

            portfolio.WorkTrackingSystemConnection = null!;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(FetchFingerprint.For(portfolio), Is.Not.Empty);
                Assert.That(FetchFingerprint.For(portfolio), Is.Not.EqualTo(withTheConnectionLoaded));
            }
        }

        /// <summary>No repository, no clock, no service graph to stand up.</summary>
        [Test]
        public void FetchFingerprintIsAPureStatic()
        {
            var type = typeof(FetchFingerprint);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(type.IsAbstract && type.IsSealed, Is.True, "FetchFingerprint must stay a static class.");
                Assert.That(type.GetMethod(nameof(FetchFingerprint.For))!.IsStatic, Is.True);
            }
        }

        /// <summary>
        /// The connection's share is what a connection save compares before and after, to decide whether its
        /// Teams and Portfolios need a refresh. It has to move exactly when the whole fingerprint does, or a
        /// save either refreshes for nothing or leaves every owner on the connection serving stale fields.
        /// </summary>
        [TestCaseSource(nameof(EveryEditToTheConnectionsFields))]
        public void ForConnection_AnEditToTheConnectionsFields_MovesExactlyWhenItShapesAFetch_AndTheWholeFingerprintMovesWithIt(
            string edit, bool shapesAFetch, Action<WorkTrackingSystemConnection> anOperatorEdit)
        {
            var portfolio = APortfolio();
            var connection = portfolio.WorkTrackingSystemConnection;
            var shareBefore = FetchFingerprint.ForConnection(connection);
            var wholeBefore = FetchFingerprint.For(portfolio);

            anOperatorEdit(connection);

            var shareMoved = FetchFingerprint.ForConnection(connection) != shareBefore;
            var wholeMoved = FetchFingerprint.For(portfolio) != wholeBefore;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(shareMoved, Is.EqualTo(shapesAFetch), $"The connection's share {(shapesAFetch ? "did not move" : "moved")} when the fields were {edit}.");
                Assert.That(wholeMoved, Is.EqualTo(shareMoved), $"The whole fingerprint and the connection's share disagree about the fields being {edit}.");
            }
        }

        /// <summary>
        /// A save compares two answers by value, and the connection it compares is re-read from the database,
        /// so two separately built but identical connections must answer the same.
        /// </summary>
        [Test]
        public void ForConnection_TwoSeparatelyBuiltButIdenticalConnections_AnswerTheSame()
        {
            Assert.That(
                FetchFingerprint.ForConnection(APortfolio().WorkTrackingSystemConnection),
                Is.EqualTo(FetchFingerprint.ForConnection(APortfolio().WorkTrackingSystemConnection)));
        }

        [Test]
        public void ForConnection_AConnectionThatWasNotLoaded_StillAnswers_AndDifferentlyFromALoadedOne()
        {
            var notLoaded = FetchFingerprint.ForConnection(null);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(notLoaded, Is.Not.Empty);
                Assert.That(notLoaded, Is.Not.EqualTo(FetchFingerprint.ForConnection(AConnection())));
            }
        }

        [Test]
        public void ForConnection_LeavesTheConnectionAsItFoundIt()
        {
            var connection = APortfolio(everyCollectionReversed: true).WorkTrackingSystemConnection;
            var fieldsBefore = connection.AdditionalFieldDefinitions.Select(definition => definition.Id).ToList();

            FetchFingerprint.ForConnection(connection);

            Assert.That(connection.AdditionalFieldDefinitions.Select(definition => definition.Id), Is.EqualTo(fieldsBefore));
        }

        /// <summary>
        /// The three state columns are read into the stored record as a state category, so a state that moves
        /// between two columns changes every stored record in it while the set of states the query asks for,
        /// the union of the three columns, stays the same.
        /// </summary>
        [Test]
        public void For_AStateMovedFromTheDoingToTheDoneColumn_ProducesADifferentFingerprintThoughTheUnionOfStatesIsUnchanged()
        {
            var portfolio = APortfolio();
            var before = FetchFingerprint.For(portfolio);
            var everyStateBefore = portfolio.AllStates.ToList();

            portfolio.DoingStates = ["Active"];
            portfolio.DoneStates = ["Done", "Closed", "Committed"];

            using (Assert.EnterMultipleScope())
            {
                Assert.That(portfolio.AllStates, Is.EquivalentTo(everyStateBefore), "The edit must only move a state between columns, or it proves nothing about the columns.");
                Assert.That(FetchFingerprint.For(portfolio), Is.Not.EqualTo(before), "A state moved to another column changes what every stored record in it means, but the fingerprint did not move.");
            }
        }

        [TestCaseSource(nameof(EveryTeamSettingThatChangesNothingAboutWhatIsFetched))]
        public void For_ATeamSettingThatChangesNothingAboutWhatIsFetchedChanges_ProducesTheSameFingerprint(string setting, Action<Team> anOperatorEdit)
        {
            var team = ATeam();
            var before = FetchFingerprint.For(team);

            anOperatorEdit(team);

            Assert.That(FetchFingerprint.For(team), Is.EqualTo(before), $"{setting} costs nothing remote, so hashing it makes every refresh a full download for nothing.");
        }

        [TestCaseSource(nameof(EveryPortfolioSettingThatChangesNothingAboutWhatIsFetched))]
        public void For_APortfolioSettingThatChangesNothingAboutWhatIsFetchedChanges_ProducesTheSameFingerprint(string setting, Action<Portfolio> anOperatorEdit)
        {
            var portfolio = APortfolio();
            var before = FetchFingerprint.For(portfolio);

            anOperatorEdit(portfolio);

            Assert.That(FetchFingerprint.For(portfolio), Is.EqualTo(before), $"{setting} costs nothing remote, so hashing it makes every refresh a full download for nothing.");
        }

        /// <summary>
        /// A fingerprint is stored per owner. One that read anything the other owner on the connection can
        /// edit would make a team edit cost its portfolio a full download.
        /// </summary>
        [Test]
        public void For_ATeamQueryEdit_LeavesThePortfolioOnTheSameConnectionWithTheSameFingerprint()
        {
            var (team, portfolio) = ATeamAndAPortfolioOnOneConnection();
            var teamBefore = FetchFingerprint.For(team);
            var portfolioBefore = FetchFingerprint.For(portfolio);

            team.DataRetrievalValue = "project = LH AND type = Task";
            var teamAfter = FetchFingerprint.For(team);
            var portfolioAfter = FetchFingerprint.For(portfolio);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(teamAfter, Is.Not.EqualTo(teamBefore), "Positive control: the edited team's own fingerprint must move.");
                Assert.That(portfolioAfter, Is.EqualTo(portfolioBefore), "A team's query edit moved the fingerprint of the portfolio on the same connection, which costs it a full download.");
            }
        }

        [Test]
        public void For_APortfolioQueryEdit_LeavesTheTeamOnTheSameConnectionWithTheSameFingerprint()
        {
            var (team, portfolio) = ATeamAndAPortfolioOnOneConnection();
            var portfolioBefore = FetchFingerprint.For(portfolio);
            var teamBefore = FetchFingerprint.For(team);

            portfolio.DataRetrievalValue = "project = LH AND type = Initiative";
            var portfolioAfter = FetchFingerprint.For(portfolio);
            var teamAfter = FetchFingerprint.For(team);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(portfolioAfter, Is.Not.EqualTo(portfolioBefore), "Positive control: the edited portfolio's own fingerprint must move.");
                Assert.That(teamAfter, Is.EqualTo(teamBefore), "A portfolio's query edit moved the fingerprint of the team on the same connection, which costs it a full download.");
            }
        }

        private static IEnumerable<TestCaseData> EveryTeamSettingThatChangesNothingAboutWhatIsFetched()
        {
            yield return TeamCase("a wait state", t => t.WaitStates = ["In Progress"]);
            yield return TeamCase("a blocked rule", t => t.BlockedRuleSetJson = "{\"any\":true}");
            yield return TeamCase("the staleness threshold", t => t.StalenessThresholdDays = 7);
            yield return TeamCase("the blocked staleness threshold", t => t.BlockedStalenessThresholdDays = 14);
            yield return TeamCase("a named cycle time", t => t.CycleTimeDefinitions.Add(new CycleTimeDefinition { Name = "Delivery", StartState = "New", EndState = "Done" }));
            yield return TeamCase("the service level expectation", t =>
            {
                t.ServiceLevelExpectationProbability = 85;
                t.ServiceLevelExpectationRange = 10;
            });
            yield return TeamCase("the system WIP limit", t => t.SystemWIPLimit = 5);
            yield return TeamCase("the throughput window", t => t.ThroughputHistory = 60);
            yield return TeamCase("how many features the team works on at once", t => t.FeatureWIP = 3);
            yield return TeamCase("how estimates are read", t => t.OwnEstimation(new EstimationBundle(3, "points", false, [])));
        }

        private static IEnumerable<TestCaseData> EveryPortfolioSettingThatChangesNothingAboutWhatIsFetched()
        {
            yield return PortfolioCase("which states are sized by the default amount of work anyway", p => p.OverrideRealChildCountStates = ["In Progress"]);
            yield return PortfolioCase("whether the default amount of work comes from a percentile", p =>
            {
                p.UsePercentileToCalculateDefaultAmountOfWorkItems = true;
                p.DefaultWorkItemPercentile = 70;
            });
            yield return PortfolioCase("the service level expectation", p =>
            {
                p.ServiceLevelExpectationProbability = 85;
                p.ServiceLevelExpectationRange = 10;
            });
        }

        private static TestCaseData TeamCase(string setting, Action<Team> anOperatorEdit)
            => new TestCaseData(setting, anOperatorEdit).SetArgDisplayNames(setting);

        private static TestCaseData PortfolioCase(string setting, Action<Portfolio> anOperatorEdit)
            => new TestCaseData(setting, anOperatorEdit).SetArgDisplayNames(setting);

        private static (Team Team, Portfolio Portfolio) ATeamAndAPortfolioOnOneConnection()
        {
            var portfolio = APortfolio();
            var team = ATeam();
            team.WorkTrackingSystemConnection = portfolio.WorkTrackingSystemConnection;

            return (team, portfolio);
        }

        private static IEnumerable<TestCaseData> EveryEditToTheConnectionsFields()
        {
            yield return FieldEdit("added", true, c => c.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = 9, DisplayName = "Risk", Reference = "customfield_10009" }));
            yield return FieldEdit("removed", true, c => c.AdditionalFieldDefinitions.RemoveAt(0));
            yield return FieldEdit("re-referenced", true, c => c.AdditionalFieldDefinitions[0].Reference = "customfield_99999");
            yield return FieldEdit("relabelled", true, c => c.AdditionalFieldDefinitions[0].DisplayName = "Owning Team");
            yield return FieldEdit("re-ordered", false, c => c.AdditionalFieldDefinitions.Reverse());
        }

        private static TestCaseData FieldEdit(string edit, bool shapesAFetch, Action<WorkTrackingSystemConnection> anOperatorEdit)
            => new TestCaseData(edit, shapesAFetch, anOperatorEdit).SetArgDisplayNames(edit);

        private static IEnumerable<TestCaseData> EveryRegisteredProperty()
        {
            yield return Case(nameof(WorkTrackingSystemOptionsOwner.DataRetrievalValue), p => p.DataRetrievalValue = "project = SOMETHING-ELSE");
            yield return Case(nameof(WorkTrackingSystemOptionsOwner.WorkItemTypes), p => p.WorkItemTypes = ["Epic"]);
            yield return Case(nameof(WorkTrackingSystemOptionsOwner.DoneItemsCutoffDays), p => p.DoneItemsCutoffDays = 90);
            yield return Case(nameof(WorkTrackingSystemOptionsOwner.ToDoStates), p => p.ToDoStates = ["New", "Proposed", "Backlog"]);
            yield return Case(nameof(WorkTrackingSystemOptionsOwner.DoingStates), p => p.DoingStates = ["Active"]);
            yield return Case(nameof(WorkTrackingSystemOptionsOwner.DoneStates), p => p.DoneStates = ["Done"]);
            yield return Case(nameof(WorkTrackingSystemOptionsOwner.StateMappings), p => p.StateMappings[0].States.Add("Testing"));
            yield return Case(nameof(WorkTrackingSystemOptionsOwner.ParentSources), p => p.OwnParentSources(ParentSources.Of([ParentSourceEntry.TrackerParent, ParentSourceEntry.Field(1)]).List!));
            yield return Case(nameof(Portfolio.FeatureOwnerAdditionalFieldDefinitionId), p => p.OwnFeatureOwnerField(null));
            yield return Case(nameof(Portfolio.SizeEstimateAdditionalFieldDefinitionId), p => p.OwnSizeEstimateField(3));
            yield return Case(nameof(Portfolio.DependencyOverrideAdditionalFieldDefinitionId), p => p.OwnDependencyField(2));
            yield return Case(nameof(WorkTrackingSystemConnection.AdditionalFieldDefinitions), p => p.WorkTrackingSystemConnection.AdditionalFieldDefinitions[0].Reference = "customfield_99999");
            yield return Case(nameof(WorkTrackingSystemConnection.WorkTrackingSystem), p => p.WorkTrackingSystemConnection.WorkTrackingSystem = WorkTrackingSystems.AzureDevOps);
            yield return Case(nameof(WorkTrackingSystemOptionsOwner.WorkTrackingSystemConnectionId), p => p.WorkTrackingSystemConnectionId = 8);
        }

        private static IEnumerable<TestCaseData> ARepresentativeOfEveryExcludedGroup()
        {
            yield return Case(nameof(WorkTrackingSystemOptionsOwner.Name), p => p.Name = "Renamed");
            yield return Case(nameof(WorkTrackingSystemOptionsOwner.UpdateTime), p => p.RefreshUpdateTime(TestToday.FrozenNow.UtcDateTime));
            yield return Case(nameof(WorkTrackingSystemOptionsOwner.FetchFingerprint), p => p.FetchFingerprint = "whatever the last cycle wrote");
            yield return Case(nameof(WorkTrackingSystemConnection.AuthenticationMethodKey), p => p.WorkTrackingSystemConnection.AuthenticationMethodKey = "RotatedToken");
            yield return Case(nameof(WorkTrackingSystemConnection.Options), p => p.WorkTrackingSystemConnection.Options.Add(new WorkTrackingSystemConnectionOption { Key = "ApiToken", Value = "rotated" }));
            yield return Case(nameof(WorkTrackingSystemOptionsOwner.StalenessThresholdDays), p => p.StalenessThresholdDays = 14);
            yield return Case(nameof(WorkTrackingSystemOptionsOwner.BlockedRuleSetJson), p => p.BlockedRuleSetJson = "{\"any\":true}");
            yield return Case(nameof(WorkTrackingSystemOptionsOwner.WaitStates), p => p.WaitStates = ["Review"]);
            yield return Case(nameof(WorkTrackingSystemOptionsOwner.CycleTimeDefinitions), p => p.CycleTimeDefinitions.Add(new CycleTimeDefinition { Name = "Dev", StartState = "Active", EndState = "Done" }));
            yield return Case(nameof(WorkTrackingSystemOptionsOwner.EstimationAdditionalFieldDefinitionId), p => p.OwnEstimation(new EstimationBundle(3, null, false, [])));
            yield return Case(nameof(Portfolio.DefaultAmountOfWorkItemsPerFeature), p => p.DefaultAmountOfWorkItemsPerFeature = 99);
            yield return Case(nameof(Portfolio.OwningTeamId), p => p.OwningTeamId = 5);
            yield return Case(nameof(Portfolio.IgnoreDependencies), p => p.IgnoreDependencies = true);
        }

        private static TestCaseData Case(string property, Action<Portfolio> anOperatorEdit)
            => new TestCaseData(property, anOperatorEdit).SetArgDisplayNames(property);

        private static Team ATeam()
            => new()
            {
                Id = 4,
                Name = "Team",
                DataRetrievalValue = "project = LH AND type = Story",
                WorkItemTypes = ["User Story", "Bug"],
                WorkTrackingSystemConnectionId = 7,
                WorkTrackingSystemConnection = AConnection(),
            };

        private static Portfolio APortfolio(bool everyCollectionReversed = false)
        {
            IEnumerable<T> InOperatorOrder<T>(params T[] items) => everyCollectionReversed ? items.Reverse() : items;

            var connection = AConnection();
            connection.AdditionalFieldDefinitions.AddRange(InOperatorOrder(
                new AdditionalFieldDefinition { Id = 1, DisplayName = "Owner", Reference = "customfield_10001" },
                new AdditionalFieldDefinition { Id = 2, DisplayName = "Size", Reference = "customfield_10002" }));

            return new Portfolio
            {
                Id = 3,
                Name = "Portfolio",
                DataRetrievalValue = "project = LH AND type = Epic",
                WorkItemTypes = [.. InOperatorOrder("Epic", "Feature")],
                ToDoStates = [.. InOperatorOrder("New", "Proposed")],
                DoingStates = [.. InOperatorOrder("Active", "Committed")],
                DoneStates = [.. InOperatorOrder("Done", "Closed")],
                StateMappings =
                [
                    .. InOperatorOrder(
                        new StateMapping { Name = "Active", States = [.. InOperatorOrder("In Progress", "Review")] },
                        new StateMapping { Name = "Done", States = [.. InOperatorOrder("Released", "Shipped")] }),
                ],
                DoneItemsCutoffDays = 365,
                WorkTrackingSystemConnectionId = 7,
                WorkTrackingSystemConnection = connection,
            }.OwningParentOverride(1).OwningSizeEstimateField(2).OwningFeatureOwnerField(1);
        }

        private static WorkTrackingSystemConnection AConnection()
            => new() { Id = 7, Name = "Tracker", WorkTrackingSystem = WorkTrackingSystems.Jira };
    }
}
