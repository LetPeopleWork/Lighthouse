using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;
using Lighthouse.Backend.Services.Implementation;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Domain
{
    [TestFixture]
    public class RecurringBlackoutRuleExtensionsTest
    {
        private static readonly DayOfWeek[] FridayOnly = [DayOfWeek.Friday];
        private static readonly DayOfWeek[] WeekendDays = [DayOfWeek.Saturday, DayOfWeek.Sunday];

        [Test]
        public void ExpandToBlackoutDays_EveryFourthFriday_MatchesAnchoredFridaysAndSkipsOffWeekFridays()
        {
            var rule = new RecurringBlackoutRule([.. FridayOnly], 4, new DateOnly(2026, 6, 12), new DateOnly(2026, 12, 31), string.Empty);

            var days = MatchedDays(rule, new DateOnly(2026, 6, 1), new DateOnly(2026, 8, 31));

            Assert.That(days, Is.EquivalentTo(new[]
            {
                new DateOnly(2026, 6, 12),
                new DateOnly(2026, 7, 10),
                new DateOnly(2026, 8, 7),
            }));
        }

        [Test]
        public void ExpandToBlackoutDays_DaysOutsideRuleStartEndBounds_AreExcluded()
        {
            var rule = new RecurringBlackoutRule([.. FridayOnly], 4, new DateOnly(2026, 6, 12), new DateOnly(2026, 12, 31), string.Empty);

            var days = MatchedDays(rule, new DateOnly(2026, 6, 1), new DateOnly(2027, 1, 31));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(days, Does.Not.Contain(new DateOnly(2026, 6, 5)));
                Assert.That(days, Does.Not.Contain(new DateOnly(2027, 1, 8)));
            }
        }

        [Test]
        public void ExpandToBlackoutDays_OpenEndedRule_IsBoundedByConsumerWindow()
        {
            var rule = new RecurringBlackoutRule([.. WeekendDays], 1, new DateOnly(2026, 6, 1), null, string.Empty);

            var days = MatchedDays(rule, new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 14));

            Assert.That(days, Is.EquivalentTo(new[]
            {
                new DateOnly(2026, 6, 6),
                new DateOnly(2026, 6, 7),
                new DateOnly(2026, 6, 13),
                new DateOnly(2026, 6, 14),
            }));
        }

        [Test]
        public void ExpandToBlackoutDays_IntervalOne_ReproducesPlainWeekly()
        {
            var rule = new RecurringBlackoutRule([.. FridayOnly], 1, new DateOnly(2026, 6, 12), null, string.Empty);

            var days = MatchedDays(rule, new DateOnly(2026, 6, 1), new DateOnly(2026, 7, 3));

            Assert.That(days, Is.EquivalentTo(new[]
            {
                new DateOnly(2026, 6, 12),
                new DateOnly(2026, 6, 19),
                new DateOnly(2026, 6, 26),
                new DateOnly(2026, 7, 3),
            }));
        }

        [Test]
        public void ExpandToBlackoutDays_DayMatchingRuleButOutsideWindow_IsExcluded()
        {
            var rule = new RecurringBlackoutRule([.. FridayOnly], 1, new DateOnly(2026, 6, 12), null, string.Empty);

            var days = MatchedDays(rule, new DateOnly(2026, 6, 15), new DateOnly(2026, 6, 25));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(days, Does.Not.Contain(new DateOnly(2026, 6, 12)));
                Assert.That(days, Is.EquivalentTo(new[] { new DateOnly(2026, 6, 19) }));
            }
        }

        [Test]
        public void ExpandToBlackoutDays_EmptyWeekdays_YieldsNoDays()
        {
            var rule = StoredRuleWithNoWeekdays(new DateOnly(2026, 6, 1));

            var result = rule.ExpandToBlackoutDays(new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 30));

            Assert.That(result, Is.Empty);
        }

        [Test]
        public void ExpandToBlackoutDays_EachMatchingDay_YieldsSingleDayBlackoutPeriod()
        {
            var rule = new RecurringBlackoutRule([.. FridayOnly], 4, new DateOnly(2026, 6, 12), null, string.Empty);

            var period = rule
                .ExpandToBlackoutDays(new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 30))
                .Single();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(period.Start, Is.EqualTo(new DateOnly(2026, 6, 12)));
                Assert.That(period.End, Is.EqualTo(new DateOnly(2026, 6, 12)));
            }
        }

        [Test]
        public void ExpandToBlackoutDays_RuleStartLaterThanWindowStart_ClampsLowerBoundToRuleStart()
        {
            var rule = new RecurringBlackoutRule([.. FridayOnly], 1, new DateOnly(2026, 6, 12), null, string.Empty);

            var days = MatchedDays(rule, new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 30));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(days, Does.Not.Contain(new DateOnly(2026, 6, 5)));
                Assert.That(days, Is.EquivalentTo(new[]
                {
                    new DateOnly(2026, 6, 12),
                    new DateOnly(2026, 6, 19),
                    new DateOnly(2026, 6, 26),
                }));
            }
        }

        [Test]
        public void ExpandToBlackoutDays_RuleEndBeforeWindowEnd_ClampsUpperBoundToRuleEnd()
        {
            var rule = new RecurringBlackoutRule([.. FridayOnly], 1, new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 19), string.Empty);

            var days = MatchedDays(rule, new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 30));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(days, Does.Not.Contain(new DateOnly(2026, 6, 26)));
                Assert.That(days, Is.EquivalentTo(new[]
                {
                    new DateOnly(2026, 6, 5),
                    new DateOnly(2026, 6, 12),
                    new DateOnly(2026, 6, 19),
                }));
            }
        }

        [Test]
        public void ExpandToBlackoutDays_OpenEndedRule_RunsToWindowEnd()
        {
            var rule = new RecurringBlackoutRule([.. FridayOnly], 1, new DateOnly(2026, 6, 1), null, string.Empty);

            var days = MatchedDays(rule, new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 19));

            Assert.That(days, Is.EquivalentTo(new[]
            {
                new DateOnly(2026, 6, 5),
                new DateOnly(2026, 6, 12),
                new DateOnly(2026, 6, 19),
            }));
        }

        [Test]
        public void ExpandToBlackoutDays_RuleStartAfterWindowEnd_YieldsNoDays()
        {
            var rule = new RecurringBlackoutRule([.. FridayOnly], 1, new DateOnly(2026, 7, 1), null, string.Empty);

            var result = rule.ExpandToBlackoutDays(new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 30));

            Assert.That(result, Is.Empty);
        }

        [Test]
        public void ExpandToBlackoutDays_WindowStartAfterRuleEnd_YieldsNoDays()
        {
            var rule = new RecurringBlackoutRule([.. FridayOnly], 1, new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 14), string.Empty);

            var result = rule.ExpandToBlackoutDays(new DateOnly(2026, 7, 1), new DateOnly(2026, 7, 31));

            Assert.That(result, Is.Empty);
        }

        [Test]
        public void ExpandToBlackoutDays_EveryThirdFriday_IncludesOnIntervalAndExcludesOffIntervalWeeks()
        {
            var rule = new RecurringBlackoutRule([.. FridayOnly], 3, new DateOnly(2026, 6, 12), null, string.Empty);

            var days = MatchedDays(rule, new DateOnly(2026, 6, 12), new DateOnly(2026, 9, 30));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(days, Does.Not.Contain(new DateOnly(2026, 6, 19)));
                Assert.That(days, Is.EquivalentTo(new[]
                {
                    new DateOnly(2026, 6, 12),
                    new DateOnly(2026, 7, 3),
                    new DateOnly(2026, 7, 24),
                    new DateOnly(2026, 8, 14),
                    new DateOnly(2026, 9, 4),
                    new DateOnly(2026, 9, 25),
                }));
            }
        }

        [Test]
        public void ExpandToBlackoutDays_EverySeventhFriday_ExcludesOffIntervalWeeks()
        {
            var rule = new RecurringBlackoutRule([.. FridayOnly], 7, new DateOnly(2026, 6, 12), null, string.Empty);

            var days = MatchedDays(rule, new DateOnly(2026, 6, 12), new DateOnly(2026, 12, 31));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(days, Does.Not.Contain(new DateOnly(2026, 6, 19)));
                Assert.That(days, Is.EquivalentTo(new[]
                {
                    new DateOnly(2026, 6, 12),
                    new DateOnly(2026, 7, 31),
                    new DateOnly(2026, 9, 18),
                    new DateOnly(2026, 11, 6),
                    new DateOnly(2026, 12, 25),
                }));
            }
        }

        [Test]
        public void ExpandToBlackoutDays_MondayStartFridaySelectionEveryTwoWeeks_AnchorsParityToRuleStartWeek()
        {
            var rule = new RecurringBlackoutRule([.. FridayOnly], 2, new DateOnly(2026, 6, 8), null, string.Empty);

            var days = MatchedDays(rule, new DateOnly(2026, 6, 8), new DateOnly(2026, 7, 31));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(days, Does.Not.Contain(new DateOnly(2026, 6, 19)));
                Assert.That(days, Is.EquivalentTo(new[]
                {
                    new DateOnly(2026, 6, 12),
                    new DateOnly(2026, 6, 26),
                    new DateOnly(2026, 7, 10),
                    new DateOnly(2026, 7, 24),
                }));
            }
        }

        [Test]
        public void ExpandToBlackoutDays_OneDayWindowOnAMatchingWeekday_MatchesThatDay()
        {
            var rule = new RecurringBlackoutRule([.. FridayOnly], 1, new DateOnly(2026, 6, 12), null, string.Empty);

            var days = MatchedDays(rule, new DateOnly(2026, 6, 19), new DateOnly(2026, 6, 19));

            Assert.That(days, Is.EqualTo(new[] { new DateOnly(2026, 6, 19) }));
        }

        // The constructor refuses an empty weekday list, so this builds the stored shape the way EF would: through the private setter.
        private static RecurringBlackoutRule StoredRuleWithNoWeekdays(DateOnly start)
        {
            var rule = new RecurringBlackoutRule(FridayOnly, 1, start, null, string.Empty);
            typeof(RecurringBlackoutRule).GetProperty(nameof(RecurringBlackoutRule.Weekdays))!.SetValue(rule, new List<DayOfWeek>());
            return rule;
        }

        private static List<DateOnly> MatchedDays(RecurringBlackoutRule rule, DateOnly windowStart, DateOnly windowEnd)
        {
            return rule.ExpandToBlackoutDays(windowStart, windowEnd).Select(period => period.Start).ToList();
        }
    }
}
