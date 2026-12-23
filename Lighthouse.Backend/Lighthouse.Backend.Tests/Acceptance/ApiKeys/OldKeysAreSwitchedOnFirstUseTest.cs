using System.Text.Json;
using Lighthouse.Backend.Modules.Access.Domain;

namespace Lighthouse.Backend.Tests.Acceptance.ApiKeys
{
    /// <summary>
    /// A key from before keys had an ID keeps working. Its first successful use pays for the slow check once and stores
    /// the fast hash, so from then on the key is checked fast.
    /// </summary>
    [TestFixture]
    public class OldKeysAreSwitchedOnFirstUseTest
    {
        private const string Alex = "oidc|alex-chen";

        private const string Sam = "oidc|sam-weber";

        private const int TheUnitTheReportReads = 42;

        private static readonly string Report = OldKeyScenario.AnOldText(1);

        private static readonly string NeverUsed = OldKeyScenario.AnOldText(2);

        private static readonly string Wrong = OldKeyScenario.AnOldText(3);

        private static readonly string StartsLikeANewOne = OldKeyScenario.AnOldTextThatStartsLikeANewOne();

        private static readonly string TheOneRefusal = JsonSerializer.Serialize(new ApiKeyValidationResult { IsValid = false });

        private AnotherRequestInBetween anotherRequest = null!;

        private OldKeyScenario scenario = null!;

        [SetUp]
        public void StartWithTwoPeople()
        {
            anotherRequest = new AnotherRequestInBetween();
            scenario = new OldKeyScenario(anotherRequest);
            scenario.GivenAPerson(Alex);
            scenario.GivenAPerson(Sam);
        }

        [TearDown]
        public void DisposeTheScenario() => scenario.Dispose();

        [Test]
        public async Task An_old_key_signs_in_the_same_way_again_without_a_slow_check()
        {
            scenario.GivenAnOldKey("never used", NeverUsed, Alex);
            scenario.GivenAnOldKey("report", Report, Alex, onlyReadsUnit: TheUnitTheReportReads);
            scenario.GivenAnOldKey("nightly build", StartsLikeANewOne, Sam);
            SignIn[] first = [await scenario.WhenSomeoneSignsInWith(Report), await scenario.WhenSomeoneSignsInWith(StartsLikeANewOne)];
            scenario.GivenNoSaltCanBeReadAnyMore();

            SignIn[] second = [await scenario.WhenSomeoneSignsInWith(Report), await scenario.WhenSomeoneSignsInWith(StartsLikeANewOne)];

            using (Assert.EnterMultipleScope())
            {
                Assert.That(first.Select(answer => answer.Owner), Is.EqualTo(new[] { Alex, Sam }), "WHAT: the first use of an old key did not sign in its owner. WHY: old keys stay valid. HOW: check a key without a fast hash the slow way.");
                Assert.That(first[0].Limits, Does.Contain($"\"ScopeId\":{TheUnitTheReportReads}"), "WHAT: the limited key lost its limit. WHY: without it the key would reach everything its owner reaches. HOW: leave the limits of a key alone when it is used.");
                Assert.That(second.Select(answer => answer.ASlowCheckFailed), Is.All.False, "WHAT: the second use of an old key ran a slow check. WHY: a key pays for that once, whatever other old keys are stored. HOW: store the fast hash on the first successful use, and look for a key with that hash before any slow check.");
                Assert.That(second.Select(answer => (answer.WholeAnswer, answer.Limits)), Is.EqualTo(first.Select(answer => (answer.WholeAnswer, answer.Limits))), "WHAT: the second use of an old key was not answered like the first. WHY: nobody may notice that a key is now checked fast. HOW: answer the same key, with the same owner and limits.");
                Assert.That(second.Select(answer => answer.StoredKeysRead), Is.All.EqualTo(2), "WHAT: the second use did not read exactly its own key and the one key never used. WHY: the cost must not grow with the keys that are already checked fast. HOW: ask the database in one query for the key with this fast hash and the keys without one.");
            }
        }

        [Test]
        public async Task The_first_use_only_adds_the_fast_hash_so_an_earlier_version_can_still_check_the_key()
        {
            scenario.GivenAnOldKey("nightly build", StartsLikeANewOne, Alex);
            var before = scenario.StoredKeys().Single();

            var written = await scenario.WhatIsWrittenDuring(() => scenario.WhenSomeoneSignsInWith(StartsLikeANewOne));

            var after = scenario.StoredKeys().Single();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(after.KeyDigest, Is.EqualTo(OldKeyScenario.FastHashOf(StartsLikeANewOne)), "WHAT: the first use did not store the fast hash of the whole key. WHY: without it every use pays for the slow check. HOW: store the SHA-256 of the key once the slow check has passed.");
                Assert.That((after.KeyHash, after.Salt), Is.EqualTo((before.KeyHash, before.Salt)), "WHAT: the slow hash or its salt changed. WHY: an earlier version checks a key by these two only. HOW: leave both as they are when the fast hash is added.");
                Assert.That(after.PublicId, Is.Null, "WHAT: an old key was given an ID. WHY: it names none, and the list would show a start that is not an ID. HOW: add only the fast hash.");
                Assert.That(after.ConcurrencyToken, Is.EqualTo(before.ConcurrencyToken), "WHAT: using the key changed its concurrency token. WHY: another request with the same key at that moment would then fail. HOW: save the use of a key without a new token.");
                Assert.That(written.StatementsThatWrote, Has.Count.EqualTo(1), "WHAT: the first use did not write exactly once. WHY: the fast hash and the time of use belong together. HOW: save them in one step.");
            }
        }

        [Test]
        public async Task Two_first_uses_at_the_same_moment_are_both_signed_in()
        {
            scenario.GivenAnOldKey("report", Report, Alex);
            SignIn? inBetween = null;
            anotherRequest.RunsAfterTheNextReadOfTheKeys(async () => inBetween = await scenario.WhenSomeoneSignsInWith(Report));

            var answer = await scenario.WhenSomeoneSignsInWith(Report);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(anotherRequest.HasRun, Is.True, "WHAT: the two requests did not overlap. WHY: then this scenario proves nothing. HOW: run the second request once the first has read the stored keys.");
                Assert.That(inBetween?.Owner, Is.EqualTo(Alex), "WHAT: the request that finished first was refused. WHY: its key is valid. HOW: check a key without a fast hash the slow way.");
                Assert.That(answer.Owner, Is.EqualTo(Alex), "WHAT: the request that finished last was refused. WHY: its key is valid, and another request had only just added the fast hash. HOW: read the key with this fast hash and the keys without one in one query.");
                Assert.That(scenario.StoredKeys().Select(key => key.KeyDigest), Is.EqualTo(new[] { OldKeyScenario.FastHashOf(Report) }), "WHAT: the key is not stored once with its fast hash. WHY: it must be checked fast from now on. HOW: let both requests store the same fast hash on the same key.");
            }
        }

        [Test]
        public async Task A_wrong_key_is_refused_and_changes_nothing_that_is_stored()
        {
            scenario.GivenAnOldKey("report", Report, Alex);
            var before = JsonSerializer.Serialize(scenario.StoredKeys());

            var answer = await scenario.WhenSomeoneSignsInWith(Wrong);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer.WholeAnswer, Is.EqualTo(TheOneRefusal), "WHAT: a wrong key was not given the one plain refusal. WHY: a refusal must not tell why. HOW: give the same empty refusal for every wrong key.");
                Assert.That(JsonSerializer.Serialize(scenario.StoredKeys()), Is.EqualTo(before), "WHAT: a wrong key changed what is stored. WHY: a fast hash stored for a wrong key would let it in from then on. HOW: store the fast hash only once the slow check has passed.");
            }
        }

        [Test]
        public async Task A_wrong_key_is_refused_without_a_slow_check_once_every_old_key_has_been_used()
        {
            scenario.GivenAnOldKey("report", Report, Alex);
            await scenario.WhenSomeoneSignsInWith(Report);
            scenario.GivenNoSaltCanBeReadAnyMore();

            var answer = await scenario.WhenSomeoneSignsInWith(Wrong);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer.ASlowCheckFailed, Is.False, "WHAT: a wrong key ran a slow check on a key that has a fast hash. WHY: anyone can send wrong keys, and each slow check keeps the server busy. HOW: run the slow check only on keys without a fast hash.");
                Assert.That(answer.WholeAnswer, Is.EqualTo(TheOneRefusal), "WHAT: a wrong key was not given the one plain refusal. WHY: a refusal must not tell why. HOW: give the same empty refusal for every wrong key.");
            }
        }
    }
}
