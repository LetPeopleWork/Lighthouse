using System.Linq.Expressions;
using System.Text.RegularExpressions;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Tests.Architecture.FeatureWorkUnitFixtures;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// The work a Feature holds for a unit names that unit by its id and nothing more, so code that wants the unit
    /// asks the Organisation port for it. Reading the Team off a piece of Feature work, the Teams off a Feature or
    /// the Teams off a Portfolio is therefore forbidden, and so is loading or mapping them. The list of readers is
    /// empty and compared in both directions, so a newcomer fails and is named. Only the types that declare the
    /// navigations or map them in the model are exempt, a closed set written next to the rule; a type in it may
    /// stop using a member without this rule failing. The comparison is driven here with made-up types in a fixture
    /// namespace, which stand in for the real members, because the failure cannot be shown on the real code without
    /// breaking it, and because the rule must keep compiling once the real navigations are gone.
    /// </summary>
    [TestFixture]
    public class FeatureWorkHoldsTheLeafUnitIdArchUnitTest
    {
        private const string AnyNamespace = ".*";

        private const string FixtureNamespace = @"^Lighthouse\.Backend\.Tests\.Architecture\.FeatureWorkUnitFixtures$";

        /// <summary>Code that reads, sets, loads or maps a unit through work, a Feature or a Portfolio, written "Type.Member uses Owner.Property". Never add an entry.</summary>
        private static readonly string[] ReadersOfTheUnitsOfFeatureWork = [];

        /// <summary>The types that declare the navigations or map them in the model. Never add an entry.</summary>
        private static readonly string[] DeclarersOfTheNavigations =
        [
            typeof(FeatureWork).FullName!,
            typeof(Feature).FullName!,
            typeof(Portfolio).FullName!,
            typeof(LighthouseAppContext).FullName!,
        ];

        private static readonly (string Owner, string Property)[] ForbiddenMembers =
        [
            ("Lighthouse.Backend.Models.FeatureWork", "Team"),
            ("Lighthouse.Backend.Models.Feature", "Teams"),
            ("Lighthouse.Backend.Models.Portfolio", "Teams"),
        ];

        private static readonly (string Owner, string Property)[] MadeUpForbiddenMembers =
        [
            (typeof(MadeUpWorkHoldingATeam).FullName!, nameof(MadeUpWorkHoldingATeam.Team)),
            (typeof(MadeUpFeatureHoldingTeams).FullName!, nameof(MadeUpFeatureHoldingTeams.Teams)),
            (typeof(MadeUpPortfolioHoldingTeams).FullName!, nameof(MadeUpPortfolioHoldingTeams.Teams)),
        ];

        private static readonly OpCode[] OpCodesThatUseAMember = [OpCodes.Call, OpCodes.Callvirt, OpCodes.Ldftn, OpCodes.Ldvirtftn, OpCodes.Ldtoken];

        private static readonly Lazy<ModuleDefinition> FixtureModule = new(() => IlDependencies.ReadModule(typeof(MadeUpWorkHoldingATeam).Assembly));

        private static readonly Lazy<ModuleDefinition> ProductionModule = new(() => IlDependencies.ReadModule(typeof(Feature).Assembly));

        private static readonly Lazy<List<UnitUse>> ProductionUses = new(() => UsesIn(ProductionModule.Value, AnyNamespace, ForbiddenMembers));

        private static readonly Lazy<List<UnitUse>> FixtureUses = new(() => UsesIn(FixtureModule.Value, FixtureNamespace, MadeUpForbiddenMembers));

        // ---- The real code ----

        [Test]
        public void NothingReadsTheUnitsOfAFeatureItsWorkOrAPortfolio_SoTheListOfReadersIsEmpty()
        {
            Assert.That(
                ProductionModule.Value.Types.Select(type => type.FullName),
                Does.Contain(typeof(FeatureWork).FullName).And.Contain(typeof(Feature).FullName).And.Contain(typeof(Portfolio).FullName),
                "the scan no longer sees the work, the Feature and the Portfolio, so this check proves nothing");

            AssertTheReadersAreExactly(ProductionUses.Value, DeclarersOfTheNavigations, ReadersOfTheUnitsOfFeatureWork);
        }

        // ---- The two-way comparison, driven with made-up types ----

        [Test]
        public void AMadeUpReaderOfTheTeamOfWorkTheTeamsOfAFeatureOrTheTeamsOfAPortfolio_FailsAndIsNamedWithTheMember()
        {
            var failure = Assert.Throws<AssertionException>(() => AssertTheReadersAreExactly(FixtureUses.Value, [], []));

            Assert.That(
                failure!.Message,
                Does.Contain($"{typeof(MadeUpReaderOfTheTeamOfWork).FullName}.{nameof(MadeUpReaderOfTheTeamOfWork.TeamOf)} uses {typeof(MadeUpWorkHoldingATeam).FullName}.{nameof(MadeUpWorkHoldingATeam.Team)}")
                    .And.Contain($"{typeof(MadeUpSetterOfTheTeamOfWork).FullName}.{nameof(MadeUpSetterOfTheTeamOfWork.Assign)} uses {typeof(MadeUpWorkHoldingATeam).FullName}.{nameof(MadeUpWorkHoldingATeam.Team)}")
                    .And.Contain($"{typeof(MadeUpReaderOfTheTeamsOfAFeature).FullName}.{nameof(MadeUpReaderOfTheTeamsOfAFeature.TeamsOf)} uses {typeof(MadeUpFeatureHoldingTeams).FullName}.{nameof(MadeUpFeatureHoldingTeams.Teams)}")
                    .And.Contain($"{typeof(MadeUpReaderOfTheTeamsOfAPortfolio).FullName}.{nameof(MadeUpReaderOfTheTeamsOfAPortfolio.TeamsOf)} uses {typeof(MadeUpPortfolioHoldingTeams).FullName}.{nameof(MadeUpPortfolioHoldingTeams.Teams)}"));
        }

        [Test]
        public void AMadeUpReaderInsideALambda_IsNamedWithTheTypeThatWroteTheLambda()
        {
            var failure = Assert.Throws<AssertionException>(() => AssertTheReadersAreExactly(FixtureUses.Value, [], []));

            Assert.That(
                failure!.Message,
                Does.Contain($"{typeof(MadeUpReaderOfTheTeamsOfFeaturesInALambda).FullName}.")
                    .And.Contain($"uses {typeof(MadeUpFeatureHoldingTeams).FullName}.{nameof(MadeUpFeatureHoldingTeams.Teams)}")
                    .And.Not.Contain($"{typeof(MadeUpReaderOfTheTeamsOfFeaturesInALambda).FullName}+<"));
        }

        [Test]
        public void AMadeUpQueryThatLoadsTheTeamOfWork_FailsAndIsNamed()
        {
            var failure = Assert.Throws<AssertionException>(() => AssertTheReadersAreExactly(FixtureUses.Value, [], []));

            Assert.That(
                failure!.Message,
                Does.Contain($"{typeof(MadeUpQueryLoadingTheTeamOfWork).FullName}.")
                    .And.Contain($"uses {typeof(MadeUpWorkHoldingATeam).FullName}.{nameof(MadeUpWorkHoldingATeam.Team)}"));
        }

        [Test]
        public void AMadeUpTypeThatOnlyHoldsTheUnitId_IsNotNamed()
        {
            var failure = Assert.Throws<AssertionException>(() => AssertTheReadersAreExactly(FixtureUses.Value, [], []));

            Assert.That(
                failure!.Message,
                Does.Not.Contain(typeof(MadeUpReaderOfTheUnitIdOfWork).FullName)
                    .And.Not.Contain(typeof(MadeUpDtoWithTeamsOfItsOwn).FullName),
                "reading the id, or a member merely called Teams elsewhere, is not a read of the unit");
        }

        [Test]
        public void AMadeUpDeclarerOfTheNavigations_IsNotNamedWhileItIsExemptAndIsNamedWhenItIsNot()
        {
            var declarer = typeof(MadeUpDeclarerOfTheNavigations).FullName!;

            var withoutTheExemption = Assert.Throws<AssertionException>(() => AssertTheReadersAreExactly(FixtureUses.Value, [], []));
            var withTheExemption = Assert.Throws<AssertionException>(() => AssertTheReadersAreExactly(FixtureUses.Value, [declarer], []));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(withoutTheExemption!.Message, Does.Contain(declarer), "outside the exempt set the declarer is a reader and must be named");
                Assert.That(withTheExemption!.Message, Does.Not.Contain(declarer), "a type in the exempt set may use the members it declares");
            }
        }

        [Test]
        public void AListedReaderThatNoLongerReads_FailsAndIsNamedUntilItIsDeleted()
        {
            var stale = $"{typeof(MadeUpReaderOfTheUnitIdOfWork).FullName}.{nameof(MadeUpReaderOfTheUnitIdOfWork.UnitIdOf)} uses {typeof(MadeUpWorkHoldingATeam).FullName}.{nameof(MadeUpWorkHoldingATeam.Team)}";
            var listed = ReadersIn(FixtureUses.Value, []).Append(stale).ToList();

            var failure = Assert.Throws<AssertionException>(() => AssertTheReadersAreExactly(FixtureUses.Value, [], listed));

            Assert.That(failure!.Message, Does.Contain(stale).And.Contain("delete"));
        }

        [Test]
        public void AListWrittenExactlyAsTheMadeUpTypesOffend_Passes()
        {
            var listed = ReadersIn(FixtureUses.Value, []);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(listed, Is.Not.Empty, "the made-up types no longer read a unit, so this check proves nothing");
                Assert.DoesNotThrow(() => AssertTheReadersAreExactly(FixtureUses.Value, [], listed));
            }
        }

        // ---- The scan the comparison is fed from ----

        private static void AssertTheReadersAreExactly(IReadOnlyCollection<UnitUse> uses, IReadOnlyCollection<string> exemptDeclarers, IEnumerable<string> listed)
            => InlineBaseline.AssertMatches(
                ReadersIn(uses, exemptDeclarers),
                listed,
                "A Feature's work holds the id of its unit only: use the id, and ask the Organisation port for names and Teams.");

        private static List<string> ReadersIn(IReadOnlyCollection<UnitUse> uses, IReadOnlyCollection<string> exemptDeclarers)
            => [.. uses
                .Where(use => !exemptDeclarers.Contains(use.Writer))
                .Select(use => $"{use.Writer}.{use.Member} uses {use.Owner}.{use.Property}")
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal)];

        // Read from the compiled IL: a call to, or a handle on, the getter or setter of a forbidden member, in any
        // method body. A lambda or async method counts for the type that wrote it. A query that includes the member
        // or a model that maps it loads the member's handle, and that is a use too.
        private static List<UnitUse> UsesIn(ModuleDefinition module, string namespacePattern, IReadOnlyCollection<(string Owner, string Property)> forbiddenMembers)
            => [.. module.Types
                .Where(type => Regex.IsMatch(type.Namespace, namespacePattern, RegexOptions.None, TimeSpan.FromSeconds(1)))
                .SelectMany(TypeAndItsNestedTypes)
                .SelectMany(type => type.Methods.Where(method => method.HasBody).SelectMany(method => method.Body.Instructions
                    .Where(instruction => OpCodesThatUseAMember.Contains(instruction.OpCode) && instruction.Operand is MethodReference)
                    .Select(instruction => (MethodReference)instruction.Operand)
                    .SelectMany(called => forbiddenMembers
                        .Where(forbidden => called.DeclaringType.FullName == forbidden.Owner
                            && (called.Name == $"get_{forbidden.Property}" || called.Name == $"set_{forbidden.Property}"))
                        .Select(forbidden => UseBy(type, method, forbidden)))))
                .Distinct()];

        private static UnitUse UseBy(TypeDefinition type, MethodDefinition method, (string Owner, string Property) forbidden)
        {
            var typeName = type.FullName.Replace('/', '+');
            var writer = IlDependencies.DeclaringTypeOf(typeName);
            var compilerMadeLevel = typeName[writer.Length..].TrimStart('+');

            return new UnitUse(writer, compilerMadeLevel.Length == 0 ? method.Name : $"{compilerMadeLevel}.{method.Name}", forbidden.Owner, forbidden.Property);
        }

        private static IEnumerable<TypeDefinition> TypeAndItsNestedTypes(TypeDefinition type)
            => [type, .. type.NestedTypes.SelectMany(TypeAndItsNestedTypes)];

        private sealed record UnitUse(string Writer, string Member, string Owner, string Property);
    }
}

namespace Lighthouse.Backend.Tests.Architecture.FeatureWorkUnitFixtures
{
    internal sealed class MadeUpWorkHoldingATeam
    {
        public Team Team { get; set; } = null!;

        public int TeamId { get; set; }
    }

    internal sealed class MadeUpFeatureHoldingTeams
    {
        public IEnumerable<Team> Teams { get; } = [];
    }

    internal sealed class MadeUpPortfolioHoldingTeams
    {
        public List<Team> Teams { get; } = [];
    }

    internal sealed class MadeUpReaderOfTheTeamOfWork
    {
        public Team TeamOf(MadeUpWorkHoldingATeam work) => work.Team;
    }

    internal sealed class MadeUpSetterOfTheTeamOfWork
    {
        public void Assign(MadeUpWorkHoldingATeam work, Team team) => work.Team = team;
    }

    internal sealed class MadeUpReaderOfTheTeamsOfAFeature
    {
        public IEnumerable<Team> TeamsOf(MadeUpFeatureHoldingTeams feature) => feature.Teams;
    }

    internal sealed class MadeUpReaderOfTheTeamsOfAPortfolio
    {
        public List<Team> TeamsOf(MadeUpPortfolioHoldingTeams portfolio) => portfolio.Teams;
    }

    internal sealed class MadeUpReaderOfTheTeamsOfFeaturesInALambda
    {
        public Func<IEnumerable<MadeUpFeatureHoldingTeams>, int> CountTeams { get; } = features => features.SelectMany(feature => feature.Teams).Count();
    }

    internal sealed class MadeUpReaderOfTheUnitIdOfWork
    {
        public int UnitIdOf(MadeUpWorkHoldingATeam work) => work.TeamId;
    }

    internal sealed class MadeUpQueryLoadingTheTeamOfWork
    {
        public Expression<Func<MadeUpWorkHoldingATeam, Team>> TheLoadedMember { get; } = work => work.Team;
    }

    internal sealed class MadeUpDtoWithTeamsOfItsOwn
    {
        public List<string> Teams { get; } = [];

        public int Count => Teams.Count;
    }

    internal sealed class MadeUpDeclarerOfTheNavigations
    {
        public IEnumerable<Team> TeamsOf(MadeUpFeatureHoldingTeams feature) => feature.Teams;
    }
}
