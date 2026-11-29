// The forecast input fingerprint moves from the Portfolio column to a Forecasting record keyed by unit id.
// Only a forecast run sets it: it gathers, saves its forecast, then sets the digest by compare-and-set against
// the value it read at gather. A change the digest cannot see (a refreshed Team) invalidates the record with a
// fresh token. The update queue runs one forecast per Portfolio at a time. The old column is written in the same
// transaction for the previous release.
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
  var readAtGather: int  // record value read at gather
  var saved: bool

  action init = all {
    digest' = 0, unseen' = 0, basisDigest' = 0, basisUnseen' = 0, record' = 0, column' = 0,
    gathered' = NONE, gatheredUnseen' = NONE, readAtGather' = NONE, saved' = false,
  }

  action keepRun = all { gathered' = gathered, gatheredUnseen' = gatheredUnseen, readAtGather' = readAtGather, saved' = saved }

  // A settings save or a Feature refresh changes what the digest sees; it never writes the fingerprint.
  action changeSeen = {
    nondet d = DIGESTS.oneOf()
    all { digest' = d, unseen' = unseen, basisDigest' = basisDigest, basisUnseen' = basisUnseen,
          record' = record, column' = column, keepRun }
  }

  // A Team refresh changes what the digest cannot see and invalidates the fingerprint with a fresh token.
  action invalidate = all {
    unseen < 3, unseen' = unseen + 1, record' = -(unseen + 2), column' = -(unseen + 2),
    digest' = digest, basisDigest' = basisDigest, basisUnseen' = basisUnseen, keepRun,
  }

  // ForecastService gathers; a record equal to the digest of the current inputs skips the run.
  action gather = all {
    gathered == NONE, record != digest,
    gathered' = digest, gatheredUnseen' = unseen, readAtGather' = record, saved' = false,
    digest' = digest, unseen' = unseen, basisDigest' = basisDigest, basisUnseen' = basisUnseen,
    record' = record, column' = column,
  }

  action save = all {
    gathered != NONE, not(saved), saved' = true,
    basisDigest' = gathered, basisUnseen' = gatheredUnseen,
    gathered' = gathered, gatheredUnseen' = gatheredUnseen, readAtGather' = readAtGather,
    digest' = digest, unseen' = unseen, record' = record, column' = column,
  }

  // ForecastInputFingerprintStore.TrySet: compare-and-set on the record, the column written alongside.
  action setFingerprint = all {
    saved,
    record' = if (record == readAtGather) gathered else record,
    column' = if (record == readAtGather) gathered else column,
    gathered' = NONE, gatheredUnseen' = NONE, readAtGather' = NONE, saved' = false,
    digest' = digest, unseen' = unseen, basisDigest' = basisDigest, basisUnseen' = basisUnseen,
  }

  action step = any { changeSeen, invalidate, gather, save, setFingerprint }

  // A skip is sound: a fingerprint equal to the current digest means the stored forecast was built from
  // the current inputs, seen and unseen.
  val SkipIsSound = (gathered == NONE and record == digest) implies (basisDigest == digest and basisUnseen == unseen)

  // The previous release reads the same fingerprint as this one.
  val ColumnMatchesRecord = column == record

  val All = SkipIsSound and ColumnMatchesRecord
}
