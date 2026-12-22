namespace Lighthouse.Backend.Tests.TestHelpers
{
    internal static class Eventually
    {
        // The condition is a plain bool on purpose: NUnit records a failed Assert even when the exception is
        // caught, so an Assert retried in a loop fails the test although it holds a moment later.
        public static async Task Holds(Func<bool> condition, string whatNeverHappened)
        {
            var deadline = DateTime.UtcNow.AddSeconds(10);
            while (!condition())
            {
                Assert.That(DateTime.UtcNow, Is.LessThan(deadline), whatNeverHappened);
                await Task.Delay(10, CancellationToken.None);
            }
        }
    }
}
