namespace Lighthouse.Backend.Tests.Acceptance.ApiKeys
{
    /// <summary>
    /// Anyone can send wrong keys without signing in, and a key in the old form that is not known yet costs a slow
    /// check. Those checks are limited for all callers together. Keys that need no slow check never meet the limit.
    /// </summary>
    [TestFixture]
    public class SlowKeyChecksAreLimitedTest
    {
        private static readonly string Used = OldKeyScenario.AnOldText(1);

        private static readonly string NeverUsed = OldKeyScenario.AnOldText(2);

        private static readonly string AlsoNeverUsed = OldKeyScenario.AnOldText(3);

        private static readonly TimeSpan PartOfTheMinute = TimeSpan.FromSeconds(45);

        private static readonly TimeSpan TheRestOfTheMinute = TimeSpan.FromSeconds(15);

        private SlowKeyCheckScenario scenario = null!;

        [TearDown]
        public void DisposeTheScenario() => scenario.Dispose();

        [Test]
        public async Task Beyond_the_limit_an_old_form_key_is_told_how_long_to_wait_and_costs_no_slow_check()
        {
            scenario = new SlowKeyCheckScenario(slowChecksPerMinute: 2);
            scenario.GivenAnOldKey("never used", NeverUsed);
            scenario.GivenAnOldKey("also never used", AlsoNeverUsed);
            Answer[] within = [await scenario.WhenSomeoneSignsInWith(AWrongKey(1)), await scenario.WhenSomeoneSignsInWith(AWrongKey(2))];
            scenario.GivenAnySlowCheckFails();
            scenario.WhenTimePasses(PartOfTheMinute);

            Answer[] beyond = [await scenario.WhenSomeoneSignsInWith(AWrongKey(3)), await scenario.WhenSomeoneSignsInWith(NeverUsed)];

            using (Assert.EnterMultipleScope())
            {
                Assert.That(within.Select(answer => (answer.SignedIn, answer.Wait)), Is.All.EqualTo((false, (TimeSpan?)null)), "WHAT: a wrong key within the limit was not simply refused. WHY: the limit counts requests, not the old keys a request is tried against. HOW: take once from the limit for each request that needs a slow check.");
                Assert.That(beyond.Select(answer => answer.ASlowCheckFailed), Is.All.False, "WHAT: a request beyond the limit ran a slow check. WHY: the limit exists to keep the server from being busy with them. HOW: take from the limit before the first slow check and stop when nothing is left.");
                Assert.That(beyond.Select(answer => (answer.SignedIn, answer.Wait)), Is.All.EqualTo((false, (TimeSpan?)TheRestOfTheMinute)), "WHAT: a request beyond the limit was not answered as too many attempts with the time left of the minute. WHY: a caller must tell a key to try again from a wrong one, and know when. HOW: answer with ApiKeyValidationResult.TooManyAttempts and the wait the limit gives.");
            }
        }

        [Test]
        public async Task An_old_key_that_was_told_to_wait_signs_in_once_the_wait_is_over()
        {
            scenario = new SlowKeyCheckScenario(slowChecksPerMinute: 1);
            scenario.GivenAnOldKey("never used", NeverUsed);
            await scenario.WhenSomeoneSignsInWith(AWrongKey(1));
            var toldToWait = await scenario.WhenSomeoneSignsInWith(NeverUsed);
            scenario.WhenTimePasses(toldToWait.Wait ?? TimeSpan.Zero);

            var afterwards = await scenario.WhenSomeoneSignsInWith(NeverUsed);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(toldToWait.Wait, Is.EqualTo(TimeSpan.FromSeconds(60)), "WHAT: a valid old key was not told to wait while the limit was used up. WHY: without that this scenario proves nothing. HOW: answer too many attempts to every request that needs a slow check beyond the limit.");
                Assert.That(afterwards.Owner, Is.EqualTo(SlowKeyCheckScenario.Alex), "WHAT: the key did not sign in after the announced wait. WHY: old keys stay valid, and the announced wait must be true. HOW: measure the window on the TimeProvider the application registers.");
            }
        }

        [Test]
        public async Task New_keys_and_used_old_keys_are_never_touched_by_a_used_up_limit()
        {
            scenario = new SlowKeyCheckScenario(slowChecksPerMinute: 1);
            var newKey = await scenario.GivenANewKey();
            scenario.GivenAnOldKey("used", Used);
            scenario.GivenAnOldKey("never used", NeverUsed);
            await scenario.WhenSomeoneSignsInWith(Used);
            var theLimit = await scenario.WhenSomeoneSignsInWith(NeverUsed);
            var wrongNewKey = newKey[..^1] + (newKey[^1] == 'A' ? 'B' : 'A');

            var asNew = await scenario.WhenSomeoneSignsInWith(newKey);
            var asUsed = await scenario.WhenSomeoneSignsInWith(Used);
            var asWrongNew = await scenario.WhenSomeoneSignsInWith(wrongNewKey);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(theLimit.Wait, Is.Not.Null, "WHAT: the limit was not used up. WHY: without that this scenario proves nothing. HOW: answer too many attempts beyond the limit.");
                Assert.That(asNew.Owner, Is.EqualTo(SlowKeyCheckScenario.Alex), "WHAT: a new key did not sign in while the limit was used up. WHY: anyone could then lock out every script by sending wrong keys. HOW: take from the limit only when a slow check is needed.");
                Assert.That(asUsed.Owner, Is.EqualTo(SlowKeyCheckScenario.Alex), "WHAT: a used old key did not sign in while the limit was used up. WHY: it is checked fast and needs no slow check. HOW: look for the fast hash before asking the limit.");
                Assert.That((asWrongNew.SignedIn, asWrongNew.Wait), Is.EqualTo((false, (TimeSpan?)null)), "WHAT: a wrong key in the new form was told there were too many attempts. WHY: it costs no slow check. HOW: ask the limit only for keys in the old form.");
            }
        }

        [Test]
        public async Task Wrong_old_form_keys_do_not_count_while_every_old_key_has_been_used()
        {
            scenario = new SlowKeyCheckScenario(slowChecksPerMinute: 2);
            scenario.GivenAnOldKey("used", Used);
            await scenario.WhenSomeoneSignsInWith(Used);
            Answer[] wrong = [await scenario.WhenSomeoneSignsInWith(AWrongKey(1)), await scenario.WhenSomeoneSignsInWith(AWrongKey(2))];
            scenario.GivenAnOldKey("restored from a backup", NeverUsed);

            var afterwards = await scenario.WhenSomeoneSignsInWith(NeverUsed);
            var onceTheLimitIsUsedUp = await scenario.WhenSomeoneSignsInWith(AWrongKey(3));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(wrong.Select(answer => (answer.SignedIn, answer.Wait)), Is.All.EqualTo((false, (TimeSpan?)null)), "WHAT: a wrong key was not simply refused although every old key has been used. WHY: no slow check is needed then. HOW: ask the limit only when a stored key lacks its fast hash.");
                Assert.That(afterwards.Owner, Is.EqualTo(SlowKeyCheckScenario.Alex), "WHAT: the unused key did not sign in. WHY: requests that cost no slow check must not use up the limit. HOW: take from the limit only just before a slow check.");
                Assert.That((onceTheLimitIsUsedUp.SignedIn, onceTheLimitIsUsedUp.Wait), Is.EqualTo((false, (TimeSpan?)null)), "WHAT: a wrong key was told there were too many attempts although every old key has been used again. WHY: it costs no slow check, however much of the limit is used. HOW: ask the limit only when a stored key lacks its fast hash.");
            }
        }

        private static string AWrongKey(byte number) => OldKeyScenario.AnOldText((byte)(100 + number));
    }
}
