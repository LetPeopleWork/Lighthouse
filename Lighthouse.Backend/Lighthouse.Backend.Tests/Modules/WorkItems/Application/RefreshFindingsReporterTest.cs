using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Tests.TestHelpers;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Application
{
    /// <summary>
    /// A tracker that pages an unordered query can send the same record twice. The refresh keeps the first copy of each,
    /// and tells the operator how many copies it dropped and which reference ids they had. It also names the items that are
    /// there but cannot be read.
    /// </summary>
    [TestFixture]
    public class RefreshFindingsReporterTest
    {
        [Test]
        public void Duplicate_copies_are_dropped_and_counted_in_one_warning()
        {
            var logger = new RecordingLogger<RefreshFindingsReporter>();

            var kept = new RefreshFindingsReporter(logger).DeduplicateByReferenceId(
                new List<string> { "A:first", "A:second", "A:third", "B:first", "B:second", "C:only" }, "Team Atlantic", record => record.Split(':')[0]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(kept, Is.EqualTo(new List<string> { "A:first", "B:first", "C:only" }));
                Assert.That(logger.Warnings, Is.EqualTo(new List<string>
                {
                    "Work Tracking System returned 3 duplicate copies for Team Atlantic - keeping the first copy of each. Affected Reference Ids: A,B",
                }));
            }
        }

        [Test]
        public void An_answer_without_duplicates_writes_no_warning()
        {
            var logger = new RecordingLogger<RefreshFindingsReporter>();

            var kept = new RefreshFindingsReporter(logger).DeduplicateByReferenceId(new List<string> { "A", "B" }, "Team Atlantic", record => record);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(kept, Is.EqualTo(new List<string> { "A", "B" }));
                Assert.That(logger.Warnings, Is.Empty);
            }
        }

        [TestCase(0, null)]
        [TestCase(20, "LH1-19 (no title), LH1-20 (no title)")]
        public void Items_that_cannot_be_read_are_named_in_one_warning_up_to_twenty(int unreadable, string? endOfTheWarning)
        {
            var logger = new RecordingLogger<RefreshFindingsReporter>();

            new RefreshFindingsReporter(logger).ReportWhatCouldNotBeRead("Checkout", ItemsWithoutATitle(unreadable), []);

            Assert.That(logger.Warnings, endOfTheWarning is null ? Is.Empty : Has.Exactly(1).Items.And.All.EndsWith(endOfTheWarning));
        }

        // The warning above is shortened, but the screen counts what the finding holds.
        [Test]
        public void One_finding_holds_every_item_that_cannot_be_read_with_its_reason_and_names_no_setting()
        {
            var findings = new RefreshFindingsReporter(new RecordingLogger<RefreshFindingsReporter>()).ReportWhatCouldNotBeRead("Checkout", ItemsWithoutATitle(23), []);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(findings.Select(finding => (finding.Kind, finding.Setting, finding.Named)),
                    Is.EqualTo(new List<(RefreshFindingKind, RefreshFindingSetting?, string)> { (RefreshFindingKind.CardsCouldNotBeRead, null, string.Empty) }));
                Assert.That(findings.SelectMany(finding => finding.Seen), Is.EqualTo(Enumerable.Range(1, 23).Select(number => $"LH1-{number} (no title)")));
            }
        }

        [Test]
        public void Files_whose_ID_could_be_wrong_are_named_only_in_the_log_with_what_that_means_for_the_unit()
        {
            var logger = new RecordingLogger<RefreshFindingsReporter>();

            var findings = new RefreshFindingsReporter(logger).ReportWhatCouldNotBeRead("Checkout", [], ["features/LH1-12-login.md", "features/login.md"]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(logger.Warnings, Is.EqualTo(new List<string>
                {
                    "Checkout: no item is removed, because the ID in 2 files could be wrong: features/LH1-12-login.md, features/login.md",
                }));
                Assert.That(findings, Is.Empty);
            }
        }

        private static List<UnreadableItem> ItemsWithoutATitle(int count)
            => [.. Enumerable.Range(1, count).Select(number => new UnreadableItem($"LH1-{number}", "no title"))];
    }
}
