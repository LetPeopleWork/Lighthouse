using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Tests.Models
{
    /// <summary>
    /// What a Delivery that follows a Release elsewhere may and may not be asked to do. The far side
    /// owns the name, the date and the Feature list, so a hand-written change to any of them is
    /// refused rather than merged, and releasing the Delivery - not editing it - is the way back to
    /// choosing those three yourself.
    /// </summary>
    public class DeliverySourceBindingInvariantTest
    {
        private const string ReleaseSourceKey = "jira-release";
        private const string ReleaseId = "10412";
        private const string ASecondRelease = "10999";
        private const string ReleaseName = "2026 Q4";
        private const string SourceBoundCode = "delivery-source-bound";
        private const string NotSourceBoundCode = "delivery-not-source-bound";
        private const int TheDeliveryOnScreen = 4711;
        private const string RenamedByHand = "Renamed By Hand";
        private const string FeatureAddedByHand = "Added By Hand";
        private static readonly DeliveryRuleSet ARuleChosenByHand =
            DeliveryRuleSet.Of(null, [new WorkItemRuleCondition { FieldKey = "state", Operator = "equals", Value = "Done" }]);

        private static readonly DateTime ReleaseDate = TestToday.AFutureDate;

        private static readonly string[] FeaturesTheReleaseNames = ["Checkout", "Search"];

        private static readonly string[] JustTheFeatureAddedByHand = [FeatureAddedByHand];

        [Test]
        public void A_Delivery_made_to_follow_a_Release_records_where_it_follows_and_which_Release_it_follows_there()
        {
            var delivery = ADeliveryChosenByHand();

            delivery.BindToSource(ReleaseSourceKey, ReleaseId);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(delivery.SelectionMode, Is.EqualTo(DeliverySelectionMode.SourceBound));
                Assert.That(delivery.SourceKey, Is.EqualTo(ReleaseSourceKey));
                Assert.That(delivery.SourceReference, Is.EqualTo(ReleaseId));
            }
        }

        /// <summary>
        /// The Release is held by its id rather than its name, so renaming it on the far side leaves
        /// the Delivery pointing at the same Release.
        /// </summary>
        [Test]
        public void A_Delivery_holds_the_Release_by_something_a_rename_on_the_far_side_cannot_move()
        {
            var delivery = ADeliveryChosenByHand();

            delivery.BindToSource(ReleaseSourceKey, ReleaseId);

            Assert.That(delivery.SourceReference, Is.Not.EqualTo(ReleaseName));
        }

        [Test]
        public void A_Delivery_that_has_only_just_started_following_a_Release_claims_nothing_about_having_heard_from_it()
        {
            var delivery = ADeliveryChosenByHand();

            delivery.BindToSource(ReleaseSourceKey, ReleaseId);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(delivery.SourceLastSyncedOn, Is.Null);
                Assert.That(delivery.SourceUnavailableReason, Is.Null);
            }
        }

        [TestCaseSource(nameof(EveryHandWriteToWhatTheReleaseOwns))]
        public void A_source_bound_Delivery_refuses_every_hand_write_to_the_fields_the_Release_owns(Action<Delivery> handWrite)
        {
            var delivery = ADeliveryFollowingARelease();

            Assert.Throws<DeliverySourceBoundException>(() => handWrite(delivery));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(delivery.Name, Is.EqualTo(ReleaseName));
                Assert.That(delivery.Date, Is.EqualTo(ReleaseDate));
                Assert.That(delivery.Features.Select(feature => feature.Name), Is.EqualTo(FeaturesTheReleaseNames));
                Assert.That(delivery.SelectionMode, Is.EqualTo(DeliverySelectionMode.SourceBound));
                Assert.That(delivery.SourceKey, Is.EqualTo(ReleaseSourceKey));
                Assert.That(delivery.SourceReference, Is.EqualTo(ReleaseId));
            }
        }

        /// <summary>
        /// A screen shows the sentence, so an empty one leaves somebody looking at a Delivery that
        /// refused without saying why. "Follows a source" and "follows nothing" are opposite
        /// instructions - one says release it first, the other says it is already released - and a
        /// single shared wording would tell somebody to do the reverse of what they need.
        /// </summary>
        [TestCaseSource(nameof(EveryRefusalTheBindingRaises))]
        public void The_refusal_names_the_Delivery_and_says_which_of_the_two_opposite_things_to_do_about_it(
            Func<Delivery> aDelivery, Action<Delivery> theRefusedMove, string expectedCode, string whatItSaysToDoAboutIt)
        {
            var delivery = aDelivery();
            delivery.Id = TheDeliveryOnScreen;

            var refusal = Assert.Throws<DeliverySourceBoundException>(() => theRefusedMove(delivery));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refusal?.DeliveryId, Is.EqualTo(TheDeliveryOnScreen));
                Assert.That(refusal?.Code, Is.EqualTo(expectedCode));
                Assert.That(refusal?.Message, Does.Contain($"Delivery {TheDeliveryOnScreen}"));
                Assert.That(refusal?.Message, Does.Contain(whatItSaysToDoAboutIt));
            }
        }

        private static IEnumerable<TestCaseData> EveryRefusalTheBindingRaises()
        {
            yield return new TestCaseData(
                    (Func<Delivery>)ADeliveryFollowingARelease,
                    (Action<Delivery>)(delivery => delivery.Rename(RenamedByHand)),
                    SourceBoundCode,
                    "cannot be changed by hand")
                .SetName("Editing what the Release owns");

            yield return new TestCaseData(
                    (Func<Delivery>)ADeliveryFollowingARelease,
                    (Action<Delivery>)(delivery => delivery.BindToSource(ReleaseSourceKey, ASecondRelease)),
                    SourceBoundCode,
                    "already follows a source")
                .SetName("Pointing it at a second Release");

            yield return new TestCaseData(
                    (Func<Delivery>)ADeliveryChosenByHand,
                    (Action<Delivery>)(delivery => delivery.Unbind()),
                    NotSourceBoundCode,
                    "does not follow a source")
                .SetName("Releasing one that follows nothing");
        }

        [Test]
        public void Releasing_a_Delivery_hands_back_the_name_date_and_Features_the_Release_last_gave_it()
        {
            var delivery = ADeliveryFollowingARelease();

            delivery.Unbind();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(delivery.SelectionMode, Is.EqualTo(DeliverySelectionMode.Manual));
                Assert.That(delivery.Name, Is.EqualTo(ReleaseName));
                Assert.That(delivery.Date, Is.EqualTo(ReleaseDate));
                Assert.That(delivery.Features.Select(feature => feature.Name), Is.EqualTo(FeaturesTheReleaseNames));
            }
        }

        /// <summary>
        /// A Delivery that says it is chosen by hand while still naming a Release is the one state
        /// this must never leave behind: the next refresh would find it and start overwriting a
        /// Delivery somebody believes is theirs to edit.
        /// </summary>
        [Test]
        public void Releasing_a_Delivery_leaves_no_trace_of_the_Release_it_used_to_follow()
        {
            var delivery = ADeliveryFollowingARelease();

            delivery.Unbind();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(delivery.SourceKey, Is.Null);
                Assert.That(delivery.SourceReference, Is.Null);
            }
        }

        [TestCaseSource(nameof(EveryHandWriteOnADeliveryThatFollowsNothing))]
        public void A_Delivery_that_follows_no_Release_carries_out_every_hand_write(Func<Delivery> aDelivery, Action<Delivery> handWrite, Action<Delivery> assertItLanded)
        {
            var delivery = aDelivery();

            handWrite(delivery);

            using (Assert.EnterMultipleScope())
            {
                assertItLanded(delivery);
                Assert.That(delivery.SelectionMode, Is.Not.EqualTo(DeliverySelectionMode.SourceBound));
                Assert.That(delivery.SourceKey, Is.Null);
                Assert.That(delivery.SourceReference, Is.Null);
            }
        }

        /// <summary>
        /// Started from a Delivery that HAS heard from its Release, so this says the release clears the
        /// note rather than that there was never one to clear. A Delivery released while its source was
        /// unreachable is the case that bites: it would go back to being somebody's to edit while still
        /// carrying a reason it had stopped answering, and every screen reading that reason would say
        /// a hand-maintained Delivery has a broken source.
        /// </summary>
        [Test]
        public void A_released_Delivery_claims_nothing_about_the_Release_it_used_to_hear_from()
        {
            var delivery = ADeliveryFollowingARelease();
            delivery.SyncFromSource(ReleaseName, ReleaseDate, delivery.Features.ToList(), TestToday.AmbientAsUtcMidnight);

            delivery.Unbind();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(delivery.SourceLastSyncedOn, Is.Null);
                Assert.That(delivery.SourceUnavailableReason, Is.Null);
            }
        }

        [TestCaseSource(nameof(EveryHandWriteToWhatTheReleaseOwns))]
        public void A_released_Delivery_accepts_every_hand_write_the_Release_used_to_refuse(Action<Delivery> handWrite)
        {
            var delivery = ADeliveryFollowingARelease();
            delivery.Unbind();

            Assert.DoesNotThrow(() => handWrite(delivery));
        }

        [Test]
        public void A_released_Delivery_can_be_renamed_by_hand_again()
        {
            var delivery = ADeliveryFollowingARelease();
            delivery.Unbind();

            delivery.Rename("Renamed By Hand");

            Assert.That(delivery.Name, Is.EqualTo("Renamed By Hand"));
        }

        [Test]
        public void A_Delivery_following_nothing_cannot_be_released()
        {
            var delivery = ADeliveryChosenByHand();
            var versionAnOpenEditorHolds = delivery.ConcurrencyToken;

            Assert.Throws<DeliverySourceBoundException>(delivery.Unbind);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(delivery.SelectionMode, Is.EqualTo(DeliverySelectionMode.Manual));
                Assert.That(delivery.Name, Is.EqualTo(ReleaseName));
                Assert.That(delivery.Date, Is.EqualTo(ReleaseDate));
                Assert.That(delivery.Features.Select(feature => feature.Name), Is.EqualTo(FeaturesTheReleaseNames));
                Assert.That(delivery.SourceKey, Is.Null);
                Assert.That(delivery.SourceReference, Is.Null);
                Assert.That(delivery.ConcurrencyToken, Is.EqualTo(versionAnOpenEditorHolds),
                    "a refusal changes nothing, so it must not expire the version an open browser is holding either.");
            }
        }

        [Test]
        public void A_Delivery_already_following_a_Release_cannot_be_pointed_at_a_second_one()
        {
            var delivery = ADeliveryFollowingARelease();
            var versionAnOpenEditorHolds = delivery.ConcurrencyToken;

            Assert.Throws<DeliverySourceBoundException>(() => delivery.BindToSource(ReleaseSourceKey, ASecondRelease));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(delivery.SelectionMode, Is.EqualTo(DeliverySelectionMode.SourceBound));
                Assert.That(delivery.SourceKey, Is.EqualTo(ReleaseSourceKey));
                Assert.That(delivery.SourceReference, Is.EqualTo(ReleaseId),
                    "half a re-point - the second Release recorded while the first is still what the Delivery says it follows - is the state a refresh pass cannot recover from.");
                Assert.That(delivery.Name, Is.EqualTo(ReleaseName));
                Assert.That(delivery.Date, Is.EqualTo(ReleaseDate));
                Assert.That(delivery.Features.Select(feature => feature.Name), Is.EqualTo(FeaturesTheReleaseNames));
                Assert.That(delivery.ConcurrencyToken, Is.EqualTo(versionAnOpenEditorHolds));
            }
        }

        /// <summary>
        /// A Delivery that says it follows a Release while naming none is the state a refresh pass can
        /// make no sense of: it goes looking for a Release with no name to look for and comes back
        /// saying it is gone. No route reaches this with a blank today, which is why the aggregate
        /// checks it rather than leaving it to whichever caller is written next.
        /// </summary>
        [TestCase(null, ReleaseId)]
        [TestCase("", ReleaseId)]
        [TestCase(ReleaseSourceKey, null)]
        [TestCase(ReleaseSourceKey, "")]
        public void A_Delivery_cannot_be_made_to_follow_a_Release_it_does_not_name(
            string? sourceKey, string? sourceReference)
        {
            var delivery = ADeliveryChosenByHand();

            Assert.Catch<ArgumentException>(() => delivery.BindToSource(sourceKey!, sourceReference!));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(delivery.SelectionMode, Is.EqualTo(DeliverySelectionMode.Manual));
                Assert.That(delivery.SourceKey, Is.Null);
                Assert.That(delivery.SourceReference, Is.Null);
            }
        }

        [TestCaseSource(nameof(EveryMoveOnAndOffARelease))]
        public void Moving_a_Delivery_on_or_off_a_Release_moves_the_version_an_open_editor_holds(
            Func<Delivery> aDelivery, Action<Delivery> move)
        {
            var delivery = aDelivery();
            var versionAnOpenEditorHolds = delivery.ConcurrencyToken;

            move(delivery);

            Assert.That(delivery.ConcurrencyToken, Is.Not.EqualTo(versionAnOpenEditorHolds));
        }

        private static IEnumerable<TestCaseData> EveryHandWriteToWhatTheReleaseOwns()
        {
            foreach (var handWrite in TheFiveHandWrites())
            {
                yield return new TestCaseData(handWrite.Apply).SetName(handWrite.Name);
            }
        }

        private static IEnumerable<TestCaseData> EveryHandWriteOnADeliveryThatFollowsNothing()
        {
            foreach (var handWrite in TheFiveHandWrites())
            {
                yield return new TestCaseData((Func<Delivery>)ADeliveryChosenByHand, handWrite.Apply, handWrite.TookHold)
                    .SetName($"{handWrite.Name} on a Delivery chosen by hand");
                yield return new TestCaseData((Func<Delivery>)ADeliveryChosenByRule, handWrite.Apply, handWrite.TookHold)
                    .SetName($"{handWrite.Name} on a Delivery chosen by rule");
            }
        }

        /// <summary>
        /// Each of the five carries the check that it landed, so the one table can be read twice:
        /// once for the Delivery that must refuse the write, once for the Delivery that must carry
        /// it out. A refusal that fired for every Delivery rather than only the bound one would
        /// satisfy the first reading and fail the second.
        ///
        /// The list is written out by hand and nothing checks it is complete, so a method added to
        /// Delivery that a bound one must refuse has to be added here in the same change. Left out, it
        /// is covered by nothing at all and reads as covered.
        /// </summary>
        private static IEnumerable<(string Name, Action<Delivery> Apply, Action<Delivery> TookHold)> TheFiveHandWrites()
        {
            yield return (
                "Rename",
                delivery => delivery.Rename(RenamedByHand),
                delivery => Assert.That(delivery.Name, Is.EqualTo(RenamedByHand)));

            yield return (
                "Reschedule",
                delivery => delivery.Reschedule(ReleaseDate.AddDays(30)),
                delivery => Assert.That(delivery.Date, Is.EqualTo(ReleaseDate.AddDays(30))));

            yield return (
                "ReplaceFeatures",
                delivery => delivery.ReplaceFeatures([new Feature { Id = 99, Name = FeatureAddedByHand }]),
                delivery => Assert.That(delivery.Features.Select(feature => feature.Name), Is.EqualTo(JustTheFeatureAddedByHand)));

            yield return (
                "SelectFeaturesByRule",
                delivery => delivery.SelectFeaturesByRule(ARuleChosenByHand),
                delivery => Assert.That(delivery.SelectionMode, Is.EqualTo(DeliverySelectionMode.RuleBased)));

            yield return (
                "SelectFeaturesByHand",
                delivery => delivery.SelectFeaturesByHand(),
                delivery => Assert.That(delivery.SelectionMode, Is.EqualTo(DeliverySelectionMode.Manual)));
        }

        /// <summary>
        /// Each move starts from the only Delivery it is available on, so neither is reached through
        /// the other. Binding a Delivery that had just been released would read as moving the version
        /// even if the bind moved nothing itself, because the release already had.
        /// </summary>
        private static IEnumerable<TestCaseData> EveryMoveOnAndOffARelease()
        {
            yield return new TestCaseData(
                    (Func<Delivery>)ADeliveryFollowingARelease,
                    (Action<Delivery>)(delivery => delivery.Unbind()))
                .SetName("Unbind");
            yield return new TestCaseData(
                    (Func<Delivery>)ADeliveryChosenByHand,
                    (Action<Delivery>)(delivery => delivery.BindToSource(ReleaseSourceKey, ReleaseId)))
                .SetName("BindToSource");
        }

        private static Delivery ADeliveryChosenByHand()
        {
            var delivery = new Delivery(ReleaseName, ReleaseDate, 1);
            delivery.ReplaceFeatures(FeaturesTheReleaseNames.Select(name => new Feature { Name = name }).ToList());

            return delivery;
        }

        private static Delivery ADeliveryChosenByRule()
        {
            var delivery = ADeliveryChosenByHand();
            delivery.SelectFeaturesByRule(ARuleChosenByHand);

            return delivery;
        }

        private static Delivery ADeliveryFollowingARelease()
        {
            var delivery = ADeliveryChosenByHand();
            delivery.BindToSource(ReleaseSourceKey, ReleaseId);

            return delivery;
        }
    }
}
