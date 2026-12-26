using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Refinement;

namespace Lighthouse.Backend.Tests.API.Helpers
{
    [TestFixture]
    [Category("epic-5510-5881-refinement")]
    public class RefinementReadinessSyncTest
    {
        private static readonly string[] Ready = ["Ready"];

        private static readonly string[] Backlog = ["Backlog"];

        [Test]
        public void A_saved_readiness_is_stored_with_what_it_leaves_out_kept()
        {
            var readiness = ReadinessAfter(ASave(new ReadinessSettingDto { MinYes = 2 }));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(readiness?.MinYes, Is.EqualTo(2));
                Assert.That(readiness?.MinVoters, Is.EqualTo(5));
                Assert.That(readiness?.DiscussWhen.No, Is.EqualTo(2));
                Assert.That(readiness?.DiscussWhen.YesIf, Is.EqualTo(3));
            }
        }

        [Test]
        public void A_save_that_says_nothing_about_readiness_leaves_it_as_it_was()
        {
            var readiness = ReadinessAfter(ASave(null));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(readiness?.MinYes, Is.EqualTo(4));
                Assert.That(readiness?.MinVoters, Is.EqualTo(5));
                Assert.That(readiness?.DiscussWhen.No, Is.EqualTo(2));
                Assert.That(readiness?.DiscussWhen.YesIf, Is.EqualTo(3));
            }
        }

        [Test]
        public void The_states_a_save_chooses_replace_the_stored_ones()
        {
            var save = new TeamSettingDto
            {
                ToDoStates = ["Backlog", "Ready"],
                Refinement = new RefinementSettingsDto { States = [new RefinementStateSettingDto { State = "Ready" }] },
            };

            Assert.That(StatesAfter(save), Is.EqualTo(Ready));
        }

        [Test]
        public void A_save_that_sends_no_refinement_keeps_the_stored_states()
        {
            var save = new TeamSettingDto { ToDoStates = ["Backlog", "Ready"] };

            Assert.That(StatesAfter(save), Is.EqualTo(Backlog));
        }

        [Test]
        public void A_saved_band_is_stored()
        {
            var save = ASave(null);
            save.Refinement!.Band = new RefinementBandDto { LowPercentile = 30, HighPercentile = 70 };
            var team = new Team { ToDoStates = ["Backlog"] }.OnAConnectionWithoutDefaults();
            team.SyncTeamWithTeamSettings(save);

            var band = team.RefinementSettingsAsSaved(save, StoredWithReadiness())?.Band;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(band?.LowPercentile, Is.EqualTo(30));
                Assert.That(band?.HighPercentile, Is.EqualTo(70));
            }
        }

        [Test]
        public void A_save_naming_only_the_low_end_of_the_band_keeps_the_stored_high_end()
        {
            var save = ASave(null);
            save.Refinement!.Band = new RefinementBandDto { LowPercentile = 70 };

            Assert.That(BandAfter(save), Is.EqualTo((70, 95)));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void A_save_that_says_nothing_about_the_band_keeps_it(bool withARefinementSection)
        {
            var save = withARefinementSection ? ASave(null) : new TeamSettingDto { ToDoStates = ["Backlog"] };

            Assert.That(BandAfter(save), Is.EqualTo((60, 95)));
        }

        private static (int? Low, int? High) BandAfter(TeamSettingDto save)
        {
            var team = new Team { ToDoStates = ["Backlog"] }.OnAConnectionWithoutDefaults();
            team.SyncTeamWithTeamSettings(save);
            var stored = StoredWithReadiness();
            stored.Band = new RefinementBand { LowPercentile = 60, HighPercentile = 95 };
            var band = team.RefinementSettingsAsSaved(save, stored)?.Band;
            return (band?.LowPercentile, band?.HighPercentile);
        }

        private static IEnumerable<string>? StatesAfter(TeamSettingDto save)
        {
            var team = new Team { ToDoStates = ["Backlog", "Ready"] }.OnAConnectionWithoutDefaults();
            team.SyncTeamWithTeamSettings(save);
            return team.RefinementSettingsAsSaved(save, StoredWithReadiness())?.States.Select(setting => setting.State);
        }

        private static ReadinessSetting? ReadinessAfter(TeamSettingDto save)
        {
            var team = new Team { ToDoStates = ["Backlog"] }.OnAConnectionWithoutDefaults();
            team.SyncTeamWithTeamSettings(save);
            return team.RefinementSettingsAsSaved(save, StoredWithReadiness())?.Readiness;
        }

        private static RefinementSettings StoredWithReadiness() => new()
        {
            States = [new RefinementStateSetting { State = "Backlog" }],
            Readiness = new ReadinessSetting { MinYes = 4, MinVoters = 5, DiscussWhen = new DiscussionRules { No = 2, YesIf = 3 } },
        };

        private static TeamSettingDto ASave(ReadinessSettingDto? readiness) => new()
        {
            ToDoStates = ["Backlog"],
            Refinement = new RefinementSettingsDto
            {
                States = [new RefinementStateSettingDto { State = "Backlog" }],
                Readiness = readiness,
            },
        };
    }
}
