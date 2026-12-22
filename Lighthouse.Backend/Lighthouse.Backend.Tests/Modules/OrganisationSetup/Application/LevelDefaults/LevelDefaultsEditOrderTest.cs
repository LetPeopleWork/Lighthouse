using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Application.LevelDefaults
{
    [TestFixture]
    public class LevelDefaultsEditOrderTest
    {
        private static readonly string[] EverySettingRefusedInOrder =
        [
            "A Linear connection cannot hold the Portfolios level's Parent sources default. Nothing was saved.",
            "A Linear connection cannot hold the Portfolios level's Estimation default. Nothing was saved.",
            "A Linear connection cannot hold the Portfolios level's Dependency Field default. Nothing was saved.",
            "A Linear connection cannot hold the Portfolios level's Size Estimate Field default. Nothing was saved.",
            "A Linear connection cannot hold the Portfolios level's Initiative Owner Field default. Nothing was saved.",
        ];

        [Test]
        public void Refusals_name_each_setting_in_the_admins_words_and_come_in_the_order_of_the_settings()
        {
            var linear = new WorkTrackingSystemConnection { Name = "Linear", WorkTrackingSystem = WorkTrackingSystems.Linear };
            var portfolios = new LevelView(LevelId.Portfolio, 2, "Portfolio", "Portfolios", "Initiative", "Initiatives");
            var sentOutOfOrder = new LevelDefaultsEdit(new Dictionary<SharedSetting, LevelDefaultValue>
            {
                [SharedSetting.SizeEstimateField] = new LevelDefaultValue.OfField(1),
                [SharedSetting.FeatureOwnerField] = new LevelDefaultValue.OfField(1),
                [SharedSetting.ParentSources] = new LevelDefaultValue.OfParentSources([ParentSourceEntry.TrackerParent]),
                [SharedSetting.DependencyField] = new LevelDefaultValue.OfField(1),
                [SharedSetting.Estimation] = new LevelDefaultValue.OfEstimation(EstimationBundle.None),
            });

            var judgement = sentOutOfOrder.JudgedOn(new LevelInEdit(linear, portfolios, OwnerTerms.Seeded with { Feature = "Initiative" }));

            Assert.That(((LevelDefaultsJudgement.Refused)judgement).Refusals.Select(refusal => refusal.Message), Is.EqualTo(EverySettingRefusedInOrder));
        }
    }
}
