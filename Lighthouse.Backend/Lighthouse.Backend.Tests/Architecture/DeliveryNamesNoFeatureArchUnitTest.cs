using System.Text.RegularExpressions;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.Architecture.DeliveryFeatureFixtures;
using Mono.Cecil;

namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>
    /// A Delivery is given the ids of its Features, never the Features, and its repository hands out none. The check
    /// lists nothing it tolerates, and runs on a made-up Delivery and repository too, because the failure cannot be
    /// shown on the real ones without breaking them.
    /// </summary>
    [TestFixture]
    public partial class DeliveryNamesNoFeatureArchUnitTest
    {
        private const string PassTheIds =
            "Give the Delivery the ids of its Features, and read the Features through Work Items where they are needed.";

        [Test]
        public void PuttingFeaturesIntoADeliveryTakesTheirIdsAndNeverTheFeatures()
        {
            InlineBaseline.AssertMatches(MembersThatNameAFeature(typeof(Delivery)), [], PassTheIds);
        }

        [Test]
        public void TheRepositoryOfTheDeliveriesTakesAndHandsOutNoFeature()
        {
            InlineBaseline.AssertMatches(MembersThatNameAFeature(typeof(IDeliveryRepository)), [], PassTheIds);
        }

        [Test]
        public void AMadeUpDeliveryThatNamesAFeatureIsCaughtMemberByMemberAndItsFeatureIdsAndLinksAreNot()
        {
            string[] everyOffender =
            [
                $"{nameof(MadeUpDelivery)}.{nameof(MadeUpDelivery.MostImportant)}",
                $"{nameof(MadeUpDelivery)}.get_{nameof(MadeUpDelivery.MostImportant)}",
                $"{nameof(MadeUpDelivery)}.set_{nameof(MadeUpDelivery.MostImportant)}",
                $"{nameof(MadeUpDelivery)}.{nameof(MadeUpDelivery.ReplaceFeatures)}",
                $"{nameof(MadeUpDelivery)}.{nameof(MadeUpDelivery.OneOfItsFeatures)}",
                $"{nameof(MadeUpDelivery)}.{nameof(MadeUpDelivery.AskedLater)}",
            ];

            InlineBaseline.AssertMatches(
                MembersThatNameAFeature(typeof(MadeUpDelivery)),
                everyOffender,
                "The check must catch each member that names a Feature, and no other.");
        }

        [Test]
        public void AMadeUpRepositoryThatTakesOrHandsOutAFeatureIsCaughtAndAReadByFeatureIdIsNot()
        {
            string[] everyOffender =
            [
                $"{nameof(IMadeUpDeliveries)}.{nameof(IMadeUpDeliveries.GetFeaturesByIds)}",
                $"{nameof(IMadeUpDeliveries)}.{nameof(IMadeUpDeliveries.HoldingOneOf)}",
            ];

            InlineBaseline.AssertMatches(
                MembersThatNameAFeature(typeof(IMadeUpDeliveries)),
                everyOffender,
                "The check must catch each member that takes or hands out a Feature, and no other.");
        }

        private static List<string> MembersThatNameAFeature(Type scanned)
        {
            var module = IlDependencies.ReadModule(scanned.Assembly);
            var itsNamespace = $"^{Regex.Escape(scanned.Namespace!)}$";
            Assert.That(IlDependencies.TypesIn(module, itsNamespace), Does.Contain(scanned.FullName), $"The check no longer sees {scanned.Name}, so it proves nothing.");

            return [.. IlDependencies
                .MembersReferencingIn(module, itsNamespace, IsTheFeature, type => type.FullName != scanned.FullName)
                .Select(member => $"{scanned.Name}.{WithTheNameOfTheMemberThatWroteIt(member.Member)}")];
        }

        private static bool IsTheFeature(TypeReference type) => type.FullName == typeof(Feature).FullName;

        private static string WithTheNameOfTheMemberThatWroteIt(string member) => MadeByTheCompiler().Replace(member, "${writer}");

        [GeneratedRegex(@"^.*<(?<writer>\w+)>.*$")]
        private static partial Regex MadeByTheCompiler();
    }
}

namespace Lighthouse.Backend.Tests.Architecture.DeliveryFeatureFixtures
{
    internal sealed class MadeUpDelivery
    {
        public List<DeliveryFeature> FeatureLinks { get; } = [];

        public IEnumerable<int> FeatureIds => FeatureLinks.Select(link => link.FeatureId);

        public Feature? MostImportant { get; init; }

        public void ReplaceFeatures(IEnumerable<Feature> features) => FeatureLinks.Clear();

        public bool OneOfItsFeatures(object asked) => asked is Feature && FeatureLinks.Count > 0;

        public Func<bool> AskedLater(object asked) => () => asked is Feature;

        public void ReplaceFeaturesByIds(IEnumerable<int> featureIds) => FeatureLinks.AddRange(featureIds.Select(id => new DeliveryFeature(id)));
    }

    internal interface IMadeUpDeliveries
    {
        List<Feature> GetFeaturesByIds(IEnumerable<int> featureIds);

        Delivery? HoldingOneOf(Feature[] features);

        Delivery? HoldingFeature(int featureId);
    }
}
