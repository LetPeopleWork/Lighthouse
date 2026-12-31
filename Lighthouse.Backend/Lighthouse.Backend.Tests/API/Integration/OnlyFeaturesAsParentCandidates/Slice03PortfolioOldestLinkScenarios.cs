using NUnit.Framework;

namespace Lighthouse.Backend.Tests.API.Integration.OnlyFeaturesAsParentCandidates
{
    /// <summary>
    /// Acceptance scenarios: a Portfolio's Feature linked to several issues above it gets one
    /// parent, the one whose link was made first. Driving port: a Portfolio refresh through the running
    /// application.
    ///
    /// Nothing is set aside first at this level. The issue above a Feature may be one no unit holds, so
    /// "only the Features Lighthouse holds" would throw away parents the tracker does name.
    /// The pick alone decides, and every candidate is named in the
    /// line, so a Portfolio reading its links in the wrong direction stays easy to spot.
    /// </summary>
    [TestFixture]
    [Category("acceptance")]
    public class Slice03PortfolioOldestLinkTest : ParentPlacementAcceptanceTest
    {
        private const string TheFeature = "PAY-88";

        private const string TheFeatureCausedByAProblemFirst = "PAY-90";

        private const string TheFeatureWithUndatedLinks = "PAY-92";

        private const string TheFeatureThatGainsASecondLink = "PAY-94";

        private const string TheInitiative = "PAY-7";

        private const string TheOtherInitiative = "PAY-8";

        private const string TheOlderInitiative = "PAY-9";

        private const string AProblemRecord = "PRB-120";

        private const string AnotherProblemRecord = "PRB-130";

        private static readonly DateTime December1 = On(2025, 12, 1);

        private static readonly DateTime February11 = On(2026, 2, 11);

        [Test]
        [Category("kpi")]
        public async Task A_Feature_linked_to_two_issues_above_it_rolls_up_to_the_one_it_was_linked_to_first()
        {
            ThePortfolioReadsItsFeaturesParentsFromTheCausedByLink();
            ThePortfolioHoldsTheFeature(TheFeature);
            TheTrackerHoldsTheIssueAbove(TheInitiative, SomeLongAgoDay);
            TheTrackerHoldsTheIssueAbove(AProblemRecord, SomeLongAgoDay);
            TheIssueHasTheLinkHistory(TheFeature, LinkEvent.Linked(TheInitiative, December1), LinkEvent.Linked(AProblemRecord, February11));

            await ThePortfolioRefreshes();

            var figures = await WhatRefreshHistoryShowsForThePortfolio();
            var line = TheOneLineThatPlacedFor(ThePortfolio);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(TheStoredParentOfTheFeature(TheFeature), Is.EqualTo(TheInitiative),
                    "The Feature was linked to its Initiative first. Refusing it, as before, leaves it rolling up to nothing.");
                Assert.That(WhatTheParentOverrideFieldShowsOnTheFeature(TheFeature), Is.EqualTo(TheInitiative),
                    "The Feature shows the parent it was given, the same way a Work Item does.");
                Assert.That(figures.Placed, Is.EqualTo(1),
                    "An administrator who only runs Portfolios reads only this row, so the placement is counted here.");
                Assert.That(figures.NotPlaced, Is.Zero,
                    "At this level the pick always ends somewhere, so nothing is left not placed.");
                Assert.That(line, Is.EqualTo(
                    $"{ThePortfolio} placed 1 record whose links name more than one issue: "
                    + $"{TheFeature} under {TheInitiative} (oldest link, {Day(December1)}; set aside {AProblemRecord}, {Day(February11)})"),
                    "The Portfolio's line reads like the Team's, in the Feature term, so one habit of checking serves both.");
            }
        }

        /// <summary>
        /// A problem record linked before the Initiative wins, because nothing is set aside at this level.
        /// The line names it plainly, so the administrator can see a link that also carries causes.
        /// </summary>
        [Test]
        [Category("edge")]
        public async Task At_Portfolio_level_nothing_is_set_aside_before_the_oldest_link_is_picked()
        {
            ThePortfolioReadsItsFeaturesParentsFromTheCausedByLink();
            ThePortfolioHoldsTheFeature(TheFeatureCausedByAProblemFirst);
            TheTrackerHoldsTheIssueAbove(AnotherProblemRecord, SomeLongAgoDay);
            TheTrackerHoldsTheIssueAbove(TheOtherInitiative, SomeLongAgoDay);
            TheIssueHasTheLinkHistory(
                TheFeatureCausedByAProblemFirst,
                LinkEvent.Linked(AnotherProblemRecord, On(2026, 1, 5)),
                LinkEvent.Linked(TheOtherInitiative, On(2026, 3, 1)));

            await ThePortfolioRefreshes();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(TheStoredParentOfTheFeature(TheFeatureCausedByAProblemFirst), Is.EqualTo(AnotherProblemRecord),
                    "At this level the pick alone decides, because filtering by the level above would need a list of hierarchy issues Lighthouse does not have.");
                Assert.That(TheOneLineThatPlacedFor(ThePortfolio), Does.Contain(
                    $"{TheFeatureCausedByAProblemFirst} under {AnotherProblemRecord} (oldest link, 2026-01-05; set aside {TheOtherInitiative}, 2026-03-01)"),
                    "A pick under a problem record is exactly what the administrator needs to see in order to question it.");
            }
        }

        [Test]
        [Category("edge")]
        public async Task Undated_parents_that_are_not_stored_fall_back_to_the_lowest_key()
        {
            ThePortfolioReadsItsFeaturesParentsFromTheCausedByLink();
            ThePortfolioHoldsTheFeature(TheFeatureWithUndatedLinks);
            TheIssueIsCausedBy(TheFeatureWithUndatedLinks, TheOlderInitiative, TheInitiative);

            await ThePortfolioRefreshes();

            var figures = await WhatRefreshHistoryShowsForThePortfolio();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(TheStoredParentOfTheFeature(TheFeatureWithUndatedLinks), Is.EqualTo(TheInitiative),
                    "No link is dated and neither parent is stored, so nothing but the key can decide, and it decides the same way every time.");
                Assert.That(TheOneLineThatPlacedFor(ThePortfolio), Does.Contain(
                    $"{TheFeatureWithUndatedLinks} under {TheInitiative} (lowest key; set aside {TheOlderInitiative})"),
                    "The line says the key decided.");
                Assert.That(figures.NotPlaced, Is.Zero,
                    "A Feature at this level is never left not placed: the key always ends the pick.");
            }
        }

        /// <summary>
        /// A Portfolio pointed at a phrase both ends of the link share reads its Feature's children as well
        /// as its parent. The Feature is placed under one of them, and the line names every candidate, which
        /// is how the administrator recognises the configuration.
        /// </summary>
        [Test]
        [Category("error")]
        public async Task A_Portfolio_pointed_at_a_link_that_also_reads_downward_names_every_candidate()
        {
            ThePortfolioReadsItsFeaturesParentsFromAPhraseBothEndsShare();
            ThePortfolioHoldsTheFeature(TheFeature);
            TheTrackerHoldsTheIssueAbove(TheInitiative, SomeLongAgoDay);
            TheIssueHasTheLinkHistory(TheFeature, LinkEvent.Linked(TheInitiative, December1));
            TheIssueCauses(TheFeature, TwelveChildren);

            await ThePortfolioRefreshes();

            var figures = await WhatRefreshHistoryShowsForThePortfolio();
            var line = TheOneLineThatPlacedFor(ThePortfolio);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(line, Does.Contain($"{TheFeature} under {TheInitiative} (oldest link, {Day(December1)}; set aside "),
                    "The only dated link wins, and the line says so.");
                Assert.That(TwelveChildren.Where(child => !line.Contains(child, StringComparison.Ordinal)), Is.Empty,
                    "Twelve children set aside, all named: a line that names a handful hides how far the reading went wrong.");
                Assert.That(figures.Placed, Is.EqualTo(1),
                    "Refresh History shows the placement for this Portfolio, which is where the administrator starts looking.");
            }
        }

        /// <summary>A cheap Portfolio refresh places what it downloaded by the same rule, and counts it.</summary>
        [Test]
        [Category("edge")]
        public async Task A_cheap_Portfolio_refresh_places_and_counts_what_it_downloaded()
        {
            ThePortfolioReadsItsFeaturesParentsFromTheCausedByLink();
            ThePortfolioHoldsTheFeature(TheFeatureThatGainsASecondLink);
            TheTrackerHoldsTheIssueAbove(TheInitiative, SomeLongAgoDay);
            TheTrackerHoldsTheIssueAbove(AProblemRecord, SomeLongAgoDay);
            TheIssueHasTheLinkHistory(TheFeatureThatGainsASecondLink, LinkEvent.Linked(TheInitiative, December1));
            await ThePortfolioIsInSteadyUse();

            TheIssueHasTheLinkHistory(TheFeatureThatGainsASecondLink, LinkEvent.Linked(AProblemRecord, February11));
            TheIssueMoves(TheFeatureThatGainsASecondLink);
            await ThePortfolioRefreshes();

            var figures = await WhatRefreshHistoryShowsForThePortfolio();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(TheStoredParentOfTheFeature(TheFeatureThatGainsASecondLink), Is.EqualTo(TheInitiative),
                    "A second link made later does not move the Feature: its first link is still the oldest.");
                Assert.That(figures.Mode, Is.EqualTo("Delta"),
                    "positive control: this has to be the cheap refresh, or it says nothing about one.");
                Assert.That(figures.Placed, Is.EqualTo(1),
                    "The cheap refresh downloaded this Feature and placed it, so it counts it.");
            }
        }

        private static readonly string[] TwelveChildren = [.. Enumerable.Range(300, 12).Select(number => $"PAY-{number}")];
    }
}
