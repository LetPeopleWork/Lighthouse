using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.WriteBack;

namespace Lighthouse.Backend.Tests.Acceptance.WriteBackOnMapping
{
    /// <summary>
    /// A tracker that could not be kept quiet still gets the values, and a tracker that needs no permission to stay
    /// quiet never makes a refresh warn about notifications.
    /// </summary>
    [TestFixture]
    public class QuietWriteBackAtThePortTest
    {
        private RefreshesThatWriteBack refreshes = null!;

        [SetUp]
        public void SetUp() => refreshes = new RefreshesThatWriteBack();

        [TearDown]
        public void TearDown() => refreshes.Dispose();

        [Test]
        public async Task A_refresh_whose_writes_could_not_be_silenced_still_wrote_the_values()
        {
            var unit = refreshes.AnUpperUnitWhoseSizeAndForecastAreWrittenBack();
            refreshes.AnItemWhoseStoredSizeAndForecastAreBothOutOfDate(unit, "PROJ-1", size: 5);
            refreshes.TheForecastRunCompletesIn(10);
            refreshes.Suppression = NotificationSuppression.NotSuppressed;

            await refreshes.TheScheduledRefreshRuns(unit);

            Assert.That(refreshes.TheStoredValueOf("PROJ-1", unit.SizeFieldId), Is.EqualTo("5"),
                "A connection that cannot suppress notifications still writes.");
        }

        [Test]
        public async Task An_azure_devops_refresh_never_warns_about_notifications()
        {
            var unit = refreshes.AnUpperUnitWhoseSizeAndForecastAreWrittenBack(WorkTrackingSystems.AzureDevOps);
            refreshes.AnItemWhoseStoredSizeAndForecastAreBothOutOfDate(unit, "42", size: 5);
            refreshes.TheForecastRunCompletesIn(10);

            await refreshes.TheScheduledRefreshRuns(unit);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refreshes.Writes, Is.Not.Empty, "Nothing was written, so there was nothing to warn about.");
                Assert.That(refreshes.Logs.SawAnything, Is.True, "The capture saw no log at all, so the assertion below cannot fail.");
                Assert.That(
                    refreshes.Logs.Warnings.Where(warning => warning.Contains("email", StringComparison.OrdinalIgnoreCase) || warning.Contains("Administer Projects", StringComparison.OrdinalIgnoreCase)),
                    Is.Empty,
                    "Only a refused suppression is a permission problem worth warning about.");
            }
        }
    }
}
