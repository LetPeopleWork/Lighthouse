using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>The two ways a read ends over what a server sent. Any other exception is a crash.</summary>
    internal static class Refusals
    {
        public static void AssertNotUnderstood(Action read) => Assert.That(read, Throws.TypeOf<KanbanAsCodeReadException>().With.Message.EqualTo(KanbanAsCodeReadException.NotUnderstood().Message));

        public static void AssertNotUnderstood(Func<Task> read) => Assert.That(read, Throws.TypeOf<KanbanAsCodeReadException>().With.Message.EqualTo(KanbanAsCodeReadException.NotUnderstood().Message));

        public static void AssertTooLarge(long mostBytes, Action read) => Assert.That(read, Throws.TypeOf<KanbanAsCodeReadException>().With.Message.EqualTo(KanbanAsCodeReadException.TooLarge(mostBytes).Message));

        /// <summary>The same read with exactly enough, and with one byte less.</summary>
        public static void AssertItTakesExactly(int bytes, Action<ReadAllowance> read)
        {
            using var _ = Assert.EnterMultipleScope();
            Assert.That(() => read(new ReadAllowance(bytes)), Throws.Nothing);
            AssertTooLarge(bytes - 1, () => read(new ReadAllowance(bytes - 1)));
        }
    }
}
