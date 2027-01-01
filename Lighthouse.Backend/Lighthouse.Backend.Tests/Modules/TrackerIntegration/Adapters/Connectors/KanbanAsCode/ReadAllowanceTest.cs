using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>What a read may take in total, and what things cost that are more than their own bytes.</summary>
    [TestFixture]
    public class ReadAllowanceTest
    {
        [Test]
        public void EverythingIsCountedTogether_UpToExactlyTheLimit()
        {
            var allowance = new ReadAllowance(mostBytes: 1_000);
            allowance.Take(600);
            allowance.Take(400);

            Refusals.AssertTooLarge(1_000, () => allowance.Take(1));
        }

        [Test]
        public void ASizeThatNoMemoryCouldHold_IsRefusedLikeAnyOther()
        {
            var allowance = new ReadAllowance(mostBytes: 1_000);
            allowance.Take(1);

            Refusals.AssertTooLarge(1_000, () => allowance.Take(long.MaxValue));
        }

        [Test]
        public void OneThing_Takes200Bytes() => Refusals.AssertItTakesExactly(200, allowance => allowance.TakeOneThing());

        [Test]
        public void APath_TakesTwoBytesForEachCharacterAsWell() => Refusals.AssertItTakesExactly(2_200, allowance => allowance.TakeAPath(characters: 1_000));
    }
}
