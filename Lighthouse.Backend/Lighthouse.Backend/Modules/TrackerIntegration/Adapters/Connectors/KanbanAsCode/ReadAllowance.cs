namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>
    /// Counts what one read takes, and ends it when that is too much. Whoever builds something takes its size here first,
    /// because a small answer can announce a huge one.
    /// </summary>
    internal sealed class ReadAllowance(long mostBytes)
    {
        // A small object costs more memory than its own bytes: its ID, its place in a list and what .NET adds to each.
        private const int OneThing = 200;

        private long taken;

        public void Take(long bytes)
        {
            if (bytes > mostBytes - taken)
            {
                throw KanbanAsCodeReadException.TooLarge(mostBytes);
            }

            taken += bytes;
        }

        /// <summary>For an object, or for an entry in a folder each time it is walked over.</summary>
        public void TakeOneThing() => Take(OneThing);

        public void TakeAPath(int characters) => Take(OneThing + ((long)characters * sizeof(char)));
    }
}
