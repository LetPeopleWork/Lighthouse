using Lighthouse.Backend.Models.UsageData;
using Lighthouse.Backend.Platform.UsageData;

namespace Lighthouse.Backend.Tests.Platform.UsageData
{
    /// <summary>
    /// When a vote was cast is the one thing a sizing event says, which verdict a Refinement day
    /// showed is the one thing the verdict event says, where a level sits is the one thing adding or
    /// removing a level says, and only a report being created may say which sections it shows. The page, the type of
    /// report and when updates run belong to their own events in the same way. Checked
    /// over every name on the list, each otherwise in the shape it is sent in, so a name appended later
    /// is covered without anybody remembering to add it here. The other parts are judged alongside it,
    /// so an event short of any one of them must still not fit.
    /// </summary>
    [TestFixture]
    [Category("epic-5733-opt-in-usage-data")]
    [Category("epic-5510-5881-refinement")]
    public class UsageDataEventShapesTests
    {
        private static readonly UsageDataEventName[] EveryName = Enum.GetValues<UsageDataEventName>();

        [TestCaseSource(nameof(EveryName))]
        public void A_sizing_moment_is_carried_exactly_by_a_sizing_event(UsageDataEventName name)
        {
            var isASizingEvent = name is UsageDataEventName.TeamSizingVoteCast or UsageDataEventName.TeamSizingReadinessReached;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(UsageDataEventShapes.Fits(InItsOwnShape(name, UsageDataSizingMoment.NoCadence)), Is.EqualTo(isASizingEvent),
                    $"{name} carrying a sizing moment");
                Assert.That(UsageDataEventShapes.Fits(InItsOwnShape(name, sizingMoment: null)), Is.EqualTo(!isASizingEvent),
                    $"{name} without a sizing moment");
            }
        }

        [TestCaseSource(nameof(EveryName))]
        public void A_refinement_verdict_is_carried_exactly_by_the_verdict_event(UsageDataEventName name)
        {
            var isTheVerdictEvent = name is UsageDataEventName.TeamRefinementDayVerdictShown;
            var inItsOwnShape = InItsOwnShape(name, SizingMomentOf(name));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(UsageDataEventShapes.Fits(inItsOwnShape with { RefinementVerdict = UsageDataRefinementVerdict.In }), Is.EqualTo(isTheVerdictEvent),
                    $"{name} carrying a verdict");
                Assert.That(UsageDataEventShapes.Fits(inItsOwnShape with { RefinementVerdict = null }), Is.EqualTo(!isTheVerdictEvent),
                    $"{name} without a verdict");
            }
        }

        [TestCaseSource(nameof(EveryName))]
        public void A_level_place_is_carried_exactly_by_a_level_being_added_or_removed(UsageDataEventName name)
        {
            var isALevelEvent = name is UsageDataEventName.LevelAdded or UsageDataEventName.LevelRemoved;
            var inItsOwnShape = InItsOwnShape(name, SizingMomentOf(name));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(UsageDataEventShapes.Fits(inItsOwnShape with { LevelPlace = 3 }), Is.EqualTo(isALevelEvent),
                    $"{name} carrying a level place: only adding or removing a level says where the level sits, and nothing else may carry it");
                Assert.That(UsageDataEventShapes.Fits(inItsOwnShape with { LevelPlace = null }), Is.EqualTo(!isALevelEvent),
                    $"{name} without a level place: a level added or removed is counted by its place, so one without it is dropped rather than counted as no place");
            }
        }

        [TestCaseSource(nameof(EveryName))]
        public void A_page_is_named_exactly_by_a_tab_opening(UsageDataEventName name)
        {
            var isATabOpening = name is UsageDataEventName.TeamTabOpened or UsageDataEventName.PortfolioTabOpened;
            var inItsOwnShape = InItsOwnShape(name, SizingMomentOf(name));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(UsageDataEventShapes.Fits(inItsOwnShape with { Route = UsageDataRouteKey.TeamDetail_Reports }), Is.EqualTo(name is UsageDataEventName.TeamTabOpened),
                    $"{name} naming a page of the lowest level");
                Assert.That(UsageDataEventShapes.Fits(inItsOwnShape with { Route = null }), Is.EqualTo(!isATabOpening),
                    $"{name} naming no page");
            }
        }

        [TestCaseSource(nameof(EveryName))]
        public void A_type_of_report_is_carried_exactly_by_a_report_being_created_opened_or_exported(UsageDataEventName name)
        {
            var saysWhichType = name is UsageDataEventName.ReportCreated or UsageDataEventName.ReportOpened or UsageDataEventName.ReportPdfExportStarted;
            var inItsOwnShape = InItsOwnShape(name, SizingMomentOf(name));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(UsageDataEventShapes.Fits(inItsOwnShape with { ReportTemplate = UsageDataReportTemplate.ThenAndNow }), Is.EqualTo(saysWhichType),
                    $"{name} carrying a type of report");
                Assert.That(UsageDataEventShapes.Fits(inItsOwnShape with { ReportTemplate = null }), Is.EqualTo(!saysWhichType),
                    $"{name} without a type of report");
            }
        }

        [TestCaseSource(nameof(EveryName))]
        public void When_updates_run_is_carried_exactly_by_a_change_to_a_connections_fields(UsageDataEventName name)
        {
            var saysWhenUpdatesRun = name is UsageDataEventName.WorkTrackingSystemFieldsChanged;
            var inItsOwnShape = InItsOwnShape(name, SizingMomentOf(name));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(UsageDataEventShapes.Fits(inItsOwnShape with { Updates = UsageDataUpdates.Later }), Is.EqualTo(saysWhenUpdatesRun),
                    $"{name} saying when updates run");
                Assert.That(UsageDataEventShapes.Fits(inItsOwnShape with { Updates = null }), Is.EqualTo(!saysWhenUpdatesRun),
                    $"{name} not saying when updates run");
            }
        }

        [TestCaseSource(nameof(EveryName))]
        public void The_sections_of_a_report_are_carried_only_by_a_report_being_created_which_also_counts_without_them(UsageDataEventName name)
        {
            var inItsOwnShape = InItsOwnShape(name, SizingMomentOf(name));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(UsageDataEventShapes.Fits(inItsOwnShape with { ReportSections = [UsageDataReportSection.Throughput, UsageDataReportSection.Wip] }), Is.EqualTo(name is UsageDataEventName.ReportCreated),
                    $"{name} carrying sections: nothing but a report being created has any");
                Assert.That(UsageDataEventShapes.Fits(inItsOwnShape with { ReportSections = null }), Is.True,
                    $"{name} without sections: a browser opened before the update does not send them");
            }
        }

        [TestCase(TestName = "A created report with an empty list of sections")]
        [TestCase(UsageDataReportSection.Wip, UsageDataReportSection.Arrivals, UsageDataReportSection.Wip, TestName = "A created report naming a section twice")]
        [TestCase(UsageDataReportSection.Wip, (UsageDataReportSection)5, TestName = "A created report naming a section off the list beside one on it")]
        public void A_created_report_whose_sections_no_page_of_ours_could_send_does_not_fit(params UsageDataReportSection[] sections)
        {
            var created = InItsOwnShape(UsageDataEventName.ReportCreated, null) with { ReportSections = sections };

            Assert.That(UsageDataEventShapes.Fits(created), Is.False);
        }

        private static UsageDataSizingMoment? SizingMomentOf(UsageDataEventName name)
            => name is UsageDataEventName.TeamSizingVoteCast or UsageDataEventName.TeamSizingReadinessReached
                ? UsageDataSizingMoment.NoCadence
                : null;

        private static IEnumerable<TestCaseData> EventsMissingOrMisplacingAPart()
        {
            yield return new TestCaseData(InItsOwnShape(UsageDataEventName.TeamTabOpened, null) with { Route = UsageDataRouteKey.PortfolioDetail_Metrics })
                .SetName("A Team tab naming a Portfolio page");
            yield return new TestCaseData(InItsOwnShape(UsageDataEventName.PortfolioTabOpened, null) with { Route = UsageDataRouteKey.TeamDetail_Metrics })
                .SetName("A Portfolio tab naming a Team page");
            yield return new TestCaseData(InItsOwnShape(UsageDataEventName.WorkTrackingSystemConnected, null) with { WorkTrackingSystem = null })
                .SetName("A connection naming no kind of system");
            yield return new TestCaseData(InItsOwnShape(UsageDataEventName.OptionalFeatureToggled, null) with { OptionalFeature = null })
                .SetName("A switch naming its direction but not the setting");
            yield return new TestCaseData(InItsOwnShape(UsageDataEventName.OptionalFeatureToggled, null) with { Enabled = null })
                .SetName("A switch naming the setting but not its direction");
        }

        [TestCaseSource(nameof(EventsMissingOrMisplacingAPart))]
        public void An_event_missing_or_misplacing_one_of_its_other_parts_does_not_fit(UsageDataEventReported reported)
        {
            Assert.That(UsageDataEventShapes.Fits(reported), Is.False);
        }

        private static UsageDataEventReported InItsOwnShape(UsageDataEventName name, UsageDataSizingMoment? sizingMoment)
        {
            var nameOnly = new UsageDataEventReported(
                name,
                Route: null,
                WorkTrackingSystem: null,
                OptionalFeature: null,
                Enabled: null,
                sizingMoment,
                OffsetMs: 0,
                Sequence: 0);

            return name switch
            {
                UsageDataEventName.TeamTabOpened => nameOnly with { Route = UsageDataRouteKey.TeamDetail_Metrics },
                UsageDataEventName.PortfolioTabOpened => nameOnly with { Route = UsageDataRouteKey.PortfolioDetail_Metrics },
                UsageDataEventName.WorkTrackingSystemConnected => nameOnly with { WorkTrackingSystem = UsageDataWorkTrackingSystem.Jira },
                UsageDataEventName.OptionalFeatureToggled => nameOnly with { OptionalFeature = UsageDataOptionalFeature.FeatureOrder, Enabled = true },
                UsageDataEventName.TeamRefinementDayVerdictShown => nameOnly with { RefinementVerdict = UsageDataRefinementVerdict.None },
                UsageDataEventName.ReportCreated or UsageDataEventName.ReportOpened or UsageDataEventName.ReportPdfExportStarted => nameOnly with { ReportTemplate = UsageDataReportTemplate.ThenAndNow },
                UsageDataEventName.WorkTrackingSystemFieldsChanged => nameOnly with { Updates = UsageDataUpdates.Now },
                UsageDataEventName.LevelAdded or UsageDataEventName.LevelRemoved => nameOnly with { LevelPlace = 2 },
                _ => nameOnly,
            };
        }
    }
}
