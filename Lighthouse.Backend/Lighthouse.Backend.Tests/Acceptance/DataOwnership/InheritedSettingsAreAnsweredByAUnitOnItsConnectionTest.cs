using Lighthouse.Backend.Modules.Forecasting.Application;
using System.Data.Common;
using System.Linq.Expressions;
using System.Reflection;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.Architecture;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.DataOwnership
{
    /// <summary>
    /// A setting that a Team or a Portfolio may inherit is answered by the unit together with its tracker connection, and
    /// by nothing else: the unit alone has no answer to give, so code that has no connection does not compile.
    ///
    /// Who answers, and who reads a unit's own value as if it were the answer, are found in the compiled code; made-up types
    /// prove that each way of writing it is seen. What the pair answers is asked by the member's name, as text, so a member
    /// that is not there yet is a failing row and not a file that does not compile. The reads are counted on the pages of a
    /// Team's metrics, opened through their controller over a database of the scenario's own, with no web host.
    /// </summary>
    [TestFixture]
    public class InheritedSettingsAreAnsweredByAUnitOnItsConnectionTest
    {
        private const int StoredConnection = 7;

        private const int ManyItems = 6;

        // Each default and each own value has a number of its own, so an answer taken from the wrong one shows.
        private const int EstimationForTeams = 11;
        private const int EstimationForPortfolios = 12;
        private const int OwnEstimation = 13;
        private const int ParentForTeams = 21;
        private const int ParentForPortfolios = 22;
        private const int OwnParent = 23;
        private const int SizeForPortfolios = 32;
        private const int OwnSize = 33;
        private const int OwnerForPortfolios = 42;
        private const int OwnOwner = 43;
        private const int DependencyForPortfolios = 52;
        private const int OwnDependency = 53;
        private const int SomeOtherField = 99;

        private const string InheritsIt = "inherits it";
        private const string InheritsNothing = "inherits it, but only the other level has a default";
        private const string OwnsIt = "owns a value";
        private const string OwnsNone = "owns none";

        private static readonly DateTime Today = TestToday.FrozenNow.UtcDateTime.Date;

        private static readonly HashSet<string> TheUnits =
        [
            typeof(Team).FullName!,
            typeof(Portfolio).FullName!,
            typeof(Unit).FullName!,
            typeof(IWorkItemQueryOwner).FullName!,
            typeof(IWorkTrackingSystemOptionsOwner).FullName!,
        ];

        private static readonly HashSet<string> WhoMayReadAnOwnValue =
        [
            .. TheUnits,
            typeof(UnitOnItsConnection).FullName!,
            typeof(TeamOnItsConnection).FullName!,
            typeof(PortfolioOnItsConnection).FullName!,
        ];

        private static readonly HashSet<string> NamesOfAnAnswer =
        [
            "EffectiveEstimation",
            "EstimationAdditionalFieldDefinitionId",
            "EstimationUnit",
            "UseNonNumericEstimation",
            "EstimationCategoryValues",
            "EstimationDefaultName",
            "ParentOverrideAdditionalFieldDefinitionId",
            "ParentOverrideDefaultName",
            "TheParentSourcesDefault",
            "TheEffectiveParentSources",
            "FeatureOwnerAdditionalFieldDefinitionId",
            "FeatureOwnerFieldDefaultName",
            "SizeEstimateAdditionalFieldDefinitionId",
            "SizeEstimateFieldDefaultName",
            "DependencyOverrideAdditionalFieldDefinitionId",
            "DependencyFieldDefaultName",
        ];

        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(LighthouseAppContext).Assembly));

        private static readonly Lazy<ModuleDefinition> TestModule = new(() => IlDependencies.ReadModule(typeof(InheritedSettingsAreAnsweredByAUnitOnItsConnectionTest).Assembly));

        // --- The unit alone answers nothing ---

        [Test]
        public void ATeamOrAPortfolioAloneAnswersNoInheritedSetting()
        {
            InlineBaseline.AssertMatches(
                MembersThatAnswer(ProductionModule.Value, TheUnits),
                [],
                "WHAT: these members of a Team or a Portfolio answer a setting it may inherit. WHY: a unit whose connection was not loaded then answers that the setting is not set, with no error. HOW: move the member to the unit on its connection, under the same name; what stays on the unit takes the connection's default as an argument.");
        }

        [TestCase("ReadsTheDefaultOnTheSpot")]
        [TestCase("ReadsItThroughAnother")]
        [TestCase("ReadsItInALambda")]
        [TestCase("ReadsItAfterAnAwait")]
        [TestCase("ReadsWhatEachLevelOverrides")]
        [TestCase("EstimationUnit")]
        [TestCase("TakeSizeEstimateFieldAsSent")]
        [TestCase("SizeEstimateFieldOwnedOnceTaken")]
        public void AMemberThatAnswersIsNamedHoweverItIsWritten(string member)
        {
            var answering = MembersThatAnswer(TestModule.Value, TheMadeUpUnits);

            Assert.That(
                answering,
                Does.Contain($"{nameof(MadeUpSettings.MadeUpUnit)}.{member}"),
                $"WHAT: the rule did not name {member}, which answers an inherited setting (it named: {string.Join(", ", answering)}). WHY: a way of answering that the rule cannot see can come back on a Team or a Portfolio. HOW: follow the connection's defaults through every member of the unit, and know the old names.");
        }

        [TestCase("StartOnConnection")]
        [TestCase("SizeEstimateFieldWith")]
        [TestCase("TakeFeatureOwnerFieldAsSent")]
        [TestCase("OwnSizeEstimateFieldDefinitionId")]
        public void AMemberThatIsGivenTheDefaultOrKeepsTheOwnValueIsNotNamed(string member)
        {
            var answering = MembersThatAnswer(TestModule.Value, TheMadeUpUnits);

            Assert.That(
                answering,
                Does.Not.Contain($"{nameof(MadeUpSettings.MadeUpUnit)}.{member}"),
                $"WHAT: the rule named {member}, which answers nothing by itself. WHY: a rule that names it fails the build for what a unit keeps. HOW: name only what finds the connection's default itself.");
        }

        // --- Nobody else takes the own value for the answer ---

        [Test]
        public void OnlyAUnitOnItsConnectionReadsTheOwnValueOfAnInheritedSetting()
        {
            InlineBaseline.AssertMatches(
                ReadersOf(ProductionModule.Value, TheUnits, WhoMayReadAnOwnValue, IsAnOwnValue),
                [],
                "WHAT: these types read what a Team or a Portfolio holds as its own value. WHY: a unit that inherits the setting holds no own value, so they would see that it is not set. HOW: ask the unit on its connection.");
        }

        [Test]
        public void OnlyAUnitOnItsConnectionTellsAUnitTheDefault()
        {
            InlineBaseline.AssertMatches(
                ReadersOf(ProductionModule.Value, TheUnits, WhoMayReadAnOwnValue, TakesADefault),
                [],
                "WHAT: these types ask a Team or a Portfolio about a setting themselves. WHY: whoever does so has to supply the connection's default, and a wrong or a missing one changes the answer unseen. HOW: ask the unit on its connection, which knows the default.");
        }

        [TestCase(nameof(MadeUpSettings.ReadsItOnTheSpot))]
        [TestCase(nameof(MadeUpSettings.ReadsItInALambda))]
        [TestCase(nameof(MadeUpSettings.ReadsItAfterAnAwait))]
        [TestCase(nameof(MadeUpSettings.ReadsItInAQuery))]
        [TestCase(nameof(MadeUpSettings.ReadsTheOwnParentSources))]
        public void AReadOfAnOwnValueIsNamedForTheTypeThatWroteIt(string typeName)
        {
            ThenItIsNamed(typeName, TheMadeUpReadersOf(IsAnOwnValue));
        }

        [TestCase(nameof(MadeUpSettings.SuppliesADefault))]
        [TestCase(nameof(MadeUpSettings.TakesASettingAsSent))]
        [TestCase(nameof(MadeUpSettings.AsksWhatItWouldOwn))]
        [TestCase(nameof(MadeUpSettings.PassesTheMemberOn))]
        public void ACallThatSuppliesADefaultIsNamedForTheTypeThatWroteIt(string typeName)
        {
            ThenItIsNamed(typeName, TheMadeUpReadersOf(TakesADefault));
        }

        [TestCase(nameof(MadeUpSettings.ReadsTheOwningTeam))]
        [TestCase(nameof(MadeUpSettings.ReadsTheChoice))]
        [TestCase(nameof(MadeUpSettings.ReadsTheSameNameElsewhere))]
        [TestCase(nameof(MadeUpSettings.ChoosesAnOwnValue))]
        public void ReadingTheChoiceOrMakingOneIsNotNamed(string typeName)
        {
            var named = TheMadeUpReadersOf(member => IsAnOwnValue(member) || TakesADefault(member));

            Assert.That(
                named,
                Has.None.StartsWith($"{MadeUp}.{typeName} "),
                $"WHAT: the rule named {typeName}, which reads no own value. WHY: a rule that names it fails the build for what anyone may do with a unit. HOW: count only the own values, and the members that take a default, of a unit.");
        }

        // --- What the unit on its connection answers ---

        [TestCase("Team", "estimation", InheritsIt, "field 11, unit Points, categories S M; default Field 11, Points")]
        [TestCase("Team", "estimation", InheritsNothing, "field none, unit none, numbers; default none")]
        [TestCase("Team", "estimation", OwnsIt, "field 13, unit Days, categories XS XL; default Field 11, Points")]
        [TestCase("Team", "estimation", OwnsNone, "field none, unit none, numbers; default Field 11, Points")]
        [TestCase("Portfolio", "estimation", InheritsIt, "field 12, unit Hours, numbers; default Field 12, Hours")]
        [TestCase("Portfolio", "estimation", InheritsNothing, "field none, unit none, numbers; default none")]
        [TestCase("Portfolio", "estimation", OwnsIt, "field 13, unit Days, categories XS XL; default Field 12, Hours")]
        [TestCase("Portfolio", "estimation", OwnsNone, "field none, unit none, numbers; default Field 12, Hours")]
        [TestCase("Team", "parent sources", InheritsIt, "21 tracker, first field 21; default 21 tracker, Field 21")]
        [TestCase("Team", "parent sources", InheritsNothing, "tracker, first field none; default none, none")]
        [TestCase("Team", "parent sources", OwnsIt, "tracker 23, first field 23; default 21 tracker, Field 21")]
        [TestCase("Team", "parent sources", OwnsNone, "tracker, first field none; default 21 tracker, Field 21")]
        [TestCase("Portfolio", "parent sources", InheritsIt, "22, first field 22; default 22, Field 22")]
        [TestCase("Portfolio", "parent sources", InheritsNothing, "tracker, first field none; default none, none")]
        [TestCase("Portfolio", "parent sources", OwnsIt, "tracker 23, first field 23; default 22, Field 22")]
        [TestCase("Portfolio", "parent sources", OwnsNone, "tracker, first field none; default 22, Field 22")]
        [TestCase("Portfolio", "size field", InheritsIt, "field 32; default Field 32")]
        [TestCase("Portfolio", "size field", InheritsNothing, "field none; default none")]
        [TestCase("Portfolio", "size field", OwnsIt, "field 33; default Field 32")]
        [TestCase("Portfolio", "size field", OwnsNone, "field none; default Field 32")]
        [TestCase("Portfolio", "feature owner field", InheritsIt, "field 42; default Field 42")]
        [TestCase("Portfolio", "feature owner field", InheritsNothing, "field none; default none")]
        [TestCase("Portfolio", "feature owner field", OwnsIt, "field 43; default Field 42")]
        [TestCase("Portfolio", "feature owner field", OwnsNone, "field none; default Field 42")]
        [TestCase("Portfolio", "dependency field", InheritsIt, "field 52; default Field 52")]
        [TestCase("Portfolio", "dependency field", InheritsNothing, "field none; default none")]
        [TestCase("Portfolio", "dependency field", OwnsIt, "field 53; default Field 52")]
        [TestCase("Portfolio", "dependency field", OwnsNone, "field none; default Field 52")]
        public void AUnitOnItsConnectionAnswersEachInheritedSetting(string level, string setting, string situation, string expected)
        {
            var pair = AUnitOnItsConnection(level, situation);

            var answer = TheAnswerFor(setting, pair);

            Assert.That(
                answer,
                Is.EqualTo(expected),
                $"WHAT: a {level} on its connection that {situation} answered its {setting} with '{answer}'. WHY: its items would be fetched, estimated or placed under a parent by the wrong setting. HOW: the own value while the {level} owns it, also when that is none; else the default its connection holds for a {level}; else none. The name of the default is shown either way.");
        }

        [TestCase("Team", "estimation", EstimationForTeams)]
        [TestCase("Portfolio", "estimation", EstimationForPortfolios)]
        [TestCase("Team", "parent sources", ParentForTeams)]
        [TestCase("Portfolio", "parent sources", ParentForPortfolios)]
        [TestCase("Portfolio", "size field", SizeForPortfolios)]
        [TestCase("Portfolio", "feature owner field", OwnerForPortfolios)]
        [TestCase("Portfolio", "dependency field", DependencyForPortfolios)]
        public void SavingBackTheInheritedValueKeepsInheritingIt(string level, string setting, int theDefault)
        {
            var pair = AUnitOnItsConnection(level, InheritsIt);

            var outcome = WhatASaveDoes(pair, setting, theDefault);

            Assert.That(
                outcome,
                Is.EqualTo("would own nothing, inherits it"),
                $"WHAT: saving a {level} with the {setting} it inherits, as an older client does, ended in: {outcome}. WHY: the {level} would stop following its connection although nobody chose that. HOW: compare what is sent with the default the connection holds for this setting of a {level}.");
        }

        [TestCase("Team", "estimation")]
        [TestCase("Portfolio", "estimation")]
        [TestCase("Team", "parent sources")]
        [TestCase("Portfolio", "parent sources")]
        [TestCase("Portfolio", "size field")]
        [TestCase("Portfolio", "feature owner field")]
        [TestCase("Portfolio", "dependency field")]
        public void SavingAnotherValueThanTheInheritedOneOwnsIt(string level, string setting)
        {
            var pair = AUnitOnItsConnection(level, InheritsIt);

            var outcome = WhatASaveDoes(pair, setting, SomeOtherField);

            Assert.That(
                outcome,
                Is.EqualTo($"would own {SomeOtherField}, owns it"),
                $"WHAT: saving a {level} that inherits its {setting} with another field ended in: {outcome}. WHY: what someone chose for this {level} would be lost. HOW: let the {level} own the sent value, and name it as what it would own.");
        }

        [Test]
        public void AUnitCannotBePutOnNoConnectionAtAll()
        {
            var team = new Team { Name = "Crew", WorkTrackingSystemConnectionId = StoredConnection };

            var refusal = Assert.Catch(() => _ = new TeamOnItsConnection(team, null!));

            Assert.That(
                refusal,
                Is.InstanceOf<ArgumentException>().With.Message.Contains("Crew").And.Message.Contains($"{StoredConnection}"),
                $"WHAT: putting a Team on no connection gave {refusal?.GetType().Name}: {refusal?.Message}. WHY: a connection that is gone or was not read must not turn into settings that are not set. HOW: refuse with an ArgumentException that names the Team and the connection it is stored on.");
        }

        // --- A Team's metrics pages ---

        [TestCase("the work in progress")]
        [TestCase("the cycle times")]
        [TestCase("the arrivals")]
        [TestCase("what is blocked today")]
        [TestCase("what was blocked yesterday")]
        public async Task AMetricsPageShowsTheInheritedEstimateAndReadsUnitsAndConnectionsAsOftenForSixItemsAsForOne(string page)
        {
            var one = await WhenThePageIsOpened(page, items: 1);
            var six = await WhenThePageIsOpened(page, items: ManyItems);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    six.Estimates,
                    Is.EqualTo(Enumerable.Repeat(new WorkItemEstimateDto(5, "5", "Points"), ManyItems)),
                    $"WHAT: {page} of a Team that inherits its estimation showed other estimates than 5 Points on each of its {ManyItems} items. WHY: people would see no estimate, or one in another unit, without an error. HOW: take the estimate from the Team on its connection.");
                Assert.That(
                    six.Reads,
                    Is.EqualTo(one.Reads).And.GreaterThan(0),
                    $"WHAT: {page} read Teams, Portfolios and connections {one.Reads} times for one item and {six.Reads} times for {ManyItems}. WHY: a page of hundreds of items would read them hundreds of times. HOW: put the Team on its connection once, before the rows.");
            }
        }

        // --- What the rules look at ---

        private static readonly string MadeUp = typeof(MadeUpSettings.MadeUpUnit).Namespace!;

        private static readonly HashSet<string> TheMadeUpUnits = [typeof(MadeUpSettings.MadeUpUnit).FullName!, typeof(MadeUpSettings.MadeUpTeam).FullName!];

        private static bool IsAnOwnValue(string member)
            => member == "get_ParentSources" || (member.StartsWith("get_Own", StringComparison.Ordinal) && char.IsUpper(member["get_Own".Length]));

        private static bool TakesADefault(string member)
            => member.EndsWith("With", StringComparison.Ordinal) || TakesASentSetting(member);

        private static bool TakesASentSetting(string member)
            => member.EndsWith("OwnedOnceTaken", StringComparison.Ordinal)
                || (member.StartsWith("Take", StringComparison.Ordinal) && member.EndsWith("AsSent", StringComparison.Ordinal));

        /// <summary>
        /// The members of the units that find a default of the connection themselves, directly or through another member of
        /// a unit, and those that still carry the name of an answer. A unit being set up on a connection may read it.
        /// </summary>
        private static List<string> MembersThatAnswer(ModuleDefinition module, HashSet<string> units)
        {
            var members = units
                .SelectMany(unit => TypeAndItsNestedTypes(module.GetType(unit)))
                .SelectMany(type => type.Methods.Select(method => (Unit: OutermostOf(type).Name, Member: WrittenIn(type, method), Method: method)))
                .Where(entry => entry.Member != "StartOnConnection")
                .ToList();
            var answering = members
                .Where(entry => Mentions(entry.Method).Any(IsADefaultOfAConnection))
                .Select(entry => entry.Member)
                .ToHashSet(StringComparer.Ordinal);
            int known;

            do
            {
                known = answering.Count;
                var alsoAnswering = members
                    .Where(entry => Mentions(entry.Method).Any(mention => units.Contains(mention.DeclaringType.FullName) && answering.Contains(mention.Name)))
                    .Select(entry => entry.Member)
                    .ToList();
                answering.UnionWith(alsoAnswering);
            }
            while (answering.Count > known);

            return [.. members
                .Where(entry => answering.Contains(entry.Member) || NamesOfAnAnswer.Contains(PlainNameOf(entry.Member)) || TakesASentSettingButNoDefault(entry.Method))
                .Select(entry => $"{entry.Unit}.{PlainNameOf(entry.Member)}")
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal)];
        }

        private static bool IsADefaultOfAConnection(MethodReference mention)
            => mention.DeclaringType.FullName == typeof(WorkTrackingSystemConnection).FullName
                && mention.Name.StartsWith("get_", StringComparison.Ordinal)
                && (mention.Name.EndsWith("ForTeams", StringComparison.Ordinal) || mention.Name.EndsWith("ForPortfolios", StringComparison.Ordinal));

        private static bool TakesASentSettingButNoDefault(MethodDefinition method)
            => TakesASentSetting(method.Name) && method.Parameters.Count < 3;

        private static List<string> TheMadeUpReadersOf(Func<string, bool> isLookedFor)
            => ReadersOf(TestModule.Value, TheMadeUpUnits, TheMadeUpUnits, isLookedFor);

        /// <summary>
        /// Each type that mentions such a member of a unit, in code or in a query. The database mapping names members to
        /// say which column they are, which reads nothing.
        /// </summary>
        private static List<string> ReadersOf(ModuleDefinition module, HashSet<string> units, HashSet<string> allowed, Func<string, bool> isLookedFor)
            => [.. module.Types
                .SelectMany(TypeAndItsNestedTypes)
                .Select(type => (Writer: WriterOf(type), Type: type))
                .Where(entry => !allowed.Contains(entry.Writer))
                .SelectMany(entry => entry.Type.Methods
                    .SelectMany(method => Mentions(method, countsAName: entry.Writer != typeof(LighthouseAppContext).FullName))
                    .Where(mention => units.Contains(mention.DeclaringType.FullName) && isLookedFor(mention.Name))
                    .Select(mention => $"{entry.Writer} ({PlainNameOf(mention.Name)})"))
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal)];

        private static IEnumerable<MethodReference> Mentions(MethodDefinition method, bool countsAName = true)
            => method.HasBody
                ? method.Body.Instructions
                    .Where(instruction => countsAName || instruction.OpCode.Code != Code.Ldtoken)
                    .Select(instruction => instruction.Operand)
                    .OfType<MethodReference>()
                : [];

        private static string WriterOf(TypeDefinition type) => IlDependencies.DeclaringTypeOf(type.FullName.Replace('/', '+'));

        /// <summary>The member that code was written in: the compiler puts its name between angle brackets, in front of what it makes of a lambda or an async method.</summary>
        private static string WrittenIn(TypeDefinition type, MethodDefinition method)
            => new[] { type.Name, method.Name }
                .Where(name => name.StartsWith('<') && name.IndexOf('>') > 1)
                .Select(name => name[1..name.IndexOf('>')])
                .FirstOrDefault(method.Name);

        private static string PlainNameOf(string member)
            => member.StartsWith("get_", StringComparison.Ordinal) || member.StartsWith("set_", StringComparison.Ordinal) ? member[4..] : member;

        private static TypeDefinition OutermostOf(TypeDefinition type) => type.DeclaringType is null ? type : OutermostOf(type.DeclaringType);

        private static IEnumerable<TypeDefinition> TypeAndItsNestedTypes(TypeDefinition type)
            => [type, .. type.NestedTypes.SelectMany(TypeAndItsNestedTypes)];

        private static void ThenItIsNamed(string typeName, List<string> named)
            => Assert.That(
                named,
                Has.Some.StartsWith($"{MadeUp}.{typeName} "),
                $"WHAT: the rule did not name {typeName} (it named: {string.Join(", ", named)}). WHY: a way of reading that the rule cannot see lets code take a unit's own value for the answer. HOW: count every mention of such a member against the type that wrote it.");

        // --- A unit on its connection, and what it is asked ---

        private static UnitOnItsConnection AUnitOnItsConnection(string level, string situation)
        {
            var connection = AConnection(
                teamsHaveDefaults: situation != InheritsNothing || level == "Portfolio",
                portfoliosHaveDefaults: situation != InheritsNothing || level == "Team");

            if (level == "Team")
            {
                var team = new Team { Id = 3, Name = "Crew", StoredOn = connection };
                OwnWhatEveryUnitMayOwn(team, situation);
                return new TeamOnItsConnection(team, connection);
            }

            var portfolio = new Portfolio { Id = 3, Name = "Roadmap", StoredOn = connection };
            OwnWhatEveryUnitMayOwn(portfolio, situation);
            OwnWhatAPortfolioMayOwn(portfolio, situation);
            return new PortfolioOnItsConnection(portfolio, connection);
        }

        private static void OwnWhatEveryUnitMayOwn(Unit unit, string situation)
        {
            if (situation == OwnsIt)
            {
                unit.OwnEstimation(new EstimationBundle(OwnEstimation, "Days", true, ["XS", "XL"]));
                unit.OwnParentSources(ParentSources.Of([ParentSourceEntry.TrackerParent, ParentSourceEntry.Field(OwnParent)]).List!);
            }
            else if (situation == OwnsNone)
            {
                unit.OwnEstimation(EstimationBundle.None);
                unit.OwnParentSources(ParentSources.OnlyTheTrackersOwnParent);
            }
        }

        private static void OwnWhatAPortfolioMayOwn(Portfolio portfolio, string situation)
        {
            if (situation is not (OwnsIt or OwnsNone))
            {
                return;
            }

            portfolio.OwnSizeEstimateField(situation == OwnsIt ? OwnSize : null);
            portfolio.OwnFeatureOwnerField(situation == OwnsIt ? OwnOwner : null);
            portfolio.OwnDependencyField(situation == OwnsIt ? OwnDependency : null);
        }

        private static WorkTrackingSystemConnection AConnection(bool teamsHaveDefaults, bool portfoliosHaveDefaults)
        {
            var connection = new WorkTrackingSystemConnection { Id = StoredConnection, Name = "Tracker" };
            int[] fields = [EstimationForTeams, EstimationForPortfolios, ParentForTeams, ParentForPortfolios, SizeForPortfolios, OwnerForPortfolios, DependencyForPortfolios];
            connection.AdditionalFieldDefinitions.AddRange(fields.Select(field => new AdditionalFieldDefinition { Id = field, DisplayName = $"Field {field}", Reference = $"field_{field}" }));

            if (teamsHaveDefaults)
            {
                connection.EstimationForTeams = new EstimationBundle(EstimationForTeams, "Points", true, ["S", "M"]);
                connection.SetParentSourcesDefaultForTeams(ParentSources.Of([ParentSourceEntry.Field(ParentForTeams), ParentSourceEntry.TrackerParent]).List!);
            }

            if (portfoliosHaveDefaults)
            {
                connection.EstimationForPortfolios = new EstimationBundle(EstimationForPortfolios, "Hours", false, []);
                connection.SetParentSourcesDefaultForPortfolios(ParentSources.Of([ParentSourceEntry.Field(ParentForPortfolios)]).List!);
                connection.SizeEstimateFieldForPortfolios = SizeForPortfolios;
                connection.FeatureOwnerFieldForPortfolios = OwnerForPortfolios;
                connection.DependencyFieldForPortfolios = DependencyForPortfolios;
            }

            return connection;
        }

        private static string TheAnswerFor(string setting, UnitOnItsConnection pair) => setting switch
        {
            "estimation" => $"{InWords(TheEstimationOf(pair))}; default {Asked(pair, "EstimationDefaultName") ?? "none"}",
            "parent sources" => $"{InWords((ParentSources?)Asked(pair, "TheEffectiveParentSources"))}, first field {Asked(pair, "ParentOverrideAdditionalFieldDefinitionId") ?? "none"}; default {InWords((ParentSources?)Asked(pair, "TheParentSourcesDefault"))}, {Asked(pair, "ParentOverrideDefaultName") ?? "none"}",
            "size field" => TheFieldOf(pair, "SizeEstimateAdditionalFieldDefinitionId", "SizeEstimateFieldDefaultName"),
            "feature owner field" => TheFieldOf(pair, "FeatureOwnerAdditionalFieldDefinitionId", "FeatureOwnerFieldDefaultName"),
            _ => TheFieldOf(pair, "DependencyOverrideAdditionalFieldDefinitionId", "DependencyFieldDefaultName"),
        };

        private static string TheFieldOf(UnitOnItsConnection pair, string field, string defaultName)
            => $"field {Asked(pair, field) ?? "none"}; default {Asked(pair, defaultName) ?? "none"}";

        /// <summary>The estimation as the pages read it part by part, which has to be the one piece it also answers with.</summary>
        private static EstimationBundle TheEstimationOf(UnitOnItsConnection pair)
        {
            var inParts = new EstimationBundle(
                (int?)Asked(pair, "EstimationAdditionalFieldDefinitionId"),
                (string?)Asked(pair, "EstimationUnit"),
                (bool)Asked(pair, "UseNonNumericEstimation")!,
                (IEnumerable<string>)Asked(pair, "EstimationCategoryValues")!);
            var asOnePiece = Asked(pair, "EffectiveEstimation");

            Assert.That(
                asOnePiece,
                Is.EqualTo(inParts),
                "WHAT: the estimation asked for part by part is not the estimation asked for as one piece. WHY: a field would be read with another estimation's unit or categories. HOW: answer each part from the one estimation.");
            return inParts;
        }

        private static string InWords(EstimationBundle estimation)
        {
            var kind = estimation.UseNonNumericEstimation ? $"categories {string.Join(' ', estimation.CategoryValues)}" : "numbers";
            return $"field {estimation.AdditionalFieldDefinitionId?.ToString() ?? "none"}, unit {estimation.Unit ?? "none"}, {kind}";
        }

        private static string InWords(ParentSources? sources)
            => sources is null ? "none" : string.Join(' ', sources.Entries.Select(entry => entry.AdditionalFieldDefinitionId?.ToString() ?? "tracker"));

        private static object? Asked(UnitOnItsConnection pair, string member)
            => Call(pair, member, pair.GetType().GetProperty(member)?.GetMethod ?? pair.GetType().GetMethod(member, Type.EmptyTypes));

        private static object? Told(UnitOnItsConnection pair, string member, object sent)
            => Call(pair, member, Array.Find(pair.GetType().GetMethods(), method => method.Name == member && method.GetParameters().Length == 2), null, sent);

        private static object? Call(UnitOnItsConnection pair, string member, MethodInfo? found, params object?[] arguments)
        {
            if (found is null)
            {
                Assert.Fail($"WHAT: {pair.GetType().Name} has no {member}. WHY: the {pair.Unit.GetType().Name} alone must not answer it, so nothing would. HOW: let the unit on its connection answer it, under this name.");
            }

            return found!.Invoke(pair, arguments);
        }

        /// <summary>A save that says nothing about where the setting comes from, as a client that does not know of defaults sends it.</summary>
        private static string WhatASaveDoes(UnitOnItsConnection pair, string setting, int sentField)
        {
            (string Member, Func<bool> Inherits) about = setting switch
            {
                "estimation" => ("Estimation", () => pair.Unit.FollowsEstimationDefault),
                "parent sources" => ("ParentOverride", () => pair.Unit.FollowsParentOverrideDefault),
                "size field" => ("SizeEstimateField", () => ((Portfolio)pair.Unit).FollowsSizeEstimateFieldDefault),
                "feature owner field" => ("FeatureOwnerField", () => ((Portfolio)pair.Unit).FollowsFeatureOwnerFieldDefault),
                _ => ("DependencyField", () => ((Portfolio)pair.Unit).FollowsDependencyFieldDefault),
            };
            object sent = setting == "estimation" ? TheInheritedEstimationReadFrom(sentField, pair) : sentField;

            var owned = Told(pair, $"{about.Member}OwnedOnceTaken", sent);
            Told(pair, $"Take{about.Member}AsSent", sent);

            return $"would own {owned ?? "nothing"}, {(about.Inherits() ? InheritsIt : "owns it")}";
        }

        private static EstimationBundle TheInheritedEstimationReadFrom(int field, UnitOnItsConnection pair)
            => (pair.Unit is Team ? pair.Connection.EstimationForTeams : pair.Connection.EstimationForPortfolios).PointingAt(field);

        // --- A Team's metrics pages, counted ---

        private static async Task<(List<WorkItemEstimateDto?> Estimates, int Reads)> WhenThePageIsOpened(string page, int items)
        {
            var reads = new ReadsOfUnitsAndConnections();
            using var harness = UnitPorts.NewHarness(services => RegisterTheMetricsPages(services, reads));
            var teamId = await GivenATeamThatInheritsItsEstimation(harness, items);

            using var scope = harness.NewScope();
            var controller = ActivatorUtilities.CreateInstance<TeamMetricsController>(scope.ServiceProvider, OpenToTheReader.EveryUnitOf(scope.ServiceProvider));
            reads.StartAfresh();
            var estimates = EstimatesShownOn(page, controller, teamId);

            return (estimates, reads.Count);
        }

        /// <summary>The rows are read through before the count is taken, because some pages make a row only when it is read.</summary>
        private static List<WorkItemEstimateDto?> EstimatesShownOn(string page, TeamMetricsController controller, int teamId)
        {
            IEnumerable<WorkItemDto> rows = page switch
            {
                "the work in progress" => Shown(controller.GetCurrentWipForTeam(teamId, Today)),
                "the cycle times" => Shown(controller.GetCycleTimeDataForTeam(teamId, Today.AddDays(-30), Today)),
                "the arrivals" => Shown(controller.GetArrivals(teamId, Today.AddDays(-30), Today)).WorkItemsPerUnitOfTime.Values.SelectMany(day => day),
                "what is blocked today" => Shown(controller.GetBlockedItemsAtDate(teamId, Today)),
                _ => Shown(controller.GetBlockedItemsAtDate(teamId, Today.AddDays(-1))),
            };

            return [.. rows.Select(row => row.Estimate)];
        }

        private static T Shown<T>(ActionResult<T> response) => (T)((ObjectResult)response.Result!).Value!;

        private static async Task<int> GivenATeamThatInheritsItsEstimation(ServicePortHarness harness, int items)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

            var connection = new WorkTrackingSystemConnection { Name = "Tracker", WorkTrackingSystem = WorkTrackingSystems.Csv };
            connection.EstimationForTeams = new EstimationBundle(EstimationForTeams, "Points", false, []);
            context.Add(connection);
            await context.SaveChangesAsync();

            var team = new Team { Name = "Crew", StoredOn = connection };
            context.Add(team);
            await context.SaveChangesAsync();

            var workItems = Enumerable.Range(1, items).Select(number => AnItemOf(team, number)).ToList();
            context.AddRange(workItems);
            await context.SaveChangesAsync();

            context.AddRange(workItems.Select(item => new WorkItemBlockedTransition { WorkItemId = item.Id, EnteredAt = Today.AddDays(-10) }));
            await context.SaveChangesAsync();

            return team.Id;
        }

        private static WorkItem AnItemOf(Team team, int number)
        {
            var item = new WorkItem { ReferenceId = $"WI-{number}", Name = $"Item {number}", Order = $"{number}", Team = team };
            item.AdditionalFieldValues[EstimationForTeams] = "5";
            return item;
        }

        private static void RegisterTheMetricsPages(IServiceCollection services, ReadsOfUnitsAndConnections reads)
        {
            services.ConfigureDbContext<LighthouseAppContext>(options => options.AddInterceptors(reads));
            services.AddScoped<IWorkItemRepository, WorkItemRepository>();
            services.AddScoped<IWorkItemBlockedTransitionRepository, WorkItemBlockedTransitionRepository>();
            services.AddScoped(provider => TheMetricsOver(provider.GetRequiredService<IWorkItemRepository>()));
            services.AddScoped(provider => TheListsOver(provider.GetRequiredService<IWorkItemRepository>()));

            services.AddSingleton(EveryItemIsBlocked());
            services.AddSingleton(NoBlackoutDays());
            services.AddSingleton<IChartBlackoutDays, ChartBlackoutDays>();
            services.AddTheItemsPerDayOfAUnit();
            services.AddSingleton(Mock.Of<IThroughputViewQuery>());
            services.AddScoped<LeafUnitBlockedHistory>();
            services.AddScoped<UpperUnitBlockedHistory>();
            services.AddScoped<IBlockedHistoryQuery, BlockedHistoryQuery>();
            services.AddSingleton(Mock.Of<IFeatureBlockedTransitionRepository>());
            services.AddSingleton(Mock.Of<IUnitThroughput>());
            services.AddSingleton(Mock.Of<IUnitSizeMetrics>());
            services.AddSingleton(Mock.Of<ISleRisk>());
            services.AddSingleton(Mock.Of<IWorkOnFeatures>());
            services.AddSingleton(Mock.Of<IUpperUnitItems>());
            services.AddScoped<IOverTimeHistory, OverTimeHistory>();
            services.AddSingleton(Mock.Of<IBlockedCountSnapshotRepository>());
            services.AddSingleton(Mock.Of<IPercentilesOverTimeSeriesQuery>());
            services.AddSingleton(Mock.Of<IProcessBehaviorSeriesQuery>());
            services.AddSingleton(Mock.Of<IWithinSleInfoQuery>());
            services.AddSingleton(Mock.Of<IWithinSleOverTimeSeriesQuery>());
            services.AddSingleton(Mock.Of<IItemForecastReader>());
            services.AddScoped<IFeatureForecastContext, FeatureForecastContextReader>();
        }

        private static IBlockedItemService EveryItemIsBlocked()
        {
            var blocked = new Mock<IBlockedItemService>();
            blocked.Setup(service => service.IsBlocked(It.IsAny<WorkItem>(), It.IsAny<Team>())).Returns(true);
            return blocked.Object;
        }

        private static IBlackoutPeriodService NoBlackoutDays()
        {
            var blackouts = new Mock<IBlackoutPeriodService>();
            blackouts.Setup(service => service.GetEffectiveBlackoutDays(It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns([]);
            return blackouts.Object;
        }

        /// <summary>Every metric is about all the items the Team has stored, so a page shows as many rows as there are items.</summary>
        private static IUnitMetrics TheMetricsOver(IWorkItemRepository items)
        {
            var metrics = new Mock<IUnitMetrics>();
            metrics
                .Setup(service => service.StartedItems(It.IsAny<Unit>(), It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .Returns((Unit leafUnit, DateTime _, DateTime _) => new RunChartData(new Dictionary<int, List<WorkItemBase>> { [0] = [.. items.ItemsOfTeam(leafUnit.Id)] }));
            return metrics.Object;
        }

        private static ILeafUnitItems TheListsOver(IWorkItemRepository items)
        {
            var lists = new Mock<ILeafUnitItems>();
            lists
                .Setup(reader => reader.InProgressOn(It.IsAny<Team>(), It.IsAny<DateTime>()))
                .Returns((Team leafUnit, DateTime _) => items.ItemsOfTeam(leafUnit.Id));
            lists
                .Setup(reader => reader.ToDoOrInProgress(It.IsAny<Team>()))
                .Returns((Team leafUnit) => [.. items.ItemsOfTeam(leafUnit.Id)]);
            lists
                .Setup(reader => reader.CycleTimeData(It.IsAny<Team>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<int?>()))
                .Returns((Team leafUnit, DateTime _, DateTime _, int? _) => [.. items.ItemsOfTeam(leafUnit.Id).Select(item => new CycleTimeWorkItem(item, []))]);
            return lists.Object;
        }

        /// <summary>Counts each statement that reads a Team, a Portfolio or a connection, by the table's name in the database.</summary>
        private sealed class ReadsOfUnitsAndConnections : DbCommandInterceptor
        {
            private static readonly string[] Tables = ["\"Teams\"", "\"Portfolios\"", "\"WorkTrackingSystemConnections\""];

            private int count;

            public int Count => count;

            public void StartAfresh() => count = 0;

            public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
            {
                NoteItIfItReadsOne(command);
                return result;
            }

            public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
            {
                NoteItIfItReadsOne(command);
                return ValueTask.FromResult(result);
            }

            private void NoteItIfItReadsOne(DbCommand command)
            {
                if (command.CommandText.StartsWith("SELECT", StringComparison.Ordinal)
                    && Tables.Any(table => command.CommandText.Contains(table, StringComparison.Ordinal)))
                {
                    Interlocked.Increment(ref count);
                }
            }
        }
    }
}

namespace Lighthouse.Backend.Tests.Acceptance.DataOwnership.MadeUpSettings
{
    /// <summary>Stands for what a Team and a Portfolio share.</summary>
    internal abstract class MadeUpUnit
    {
        public WorkTrackingSystemConnection? Tracker { get; set; }

        public int? OwnSizeEstimateFieldDefinitionId { get; private set; }

        public string? ParentSources { get; private set; }

        public string? OwningTeam { get; set; }

        public SettingSource SizeEstimateFieldSource { get; private set; }

        public int? ReadsWhatEachLevelOverrides => WhatEachLevelOverrides;

        public string? ReadsTheDefaultOnTheSpot => Tracker?.EstimationForTeams.Unit;

        public int? ReadsItThroughAnother => ReadsTheDefaultOnTheSpot?.Length;

        public string? EstimationUnit => ParentSources;

        protected virtual int? WhatEachLevelOverrides => null;

        public Func<int?> ReadsItInALambda() => () => Tracker?.SizeEstimateFieldForPortfolios;

        public async Task<int?> ReadsItAfterAnAwait()
        {
            await Task.Yield();
            return Tracker?.DependencyFieldForPortfolios;
        }

        public int? SizeEstimateFieldOwnedOnceTaken(SettingSource? sentSource, int? sentField) => sentSource is null ? OwnSizeEstimateFieldDefinitionId : sentField;

        public void TakeSizeEstimateFieldAsSent(SettingSource? sentSource, int? sentField) => Own(sentSource is null ? OwnSizeEstimateFieldDefinitionId : sentField);

        public void TakeFeatureOwnerFieldAsSent(SettingSource? sentSource, int? sentField, int? theDefault) => Own(sentSource is null ? theDefault : sentField);

        public int? SizeEstimateFieldWith(int? theDefault) => OwnSizeEstimateFieldDefinitionId ?? theDefault;

        public void StartOnConnection(WorkTrackingSystemConnection connection)
        {
            Tracker = connection;
            OwningTeam = $"{connection.SizeEstimateFieldForPortfolios}";
        }

        public void Own(int? field)
        {
            OwnSizeEstimateFieldDefinitionId = field;
            ParentSources = $"{field}";
            SizeEstimateFieldSource = SettingSource.Own;
        }
    }

    internal sealed class MadeUpTeam : MadeUpUnit
    {
        protected override int? WhatEachLevelOverrides => Tracker?.ParentOverrideForTeams;
    }

    internal sealed class SomethingElse
    {
        public string? ParentSources { get; set; }
    }

    internal sealed class ReadsItOnTheSpot
    {
        public int? Of(MadeUpUnit unit) => unit.OwnSizeEstimateFieldDefinitionId;
    }

    internal sealed class ReadsItInALambda
    {
        public Func<MadeUpUnit, int?> Later() => unit => unit.OwnSizeEstimateFieldDefinitionId;
    }

    internal sealed class ReadsItAfterAnAwait
    {
        public async Task<int?> Of(MadeUpUnit unit)
        {
            await Task.Yield();
            return unit.OwnSizeEstimateFieldDefinitionId;
        }
    }

    internal sealed class ReadsItInAQuery
    {
        public Expression<Func<MadeUpUnit, int?>> Of() => unit => unit.OwnSizeEstimateFieldDefinitionId;
    }

    internal sealed class ReadsTheOwnParentSources
    {
        public string? Of(MadeUpUnit unit) => unit.ParentSources;
    }

    internal sealed class SuppliesADefault
    {
        public int? To(MadeUpUnit unit) => unit.SizeEstimateFieldWith(null);
    }

    internal sealed class TakesASettingAsSent
    {
        public void To(MadeUpUnit unit) => unit.TakeFeatureOwnerFieldAsSent(null, 1, null);
    }

    internal sealed class AsksWhatItWouldOwn
    {
        public int? Of(MadeUpUnit unit) => unit.SizeEstimateFieldOwnedOnceTaken(null, 1);
    }

    internal sealed class PassesTheMemberOn
    {
        public Func<int?, int?> Of(MadeUpUnit unit) => unit.SizeEstimateFieldWith;
    }

    internal sealed class ReadsTheOwningTeam
    {
        public string? Of(MadeUpUnit unit) => unit.OwningTeam;
    }

    internal sealed class ReadsTheChoice
    {
        public SettingSource Of(MadeUpUnit unit) => unit.SizeEstimateFieldSource;
    }

    internal sealed class ReadsTheSameNameElsewhere
    {
        public string? Of(SomethingElse something) => something.ParentSources;
    }

    internal sealed class ChoosesAnOwnValue
    {
        public void For(MadeUpUnit unit) => unit.Own(1);
    }
}
