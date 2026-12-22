using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Tests.Models
{
    public class WorkTrackingSystemConnectionTest
    {
        [Test]
        public void The_Portfolios_size_estimate_and_estimation_defaults_move_their_levels_defaults_in_step()
        {
            var subject = new WorkTrackingSystemConnection { SizeEstimateFieldForPortfolios = 5 };
            Assert.That(subject.DefaultsFor(LevelId.Portfolio).SizeEstimateFieldId, Is.EqualTo(5));

            var inPoints = new EstimationBundle(6, "points", false, []);
            subject.EstimationForPortfolios = inPoints;
            Assert.That(subject.DefaultsFor(LevelId.Portfolio).Estimation, Is.EqualTo(inPoints));
        }

        [Test]
        public void GetWorkTrackingSystemConnectionOptionByKey_NoOptionWithKey_Throws()
        {
            var subject = CreateSubject();

            Assert.Throws<ArgumentException>(() => subject.GetWorkTrackingSystemConnectionOptionByKey("MyKey"));
        }

        [Test]
        public void GetWorkTrackingSystemConnectionOptionByKey_OptionAvailable_ReturnsValue()
        {
            var subject = CreateSubject();
            var value = subject.GetWorkTrackingSystemConnectionOptionByKey("Key");

            Assert.That(value, Is.EqualTo("Value"));
        }

        [Test]
        public void GetWorkTrackingSystemConnectionOptionByKey_Generic_NoOptionWithKey_ReturnsNull()
        {
            var subject = CreateSubject();

            var value = subject.GetWorkTrackingSystemConnectionOptionByKey<int>("Missing");

            Assert.That(value, Is.Null);
        }

        [Test]
        public void GetWorkTrackingSystemConnectionOptionByKey_Generic_ValueAvailable_ReturnsParsedValue()
        {
            var subject = new WorkTrackingSystemConnection();
            subject.Options.Add(new WorkTrackingSystemConnectionOption { Key = "Timeout", Value = "42" });

            var value = subject.GetWorkTrackingSystemConnectionOptionByKey<int>("Timeout");

            Assert.That(value, Is.EqualTo(42));
        }

        [Test]
        public void AdditionalFieldDefinitions_EmptyByDefault()
        {
            var subject = new WorkTrackingSystemConnection();

            Assert.That(subject.AdditionalFieldDefinitions, Is.Empty);
        }

        [Test]
        public void AdditionalFieldDefinitions_CanAddFields()
        {
            var subject = new WorkTrackingSystemConnection();
            var field = new AdditionalFieldDefinition
            {
                DisplayName = "Iteration Path",
                Reference = "System.IterationPath"
            };

            subject.AdditionalFieldDefinitions.Add(field);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(subject.AdditionalFieldDefinitions, Has.Count.EqualTo(1));
                Assert.That(subject.AdditionalFieldDefinitions[0].DisplayName, Is.EqualTo("Iteration Path"));
                Assert.That(subject.AdditionalFieldDefinitions[0].Reference, Is.EqualTo("System.IterationPath"));
            }
        }

        [Test]
        public void AdditionalFieldDefinitions_FieldIdIsStable_AfterDisplayNameEdit()
        {
            var subject = new WorkTrackingSystemConnection();
            var field = new AdditionalFieldDefinition
            {
                Id = 42,
                DisplayName = "Original Name",
                Reference = "some.ref"
            };
            subject.AdditionalFieldDefinitions.Add(field);
            var originalId = field.Id;

            subject.AdditionalFieldDefinitions[0].DisplayName = "New Name";

            Assert.That(subject.AdditionalFieldDefinitions[0].Id, Is.EqualTo(originalId));
        }

        [Test]
        public void AdditionalFieldDefinitions_FieldIdIsStable_AfterReferenceEdit()
        {
            var subject = new WorkTrackingSystemConnection();
            var field = new AdditionalFieldDefinition
            {
                Id = 42,
                DisplayName = "Field Name",
                Reference = "original.ref"
            };
            subject.AdditionalFieldDefinitions.Add(field);
            var originalId = field.Id;

            subject.AdditionalFieldDefinitions[0].Reference = "new.ref";

            Assert.That(subject.AdditionalFieldDefinitions[0].Id, Is.EqualTo(originalId));
        }

        [Test]
        public void HoldsStoredField_AFieldNotStoredYet_IsNotHeldEvenThoughItsIdOfZeroMatches()
        {
            var subject = new WorkTrackingSystemConnection();
            subject.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { DisplayName = "Epic Link", Reference = "customfield_10008" });

            Assert.That(subject.HoldsStoredField(0), Is.False);
        }

        [Test]
        public void RegisterPredefinedFields_FieldMissing_AddsItAsPredefinedAndReportsAChange()
        {
            var subject = new WorkTrackingSystemConnection();

            var changed = subject.RegisterPredefinedFields([Wanted("Flagged", "customfield_1")]);

            var added = subject.AdditionalFieldDefinitions.Single();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(changed, Is.True);
                Assert.That(added.IsPredefined, Is.True);
                Assert.That(added.DisplayName, Is.EqualTo("Flagged"));
                Assert.That(added.Reference, Is.EqualTo("customfield_1"));
            }
        }

        [Test]
        public void RegisterPredefinedFields_DriftedReference_CorrectsTheStoredRowInPlace()
        {
            var subject = new WorkTrackingSystemConnection();
            var stored = new AdditionalFieldDefinition { Id = 7, DisplayName = "Flagged", Reference = "stale", IsPredefined = true };
            subject.AdditionalFieldDefinitions.Add(stored);

            var changed = subject.RegisterPredefinedFields([Wanted("Flagged", "customfield_1")]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(changed, Is.True);
                Assert.That(subject.AdditionalFieldDefinitions.Single(), Is.SameAs(stored));
                Assert.That(stored.Id, Is.EqualTo(7));
                Assert.That(stored.Reference, Is.EqualTo("customfield_1"));
            }
        }

        [Test]
        public void RegisterPredefinedFields_IdenticalReference_ChangesNothing()
        {
            var subject = new WorkTrackingSystemConnection();
            subject.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = 7, DisplayName = "Flagged", Reference = "customfield_1", IsPredefined = true });

            var changed = subject.RegisterPredefinedFields([Wanted("Flagged", "customfield_1")]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(changed, Is.False);
                Assert.That(subject.AdditionalFieldDefinitions, Has.Count.EqualTo(1));
            }
        }

        [Test]
        public void RegisterPredefinedFields_UserFieldSharesTheDisplayName_AddsAPredefinedRowAndLeavesTheUserFieldAlone()
        {
            var subject = new WorkTrackingSystemConnection();
            var userField = new AdditionalFieldDefinition { Id = 7, DisplayName = "Flagged", Reference = "customfield_user" };
            subject.AdditionalFieldDefinitions.Add(userField);

            subject.RegisterPredefinedFields([Wanted("Flagged", "customfield_1")]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(subject.AdditionalFieldDefinitions, Has.Count.EqualTo(2));
                Assert.That(userField.Reference, Is.EqualTo("customfield_user"));
                Assert.That(userField.IsPredefined, Is.False);
            }
        }

        [Test]
        public void RegisterPredefinedFields_AnyNumberOfRunsAndReferences_NeverHoldsMoreThanOneRowAndKeepsItsId()
        {
            var random = new Random(6540);
            var subject = new WorkTrackingSystemConnection();
            subject.RegisterPredefinedFields([Wanted("Flagged", "customfield_0")]);
            subject.AdditionalFieldDefinitions.Single().Id = 42;

            for (var run = 0; run < 50; run++)
            {
                subject.RegisterPredefinedFields([Wanted("Flagged", $"customfield_{random.Next(5)}")]);
            }

            var predefined = subject.AdditionalFieldDefinitions.Where(field => field.IsPredefined).ToList();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(predefined, Has.Count.EqualTo(1));
                Assert.That(predefined.Single().Id, Is.EqualTo(42));
            }
        }

        [Test]
        public void CopyWithAdditionalFields_AStoredConnection_CarriesWhatTheTrackerIsAskedWith()
        {
            var subject = new WorkTrackingSystemConnection
            {
                Id = 7,
                Name = "Jira prod",
                WorkTrackingSystem = WorkTrackingSystems.Jira,
                AuthenticationMethodKey = "jira.datacenter",
            };
            subject.Options.Add(new WorkTrackingSystemConnectionOption
            {
                Key = "ApiToken",
                Value = "stored-secret",
                IsSecret = true,
                IsOptional = true,
                WorkTrackingSystemConnectionId = 7,
            });

            var copy = subject.CopyWithAdditionalFields([]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That((copy.Id, copy.Name, copy.WorkTrackingSystem, copy.AuthenticationMethodKey),
                    Is.EqualTo((7, "Jira prod", WorkTrackingSystems.Jira, "jira.datacenter")));
                Assert.That(copy.Options.Select(option => (option.Key, option.Value, option.IsSecret, option.IsOptional, option.WorkTrackingSystemConnectionId)),
                    Is.EqualTo(new[] { ("ApiToken", "stored-secret", true, true, 7) }.AsEnumerable()));
            }
        }

        [Test]
        public void AdditionalFieldsAsServed_StaleStoredReference_ShowsTheResolvedOneWithTheStoredIdAndStoresNothing()
        {
            var subject = new WorkTrackingSystemConnection();
            var stored = new AdditionalFieldDefinition { Id = 7, DisplayName = "Flagged", Reference = "stale", IsPredefined = true };
            subject.AdditionalFieldDefinitions.Add(stored);

            var served = subject.AdditionalFieldsAsServed([Wanted("Flagged", "customfield_1")]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(served.Single().Id, Is.EqualTo(7));
                Assert.That(served.Single().Reference, Is.EqualTo("customfield_1"));
                Assert.That(served.Single(), Is.Not.SameAs(stored));
                Assert.That(stored.Reference, Is.EqualTo("stale"));
            }
        }

        [Test]
        public void AdditionalFieldsAsServed_NoStoredRow_InventsNoField()
        {
            var subject = new WorkTrackingSystemConnection();

            var served = subject.AdditionalFieldsAsServed([Wanted("Flagged", "customfield_1")]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(served, Is.Empty);
                Assert.That(subject.AdditionalFieldDefinitions, Is.Empty);
            }
        }

        [Test]
        public void AdditionalFieldsAsServed_UserFieldWithTheSameNameAsAPredefinedOne_KeepsItsOwnReference()
        {
            var subject = new WorkTrackingSystemConnection();
            subject.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = 7, DisplayName = "Flagged", Reference = "customfield_user" });

            var served = subject.AdditionalFieldsAsServed([Wanted("Flagged", "customfield_1")]);

            Assert.That(served.Single().Reference, Is.EqualTo("customfield_user"));
        }

        [Test]
        public void AdditionalFieldsAsServed_TwoStoredRowsOfAPredefinedName_OnlyTheFirstFollowsTheTracker()
        {
            var subject = new WorkTrackingSystemConnection();
            subject.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = 7, DisplayName = "Flagged", Reference = "stale_first", IsPredefined = true });
            subject.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = 8, DisplayName = "Flagged", Reference = "stale_second", IsPredefined = true });

            var served = subject.AdditionalFieldsAsServed([Wanted("Flagged", "customfield_1")]);

            Assert.That(served.Select(field => field.Reference), Is.EqualTo(TheFirstFollowsTheTrackerTheSecondKeepsItsOwn));
        }

        [Test]
        public void AdditionalFieldsAsServed_PredefinedRowTheTrackerDoesNotResolve_KeepsItsStoredReference()
        {
            var subject = new WorkTrackingSystemConnection();
            subject.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = 7, DisplayName = "Flagged", Reference = "stored", IsPredefined = true });

            var served = subject.AdditionalFieldsAsServed([Wanted("Other", "customfield_9")]);

            Assert.That(served.Single().Reference, Is.EqualTo("stored"));
        }

        private static readonly string[] TheFirstFollowsTheTrackerTheSecondKeepsItsOwn = ["customfield_1", "stale_second"];

        private static AdditionalFieldDefinition Wanted(string displayName, string reference)
            => new() { DisplayName = displayName, Reference = reference, IsPredefined = true };

        private WorkTrackingSystemConnection CreateSubject()
        {
            var subject = new WorkTrackingSystemConnection();
            var option = new WorkTrackingSystemConnectionOption
            {
                Key = "Key",
                Value = "Value"
            };

            subject.Options.Add(option);

            return subject;
        }
    }
}
