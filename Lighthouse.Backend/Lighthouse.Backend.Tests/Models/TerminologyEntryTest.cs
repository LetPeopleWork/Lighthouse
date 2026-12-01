using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Tests.Models
{
    [TestFixture]
    public class TerminologyEntryTest
    {
        [Test]
        public void TerminologyEntry_ValidData_CreatedSuccessfully()
        {
            // Arrange & Act
            var entry = new TerminologyEntry
            {
                Key = "WorkItem",
                Description = "A single unit of work to be completed",
                DefaultValue = "Work Item"
            };

            // Assert
            using (Assert.EnterMultipleScope())
            {
                Assert.That(entry.Key, Is.EqualTo("WorkItem"));
                Assert.That(entry.Description, Is.EqualTo("A single unit of work to be completed"));
                Assert.That(entry.DefaultValue, Is.EqualTo("Work Item"));
            }
        }

        [Test]
        public void A_new_entry_starts_with_every_word_empty()
        {
            var entry = new TerminologyEntry();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(entry.Key, Is.Empty);
                Assert.That(entry.Description, Is.Empty);
                Assert.That(entry.DefaultValue, Is.Empty);
                Assert.That(entry.Value, Is.Empty);
            }
        }

        [TestCase("Team", "")]
        [TestCase("Squad", "Squad")]
        [TestCase("team", "team")]
        public void An_entry_renders_its_default_word_with_an_empty_value_and_any_other_word_as_itself(string word, string value)
        {
            var entry = new TerminologyEntry { Key = "team", DefaultValue = "Team" };

            Assert.That(entry.ValueRendering(word), Is.EqualTo(value));
        }

        [Test]
        public void TerminologyEntry_ImplementsIEntity_HasIdProperty()
        {
            // Arrange & Act
            var entry = new TerminologyEntry();

            // Assert
            Assert.That(entry, Is.InstanceOf<IEntity>());
            Assert.That(entry.Id, Is.GreaterThanOrEqualTo(0));
        }
    }
}
