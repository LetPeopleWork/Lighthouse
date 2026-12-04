using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Tests.Architecture.RolePorts
{
    /// <summary>
    /// The Feature and Portfolio ports are role ports: each declares the members its callers use and inherits
    /// none of the generic repository contract, so a caller cannot reach a member the port never named, and the
    /// contract can stay private to the persistence layer. The Feature port stays a Feature list reader.
    /// The rule that judges this is checked by its own fixtures elsewhere.
    /// </summary>
    [TestFixture]
    public class FeatureAndPortfolioPortsAreNotTheGenericRepositoryArchUnitTest
    {
        private static readonly Type[] FeatureAndPortfolioPorts =
        [
            typeof(IFeatureRepository),
            typeof(IPortfolioRepository),
        ];

        [Test]
        public void Neither_the_feature_port_nor_the_portfolio_port_inherits_the_generic_repository()
        {
            var inheriting = RolePortRule.NamesInheriting(FeatureAndPortfolioPorts);

            Assert.That(
                inheriting,
                Is.Empty,
                $"These ports still inherit the generic repository contract: {string.Join("; ", inheriting)}. " +
                "A port that inherits it offers every member of the contract, whatever its callers use, so the contract cannot be hidden from the code outside persistence. " +
                "Drop the base and declare on the port only the members its callers call, with the same signatures.");
        }

        [Test]
        public void The_feature_port_is_still_a_feature_list_reader()
        {
            Assert.That(
                typeof(IFeatureListReader).IsAssignableFrom(typeof(IFeatureRepository)),
                Is.True,
                "The Feature port is no longer a Feature list reader. " +
                "Callers that read the Feature list through the reader are served by the Feature port's one registration. " +
                "Keep the list reader as a base of the Feature port while dropping the generic repository base.");
        }

        [Test]
        public void The_feature_and_portfolio_ports_take_and_return_no_filter_or_query()
        {
            var exposed = FeatureAndPortfolioPorts.SelectMany(RolePortRule.MembersTakingOrReturningAFilter).ToList();

            Assert.That(
                exposed,
                Is.Empty,
                $"These Feature and Portfolio port members take or return a filter or a query: {string.Join("; ", exposed)}. " +
                "A filter or query in a port signature lets the caller decide how the table is read, so the repository no longer owns its reads. " +
                "Declare reads named for what the caller asks, taking plain values and returning a materialised result.");
        }
    }
}
