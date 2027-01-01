namespace Lighthouse.Backend.Models
{
    /// <summary>What one update did: how it fetched, how many records it saw, how many it downloaded (Epic #5687).</summary>
    public sealed record SyncOutcome(SyncMode Mode, int RecordsScanned, int RecordsFetched)
    {
        /// <summary>Why this update fetched the way it did, or null when there is nothing to name. An <c>init</c> member rather than a fourth positional parameter, so every existing construction site keeps reading as what it always was.</summary>
        public string? Reason { get; init; }

        /// <summary>
        /// How many of the records this update read carried links naming more than one issue to hang them
        /// under and could not be placed under any of them, so no parent was taken from those links. An
        /// <c>init</c> member for the same reason <see cref="Reason"/> is one.
        ///
        /// A cheap update only reads the records that moved, so its count is how many of THOSE nobody
        /// could place - not how many the whole query holds. An untidy record that sat still is silent
        /// until the next whole-query update reads it again.
        ///
        /// A portfolio update counts only its own records: the separate sweep over the records it hangs
        /// those under stays outside this outcome altogether, so an untidy one found there is named in
        /// the log and never counted here.
        /// </summary>
        public int RecordsWhoseLinksNamedMoreThanOneParent { get; init; }

        /// <summary>
        /// How many of the records this update read carried links naming more than one issue and were
        /// placed under one of them all the same. Counted apart from the ones it could not place, because
        /// each is a decision taken on the administrator's behalf, and they have to be able to see that one
        /// was taken.
        /// </summary>
        public int RecordsPlacedFromLinksNamingMoreThanOneParent { get; init; }

        /// <summary>
        /// What a whole-query update found wrong with how a setting is configured, at most one of each kind
        /// for each setting however many records showed it, and one finding for all the cards it could not read.
        /// A cheap update reads only the records that moved, which says nothing about the rest, so it never carries any.
        /// </summary>
        public IReadOnlyList<RefreshFinding> Findings { get; init; } = [];

        /// <summary>The one reason worth naming today: the operator changed something the query asks the tracker for.</summary>
        public const string ConfigurationChanged = "configuration-changed";

        /// <summary>Nothing was synced - what an updater falls back on when the fetch never reported.</summary>
        public static SyncOutcome None { get; } = FullSync(0);

        /// <summary>
        /// A unit that reads no item types is not refreshed and keeps what it holds: a query narrowed by no item type
        /// finds nothing, and a refresh would then remove everything the unit held.
        /// </summary>
        public static SyncOutcome KeptBecauseItNeedsItemTypes { get; } = new(SyncMode.Delta, 0, 0) { Reason = "needs item types" };

        /// <summary>A full sync downloads the payload of every record it scanned, so the two counts match.</summary>
        public static SyncOutcome FullSync(int recordCount) => new(SyncMode.Full, recordCount, recordCount);

        /// <summary>A cheap sync still enumerates the whole query - that is what keeps deletion working - and downloads only the records that moved, so the two counts diverge.</summary>
        public static SyncOutcome DeltaSync(int recordsScanned, int recordsFetched) => new(SyncMode.Delta, recordsScanned, recordsFetched);
    }
}
