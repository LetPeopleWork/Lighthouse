using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Tests.TestDoubles;

namespace Lighthouse.Backend.Tests.Models
{
    public class DeliveryTest
    {
        private static readonly BlackoutPeriod[] NoBlackoutPeriods = [];

        /// <summary>
        /// Bug #5567: a fixed instant on a UTC instance. The expectations below are unchanged from
        /// before the anchor moved - the point is that they no longer RE-DERIVE the production
        /// expression, which is root cause D.
        /// </summary>
        private static readonly FakeLighthouseClock Clock =
            new(new DateTimeOffset(2026, 7, 27, 10, 0, 0, TimeSpan.Zero), TimeZoneInfo.Utc);

        [Test]
        public void Constructor_WithValidData_CreatesDelivery()
        {
            // Arrange
            const string name = "Q1 Release";
            var date = DateTime.UtcNow.AddDays(30);
            const int portfolioId = 1;

            // Act
            var delivery = new Delivery(name, date, portfolioId);

            using (Assert.EnterMultipleScope())
            {
                // Assert
                Assert.That(delivery.Name, Is.EqualTo(name));
                Assert.That(delivery.Date, Is.EqualTo(date));
                Assert.That(delivery.PortfolioId, Is.EqualTo(portfolioId));
                Assert.That(delivery.FeatureIds, Is.Not.Null);
                
                Assert.That(delivery.FeatureIds, Has.Count.EqualTo(0));
            }
        }

        /// <summary>
        /// A Delivery that follows a Release elsewhere takes whatever date the Release carries, and a
        /// Release that shipped last month is a perfectly ordinary thing to point one at. Refusing a
        /// past date is a rule about what somebody may type in, not about what a Delivery can be, so
        /// it is asked at the API and no longer here.
        /// </summary>
        [Test]
        public void Constructor_WithPastDate_CreatesDelivery()
        {
            var pastDate = DateTime.UtcNow.AddDays(-1);

            var delivery = new Delivery("Past Release", pastDate, 1);

            Assert.That(delivery.Date, Is.EqualTo(pastDate));
        }

        [Test]
        public void Constructor_WithTheInstanceNextDay_CreatesDelivery()
        {
            var tomorrow = Clock.TodayAsUtcMidnight.AddDays(1);

            var delivery = new Delivery("Q1 Release", tomorrow, 1);

            Assert.That(delivery.Date, Is.EqualTo(tomorrow));
        }

        [Test]
        public void Constructor_WithEmptyName_ThrowsArgumentException()
        {
            // Arrange
            const string emptyName = "";
            var futureDate = DateTime.UtcNow.AddDays(30);
            const int portfolioId = 1;

            // Act & Assert
            var exception = Assert.Throws<ArgumentException>(() => new Delivery(emptyName, futureDate, portfolioId));
            Assert.That(exception.Message, Is.EqualTo("Name cannot be null or empty"));
        }

        [Test]
        public void Constructor_WithNullName_ThrowsArgumentException()
        {
            // Arrange
            string nullName = null!;
            var futureDate = DateTime.UtcNow.AddDays(30);
            const int portfolioId = 1;

            // Act & Assert
            var exception = Assert.Throws<ArgumentException>(() => new Delivery(nullName, futureDate, portfolioId));
            Assert.That(exception.Message, Is.EqualTo("Name cannot be null or empty"));
        }

        [Test]
        public void ReplaceFeatures_ValidFeature_AddsToCollection()
        {
            // Arrange
            var delivery = new Delivery("Test Delivery", DateTime.UtcNow.AddDays(30), 1);
            var feature = new Feature { Id = 1 };

            // Act
            delivery.ReplaceFeatures([feature]);

            // Assert
            Assert.That(delivery.FeatureIds, Has.Count.EqualTo(1));
            Assert.That(delivery.FeatureIds, Does.Contain(feature.Id));
        }

        #region SelectionMode Tests

        [Test]
        public void SelectionMode_DefaultsToManual()
        {
            var delivery = new Delivery("Test", DateTime.UtcNow.AddDays(30), 1);
            
            Assert.That(delivery.SelectionMode, Is.EqualTo(DeliverySelectionMode.Manual));
        }

        [Test]
        public void SelectionMode_CanBeSetToRuleBased()
        {
            var delivery = new Delivery("Test", DateTime.UtcNow.AddDays(30), 1)
            {
                SelectionMode = DeliverySelectionMode.RuleBased
            };
            
            Assert.That(delivery.SelectionMode, Is.EqualTo(DeliverySelectionMode.RuleBased));
        }

        [Test]
        public void RuleDefinitionJson_DefaultsToNull()
        {
            var delivery = new Delivery("Test", DateTime.UtcNow.AddDays(30), 1);
            
            Assert.That(delivery.RuleDefinitionJson, Is.Null);
        }

        [Test]
        public void RuleDefinitionJson_CanBeSet()
        {
            var delivery = new Delivery("Test", DateTime.UtcNow.AddDays(30), 1)
            {
                RuleDefinitionJson = "{\"conditions\":[]}"
            };
            
            Assert.That(delivery.RuleDefinitionJson, Is.EqualTo("{\"conditions\":[]}"));
        }

        [Test]
        public void RuleSchemaVersion_DefaultsToNull()
        {
            var delivery = new Delivery("Test", DateTime.UtcNow.AddDays(30), 1);
            
            Assert.That(delivery.RuleSchemaVersion, Is.Null);
        }

        [Test]
        public void RuleSchemaVersion_CanBeSet()
        {
            var delivery = new Delivery("Test", DateTime.UtcNow.AddDays(30), 1)
            {
                RuleSchemaVersion = 1
            };
            
            Assert.That(delivery.RuleSchemaVersion, Is.EqualTo(1));
        }

        #endregion

        #region Overdue

        /// <summary>
        /// The day of the target itself is not overdue - the day is not over, and saying otherwise on
        /// the morning of the target date tells a forecaster they have missed something they have not.
        /// It is deliberately not the same comparison as the hand-entry guard, which refuses a date
        /// that is not in the FUTURE and so refuses today as well.
        /// </summary>
        [TestCase(-1, true)]
        [TestCase(0, false)]
        [TestCase(1, false)]
        public void A_target_is_overdue_only_once_its_day_has_been_and_gone(int daysFromToday, bool expected)
        {
            var today = new DateOnly(2026, 8, 25);
            var delivery = new Delivery("Release 3.0", new DateTime(2026, 8, 25, 0, 0, 0, DateTimeKind.Utc).AddDays(daysFromToday), 1);

            Assert.That(delivery.IsOverdue(today), Is.EqualTo(expected));
        }

        /// <summary>
        /// A target is a day, not a moment, so a Delivery dated late on the day it is due is no more
        /// overdue than one dated at midnight. Reading the instant instead would make the answer depend
        /// on a time nobody ever entered.
        /// </summary>
        [Test]
        public void A_target_carrying_a_time_of_day_is_still_judged_on_its_day()
        {
            var delivery = new Delivery("Release 3.0", new DateTime(2026, 8, 25, 23, 30, 0, DateTimeKind.Utc), 1);

            Assert.That(delivery.IsOverdue(new DateOnly(2026, 8, 25)), Is.False);
        }

        #endregion
    }
}