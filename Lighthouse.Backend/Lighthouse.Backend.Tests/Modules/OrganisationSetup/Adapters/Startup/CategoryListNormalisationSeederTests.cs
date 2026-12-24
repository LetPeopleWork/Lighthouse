using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Adapters.Startup
{
    public class CategoryListNormalisationSeederTests
    {
        private static readonly string[] NamesTheLogMayCarry = ["OwnerType", "OwnerId", "Scanned", "Rewritten", "LegacyExpanded", "Skipped", "UnreadOwnerTypes", "Rule"];

        private static readonly string[] WordsTheLogMayCarry = ["Team", "Portfolio", "Shadowing", "Chained", "EmptyGroup", "SaveFailed", "Unreadable"];

        private static Team ACollapsedTeam(int id)
        {
            var team = new Team { Id = id, Name = "Payments Squad", ToDoStates = ["Backlog"], DoingStates = ["Analysis", "Review"], DoneStates = ["Done"] };
            team.StateMappings.Add(new StateMapping { Name = "Review", States = ["Code Review", "Testing"] });
            return team;
        }

        private static object? RuleOfTheOnlyWarning(RecordingLogger<CategoryListNormalisationSeeder> log)
            => log.Everything.Single(entry => entry.Level == LogLevel.Warning).Properties["Rule"];

        private static int Counted(RecordingLogger<CategoryListNormalisationSeeder> log, string name)
        {
            var summary = log.Everything.Last(entry => entry.Level == LogLevel.Information && entry.Properties.ContainsKey("Scanned"));
            return Convert.ToInt32(summary.Properties[name], System.Globalization.CultureInfo.InvariantCulture);
        }

        [Test]
        public async Task Seed_SaveFails_LogsAWarningAndLetsTheStartContinue()
        {
            var units = new Mock<IUnitReader>();
            units.Setup(r => r.AllPortfolios()).Returns([]);
            var store = new Mock<IUnitStore>();
            units.Setup(r => r.AllTeams()).Returns([ACollapsedTeam(1)]);
            store.Setup(r => r.SaveChanges()).ThrowsAsync(new InvalidOperationException("the database is read-only"));
            var log = new RecordingLogger<CategoryListNormalisationSeeder>();

            await Assert.ThatAsync(async () => await new CategoryListNormalisationSeeder(units.Object, store.Object, log).Seed(), Throws.Nothing);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(log.Warnings, Has.Count.EqualTo(1));
                Assert.That(RuleOfTheOnlyWarning(log), Is.EqualTo("SaveFailed"));
            }
        }

        // A cancelled start is the host shutting down, not a failure to step past and log as one.
        [Test]
        public async Task Seed_SaveIsCancelled_LetsTheCancellationThrough()
        {
            var units = new Mock<IUnitReader>();
            units.Setup(r => r.AllPortfolios()).Returns([]);
            var store = new Mock<IUnitStore>();
            units.Setup(r => r.AllTeams()).Returns([ACollapsedTeam(1)]);
            store.Setup(r => r.SaveChanges()).ThrowsAsync(new OperationCanceledException());

            await Assert.ThatAsync(async () => await new CategoryListNormalisationSeeder(units.Object, store.Object, new RecordingLogger<CategoryListNormalisationSeeder>()).Seed(), Throws.InstanceOf<OperationCanceledException>());
        }

        [Test]
        public async Task Seed_SaveFailsForTheFirstOwner_StillRewritesTheSecond()
        {
            var first = ACollapsedTeam(1);
            var second = ACollapsedTeam(2);
            var units = new Mock<IUnitReader>();
            units.Setup(r => r.AllPortfolios()).Returns([]);
            var store = new Mock<IUnitStore>();
            units.Setup(r => r.AllTeams()).Returns([first, second]);
            store.SetupSequence(r => r.SaveChanges())
                .ThrowsAsync(new InvalidOperationException("the database is read-only"))
                .Returns(Task.CompletedTask);

            await new CategoryListNormalisationSeeder(units.Object, store.Object, new RecordingLogger<CategoryListNormalisationSeeder>()).Seed();

            using (Assert.EnterMultipleScope())
            {
                store.Verify(r => r.SaveChanges(), Times.Exactly(2));
                Assert.That(first.DoingStates, Is.EqualTo(new List<string> { "Analysis", "Review" }), "an owner that could not be saved keeps what it had");
                Assert.That(second.DoingStates, Is.EqualTo(new List<string> { "Analysis", "Code Review", "Testing" }));
            }
        }

        // A mapping with no states is not a group: the owner is left as it is, one Warning names the rule, nothing throws.
        [Test]
        [TestCase(true)]
        [TestCase(false)]
        public async Task Seed_MappingWithNoStates_LogsOneWarningWithAFixedRuleAndLeavesTheOwnerAlone(bool statesAreNull)
        {
            var team = new Team { Id = 3, Name = "Broken Squad", ToDoStates = ["Backlog"], DoingStates = ["Analysis", "Review"], DoneStates = ["Done"] };
            team.StateMappings.Add(new StateMapping { Name = "Review", States = statesAreNull ? null! : [] });
            var units = new Mock<IUnitReader>();
            units.Setup(r => r.AllPortfolios()).Returns([]);
            var store = new Mock<IUnitStore>();
            units.Setup(r => r.AllTeams()).Returns([team]);
            var log = new RecordingLogger<CategoryListNormalisationSeeder>();

            await Assert.ThatAsync(async () => await new CategoryListNormalisationSeeder(units.Object, store.Object, log).Seed(), Throws.Nothing);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(team.DoingStates, Is.EqualTo(new List<string> { "Analysis", "Review" }));
                Assert.That(log.Warnings, Has.Count.EqualTo(1));
                Assert.That(log.Everything.Single(entry => entry.Level == LogLevel.Warning).Properties["Rule"], Is.EqualTo("EmptyGroup"));
                store.Verify(r => r.SaveChanges(), Times.Never);
            }
        }

        // A mapping without states has no states to stand in for its name, so the owner is left as it is, its other
        // groups included, and counted as skipped.
        [Test]
        public async Task Seed_MappingWithNoStatesBesideAGroupWithStates_LeavesTheWholeOwnerAloneAndCountsItSkipped()
        {
            var team = new Team { Id = 4, Name = "Half Broken Squad", ToDoStates = ["Backlog"], DoingStates = ["Analysis", "Review", "QA"], DoneStates = ["Done"] };
            team.StateMappings.Add(new StateMapping { Name = "Review", States = [] });
            team.StateMappings.Add(new StateMapping { Name = "QA", States = ["Testing", "Acceptance"] });
            var units = new Mock<IUnitReader>();
            units.Setup(r => r.AllPortfolios()).Returns([]);
            var store = new Mock<IUnitStore>();
            units.Setup(r => r.AllTeams()).Returns([team]);
            var log = new RecordingLogger<CategoryListNormalisationSeeder>();

            await new CategoryListNormalisationSeeder(units.Object, store.Object, log).Seed();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(team.DoingStates, Is.EqualTo(new List<string> { "Analysis", "Review", "QA" }));
                store.Verify(r => r.SaveChanges(), Times.Never);
                Assert.That(Counted(log, "Skipped"), Is.EqualTo(1));
                Assert.That(Counted(log, "Rewritten"), Is.Zero);
            }
        }

        [Test]
        public async Task Seed_SaveFails_CountsTheOwnerAsSkippedAndNotAsRewritten()
        {
            var units = new Mock<IUnitReader>();
            units.Setup(r => r.AllPortfolios()).Returns([]);
            var store = new Mock<IUnitStore>();
            units.Setup(r => r.AllTeams()).Returns([ACollapsedTeam(1)]);
            store.Setup(r => r.SaveChanges()).ThrowsAsync(new InvalidOperationException("the database is read-only"));
            var log = new RecordingLogger<CategoryListNormalisationSeeder>();

            await new CategoryListNormalisationSeeder(units.Object, store.Object, log).Seed();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Counted(log, "Skipped"), Is.EqualTo(1));
                Assert.That(Counted(log, "Rewritten"), Is.Zero);
            }
        }

        // Startup has no handler around the seeders, so stored data the rules cannot read must not refuse the start.
        [Test]
        [TestCase("a missing mapping")]
        [TestCase("a missing list")]
        public async Task Seed_AnOwnerCannotBeNormalised_SkipsItWithAWarningAndStillRewritesTheNext(string oddity)
        {
            var odd = new Team { Id = 7, Name = "Odd Squad", ToDoStates = ["Backlog"], DoingStates = ["Analysis", "Review"], DoneStates = ["Done"] };
            odd.StateMappings.Add(new StateMapping { Name = "Review", States = ["Code Review", "Testing"] });
            if (oddity == "a missing mapping")
            {
                odd.StateMappings.Add(null!);
            }
            else
            {
                odd.DoneStates = null!;
            }

            var next = ACollapsedTeam(8);
            var units = new Mock<IUnitReader>();
            units.Setup(r => r.AllPortfolios()).Returns([]);
            var store = new Mock<IUnitStore>();
            units.Setup(r => r.AllTeams()).Returns([odd, next]);
            store.Setup(r => r.SaveChanges()).Returns(Task.CompletedTask);
            var log = new RecordingLogger<CategoryListNormalisationSeeder>();

            await Assert.ThatAsync(async () => await new CategoryListNormalisationSeeder(units.Object, store.Object, log).Seed(), Throws.Nothing);

            var warning = log.Everything.Single(entry => entry.Level == LogLevel.Warning);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(warning.Properties["Rule"], Is.EqualTo("Unreadable"));
                Assert.That(warning.Properties["OwnerType"], Is.EqualTo("Team"));
                Assert.That(warning.Properties["OwnerId"], Is.EqualTo(7));
                Assert.That(warning.Failure, Is.Null, "A failure's own text could carry a name.");
                Assert.That(odd.DoingStates, Is.EqualTo(new List<string> { "Analysis", "Review" }));
                Assert.That(next.DoingStates, Is.EqualTo(new List<string> { "Analysis", "Code Review", "Testing" }));
                Assert.That(Counted(log, "Skipped"), Is.EqualTo(1));
                Assert.That(Counted(log, "Rewritten"), Is.EqualTo(1));
            }
        }

        [Test]
        public async Task Seed_TheTeamsCannotBeRead_LogsAWarningCountsItAndStillRewritesThePortfolios()
        {
            var units = new Mock<IUnitReader>();
            units.Setup(r => r.AllPortfolios()).Returns([]);
            var store = new Mock<IUnitStore>();
            units.Setup(r => r.AllTeams()).Throws(new InvalidOperationException("the Teams table is missing"));
            var portfolio = new Portfolio { Id = 5, Name = "Payments Portfolio", DoingStates = ["Analysis", "Review"] };
            portfolio.StateMappings.Add(new StateMapping { Name = "Review", States = ["Code Review", "Testing"] });
            units.Setup(r => r.AllPortfolios()).Returns([portfolio]);
            store.Setup(r => r.SaveChanges()).Returns(Task.CompletedTask);
            var log = new RecordingLogger<CategoryListNormalisationSeeder>();

            await Assert.ThatAsync(async () => await new CategoryListNormalisationSeeder(units.Object, store.Object, log).Seed(), Throws.Nothing);

            var warning = log.Everything.Single(entry => entry.Level == LogLevel.Warning);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(warning.Properties["Rule"], Is.EqualTo("Unreadable"));
                Assert.That(warning.Properties["OwnerType"], Is.EqualTo("Team"));
                Assert.That(warning.Failure, Is.Null, "A failure's own text could carry a name.");
                Assert.That(portfolio.DoingStates, Is.EqualTo(new List<string> { "Analysis", "Code Review", "Testing" }));
                Assert.That(Counted(log, "UnreadOwnerTypes"), Is.EqualTo(1));
                Assert.That(Counted(log, "Rewritten"), Is.EqualTo(1));
            }
        }

        // Both shapes are rewritten the way older versions read them, and the Warning names which one was found.
        [Test]
        [TestCase("Shadowing")]
        [TestCase("Chained")]
        public async Task Seed_ListsAnOlderVersionReadItsOwnWay_RewritesThemWithAWarningNamingTheShape(string shape)
        {
            var team = new Team { Id = 4, Name = "Legacy Squad", ToDoStates = ["Backlog"], DoneStates = ["Done"] };
            if (shape == "Shadowing")
            {
                team.DoingStates = ["In Arbeit", "In Progress"];
                team.StateMappings.Add(new StateMapping { Name = "In Arbeit", States = ["In Progress"] });
            }
            else
            {
                team.DoingStates = ["B", "Analysis"];
                team.StateMappings.Add(new StateMapping { Name = "A", States = ["Fix"] });
                team.StateMappings.Add(new StateMapping { Name = "B", States = ["A"] });
            }

            var units = new Mock<IUnitReader>();
            units.Setup(r => r.AllPortfolios()).Returns([]);
            var store = new Mock<IUnitStore>();
            units.Setup(r => r.AllTeams()).Returns([team]);
            store.Setup(r => r.SaveChanges()).Returns(Task.CompletedTask);
            var log = new RecordingLogger<CategoryListNormalisationSeeder>();

            await new CategoryListNormalisationSeeder(units.Object, store.Object, log).Seed();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(RuleOfTheOnlyWarning(log), Is.EqualTo(shape));
                Assert.That(Counted(log, "LegacyExpanded"), Is.EqualTo(1));
            }
        }

        [Test]
        public async Task Seed_NothingToRewrite_SavesNothing()
        {
            var raw = new Team { Id = 1, Name = "Team", DoingStates = ["Analysis", "Testing"] };
            var units = new Mock<IUnitReader>();
            units.Setup(r => r.AllPortfolios()).Returns([]);
            var store = new Mock<IUnitStore>();
            units.Setup(r => r.AllTeams()).Returns([raw]);

            await new CategoryListNormalisationSeeder(units.Object, store.Object, new RecordingLogger<CategoryListNormalisationSeeder>()).Seed();

            using (Assert.EnterMultipleScope())
            {
                store.Verify(r => r.SaveChanges(), Times.Never);
            }
        }

        // Without a mapping there is no group name to expand, and reads skip blanks and repeats anyway, so rewriting
        // such an owner would cost a full refetch of its items for nothing.
        [Test]
        public async Task Seed_AnOwnerWithoutMappings_IsLeftAloneEvenWithBlanksAndRepeatsInItsLists()
        {
            var team = new Team { Id = 1, Name = "Team", ToDoStates = ["Backlog", " "], DoingStates = ["Analysis", "analysis"], DoneStates = ["Done"] };
            var units = new Mock<IUnitReader>();
            units.Setup(r => r.AllPortfolios()).Returns([]);
            var store = new Mock<IUnitStore>();
            units.Setup(r => r.AllTeams()).Returns([team]);
            var log = new RecordingLogger<CategoryListNormalisationSeeder>();

            await new CategoryListNormalisationSeeder(units.Object, store.Object, log).Seed();

            using (Assert.EnterMultipleScope())
            {
                store.Verify(r => r.SaveChanges(), Times.Never);
                Assert.That(team.ToDoStates, Is.EqualTo(new List<string> { "Backlog", " " }));
                Assert.That(team.DoingStates, Is.EqualTo(new List<string> { "Analysis", "analysis" }));
                Assert.That(Counted(log, "Scanned"), Is.EqualTo(1));
                Assert.That(Counted(log, "Rewritten"), Is.Zero);
            }
        }

        [Test]
        public async Task Seed_EveryLineItWrites_CarriesOnlyTheOwnerTypeIdCountsAndAFixedRule()
        {
            var shadowing = new Team { Id = 2, Name = "Shadow Squad", ToDoStates = ["Backlog"], DoingStates = ["In Arbeit", "In Progress"], DoneStates = ["Done"] };
            shadowing.StateMappings.Add(new StateMapping { Name = "In Arbeit", States = ["In Progress"] });
            var unreadable = new Team { Id = 3, Name = "Broken Squad", DoingStates = ["Review"] };
            unreadable.StateMappings.Add(new StateMapping { Name = "Review", States = null! });
            var units = new Mock<IUnitReader>();
            units.Setup(r => r.AllPortfolios()).Returns([]);
            var store = new Mock<IUnitStore>();
            units.Setup(r => r.AllTeams()).Returns([ACollapsedTeam(1), shadowing, unreadable]);
            store.Setup(r => r.SaveChanges()).Returns(Task.CompletedTask);
            var log = new RecordingLogger<CategoryListNormalisationSeeder>();

            await new CategoryListNormalisationSeeder(units.Object, store.Object, log).Seed();

            var keys = log.Everything.SelectMany(entry => entry.Properties.Keys).Distinct().ToList();
            var words = log.Everything.SelectMany(entry => entry.Properties.Values).OfType<string>().Distinct().ToList();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(log.Everything, Is.Not.Empty);
                Assert.That(keys, Is.SubsetOf(NamesTheLogMayCarry));
                Assert.That(words, Is.SubsetOf(WordsTheLogMayCarry));
                Assert.That(log.Everything.Select(entry => entry.Failure), Has.All.Null, "A failure's own text could carry a name.");
                Assert.That(string.Join('\n', log.Everything.Select(entry => entry.Message)), Does.Not.Contain("Squad").And.Not.Contain("Review").And.Not.Contain("Arbeit"));
            }
        }
    }
}
