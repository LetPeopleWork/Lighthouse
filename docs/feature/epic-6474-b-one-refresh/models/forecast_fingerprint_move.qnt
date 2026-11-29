// The forecast input fingerprint moves from the Portfolio column to a Forecasting record keyed by unit id.
// Only a forecast run sets it: it gathers, saves its forecast, then sets the digest by compare-and-set against
// the value it read at gather. A change the digest cannot see (a refreshed Team) invalidates the record with a
// fresh token. The update queue runs one forecast per Portfolio at a time. The old column is written in the same
// transaction for the previous release. The install may be rolled back to the previous release, which reads and
// writes only the column, and upgraded again, when ForecastFingerprintSeeder takes the column into the record.
module forecast_fingerprint_move {
  pure val DIGESTS = Set(0, 1, 2)
  pure val NONE = -100

  var digest: int        // digest of the inputs the fingerprint sees (DefaultSizeGuess, Features)
  var unseen: int        // version of the inputs it cannot see (Team throughput), bumped on invalidation
  var basisDigest: int   // the stored forecast was computed from this digest ...
  var basisUnseen: int   // ... and this unseen version
  var record: int        // ForecastInputFingerprint record: a digest, or a negative invalidation token
  var column: int        // Portfolio.ForecastInputFingerprint column, dual-written
  var gathered: int      // digest the running forecast gathered, NONE when idle
  var gatheredUnseen: int
  var readAtGather: int  // fingerprint value read at gather
  var saved: bool
  var rolledBack: bool   // the previous release runs and knows only the column
  var rollbacks: int     // bounds the number of rollbacks explored

  // The fingerprint the running release reads.
  def current: int = if (rolledBack) column else record

  action init = all {
    digest' = 0, unseen' = 0, basisDigest' = 0, basisUnseen' = 0, record' = 0, column' = 0,
    gathered' = NONE, gatheredUnseen' = NONE, readAtGather' = NONE, saved' = false,
    rolledBack' = false, rollbacks' = 0,
  }

  action keepRun = all { gathered' = gathered, gatheredUnseen' = gatheredUnseen, readAtGather' = readAtGather, saved' = saved }
  action keepRelease = all { rolledBack' = rolledBack, rollbacks' = rollbacks }

  // A settings save or a Feature refresh changes what the digest sees; it never writes the fingerprint.
  action changeSeen = {
    nondet d = DIGESTS.oneOf()
    all { digest' = d, unseen' = unseen, basisDigest' = basisDigest, basisUnseen' = basisUnseen,
          record' = record, column' = column, keepRun, keepRelease }
  }

  // A Team refresh changes what the digest cannot see and invalidates the fingerprint with a fresh token;
  // the previous release writes only the column.
  action invalidate = all {
    unseen < 3, unseen' = unseen + 1,
    record' = if (rolledBack) record else -(unseen + 2), column' = -(unseen + 2),
    digest' = digest, basisDigest' = basisDigest, basisUnseen' = basisUnseen, keepRun, keepRelease,
  }

  // ForecastService gathers; a fingerprint equal to the digest of the current inputs skips the run.
  action gather = all {
    gathered == NONE, current != digest,
    gathered' = digest, gatheredUnseen' = unseen, readAtGather' = current, saved' = false,
    digest' = digest, unseen' = unseen, basisDigest' = basisDigest, basisUnseen' = basisUnseen,
    record' = record, column' = column, keepRelease,
  }

  action save = all {
    gathered != NONE, not(saved), saved' = true,
    basisDigest' = gathered, basisUnseen' = gatheredUnseen,
    gathered' = gathered, gatheredUnseen' = gatheredUnseen, readAtGather' = readAtGather,
    digest' = digest, unseen' = unseen, record' = record, column' = column, keepRelease,
  }

  // ForecastInputFingerprintStore.TrySet: compare-and-set on the record, the column written alongside.
  // In the previous release (oldReleaseSet): compare-and-set on the column only, the record untouched.
  action setFingerprint = all {
    saved,
    record' = if (not(rolledBack) and record == readAtGather) gathered else record,
    column' = if (current == readAtGather) gathered else column,
    gathered' = NONE, gatheredUnseen' = NONE, readAtGather' = NONE, saved' = false,
    digest' = digest, unseen' = unseen, basisDigest' = basisDigest, basisUnseen' = basisUnseen, keepRelease,
  }

  // The install goes back to the previous release between two forecast runs.
  action rollback = all {
    not(rolledBack), rollbacks < 2, gathered == NONE, rolledBack' = true, rollbacks' = rollbacks + 1,
    digest' = digest, unseen' = unseen, basisDigest' = basisDigest, basisUnseen' = basisUnseen,
    record' = record, column' = column, keepRun,
  }

  // Upgrade again: ForecastFingerprintSeeder takes the column into an existing record that differs
  // (as LeafCapacitySeeder.TakeTheColumnsOf does).
  action upgrade = all {
    rolledBack, gathered == NONE, rolledBack' = false, rollbacks' = rollbacks,
    record' = column, column' = column,
    digest' = digest, unseen' = unseen, basisDigest' = basisDigest, basisUnseen' = basisUnseen, keepRun,
  }

  action step = any { changeSeen, invalidate, gather, save, setFingerprint, rollback, upgrade }

  // A skip is sound: a fingerprint the running release reads that equals the current digest means the stored
  // forecast was built from the current inputs, seen and unseen.
  val SkipIsSound = (gathered == NONE and current == digest) implies (basisDigest == digest and basisUnseen == unseen)

  // While this release runs, including right after an upgrade, the previous release would read the same
  // fingerprint as this one.
  val ColumnMatchesRecord = not(rolledBack) implies column == record

  val All = SkipIsSound and ColumnMatchesRecord
}
