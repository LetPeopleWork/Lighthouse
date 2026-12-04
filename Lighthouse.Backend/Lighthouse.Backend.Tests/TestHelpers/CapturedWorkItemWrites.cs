namespace Lighthouse.Backend.Tests.TestHelpers
{
    /// <summary>
    /// Which work items a refresh handed to storage to be written, by reference id and in order.
    ///
    /// Comparing an issue's stored values before and after a cycle cannot tell "it was never written"
    /// from "it was rewritten with what it already said": for an issue that did not move on the tracker,
    /// every write on the refresh path re-applies the stored truth, so the comparison holds either way.
    /// The two are only distinguishable at the write path itself, which is why this records the calls
    /// rather than their effect (Epic #5687, AC-2.4).
    /// </summary>
    public sealed class CapturedWorkItemWrites
    {
        private readonly List<string> written = [];
        private readonly Lock gate = new();

        public void Record(string referenceId)
        {
            lock (gate)
            {
                written.Add(referenceId);
            }
        }

        /// <summary>
        /// Forgets the calls so far. Seeding writes through the same port, and every promise in this epic
        /// is about what ONE cycle wrote - a chained scenario runs more than one.
        /// </summary>
        public void Clear()
        {
            lock (gate)
            {
                written.Clear();
            }
        }

        public List<string> ReferenceIds
        {
            get
            {
                lock (gate)
                {
                    return [.. written];
                }
            }
        }
    }
}
