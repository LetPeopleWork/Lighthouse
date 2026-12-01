using System.Text.RegularExpressions;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.Extensions.DependencyInjection;
using Mono.Cecil;

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// How the architecture rules tell a production type that reads or writes a Team or a Portfolio through a
    /// repository from one that does not, kept in one place. A type counts when it holds, resolves or calls the
    /// generic repository of Teams or of Portfolios, or the concrete Team or Portfolio repository. A call to a
    /// member that the portfolio repository inherits from the generic one counts too, while a call to one of
    /// the portfolio repository's own named reads does not: those are a narrowed read port of their own. The
    /// composition root and the persistence adapters are the only allowed holders.
    /// </summary>
    internal static class UnitRepositoryRecognition
    {
        private static readonly string[] ConcreteRepositories =
        [
            typeof(TeamRepository).FullName!,
            typeof(PortfolioRepository).FullName!,
        ];

        /// <summary>The namespace the controls below live in, to ask the rule about them alone.</summary>
        public static readonly string ControlsNamespacePattern = $"^{Regex.Escape(typeof(UnitRepositoryRecognition).Namespace!)}$";

        /// <summary>The production types in the namespaces matching the pattern that depend on a unit repository, outside the allowed holders.</summary>
        public static IReadOnlyList<string> DependentsIn(ModuleDefinition module, string namespacePattern)
            => [.. SmallTablePorts.SmallTablePortsRule.TypesDependingOnRepository(module, namespacePattern, typeof(Team), typeof(Portfolio))
                .Concat(ConcreteDependentsIn(module, namespacePattern))
                .Distinct(StringComparer.Ordinal)
                .Where(typeName => !IsAllowedHome(typeName))
                .Order(StringComparer.Ordinal)];

        private static IEnumerable<string> ConcreteDependentsIn(ModuleDefinition module, string namespacePattern)
            => IlDependencies.DependentsIn(module, namespacePattern, type => ConcreteRepositories.Contains(type.FullName, StringComparer.Ordinal))
                .Select(dependent => dependent.TypeName)
                .Where(typeName => !IsAllowedHome(typeName));

        private static bool IsAllowedHome(string typeName)
        {
            var outermost = typeName.Split('+')[0];

            if (outermost == typeof(IPortfolioRepository).FullName)
            {
                return true;
            }

            var separator = outermost.LastIndexOf('.');

            return SmallTablePorts.SmallTablePortsRule.IsAllowedHome(outermost[..separator], outermost[(separator + 1)..]);
        }

        /// <summary>Types the rule is checked against: four that must be named and two that must not.</summary>
        public static class Controls
        {
            public static IReadOnlyList<string> ThatDepend { get; } =
            [
                NameOf(nameof(ConstructorDependent)),
                NameOf(nameof(GenericArgumentDependent)),
                NameOf(nameof(ConcreteRepositoryDependent)),
                NameOf(nameof(InheritedMemberCaller)),
            ];

            public static IReadOnlyList<string> ThatDoNot { get; } =
            [
                NameOf(nameof(NamedReadsOnlyCaller)),
                NameOf(nameof(OtherTableDependent)),
            ];

            private static string NameOf(string typeName) => $"{typeof(Controls).FullName}+{typeName}";

            internal sealed class ConstructorDependent(IRepository<Team> teams)
            {
                public IRepository<Team> Teams { get; } = teams;
            }

            internal sealed class GenericArgumentDependent
            {
                public object Resolve(IServiceProvider services) => services.GetRequiredService<IRepository<Portfolio>>();
            }

            internal sealed class ConcreteRepositoryDependent(TeamRepository teams)
            {
                public TeamRepository Teams { get; } = teams;
            }

            internal sealed class InheritedMemberCaller(IPortfolioRepository portfolios)
            {
                public Portfolio? Find(int id) => portfolios.GetById(id);
            }

            internal sealed class NamedReadsOnlyCaller(IPortfolioRepository portfolios)
            {
                public IReadOnlyList<int> Ids() => portfolios.AllIds();

                public IReadOnlyCollection<int> TeamsOf(int portfolioId) => portfolios.TeamIdsOf(portfolioId);
            }

            internal sealed class OtherTableDependent(IRepository<Feature> features)
            {
                public IRepository<Feature> Features { get; } = features;
            }
        }
    }
}
