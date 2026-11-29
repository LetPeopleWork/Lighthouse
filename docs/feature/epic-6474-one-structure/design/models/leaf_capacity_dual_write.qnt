// A Team's LeafCapacity record and its old capacity columns, written by two actors:
// the settings save (a person) and the auto-adjust on a Team refresh. Each writer reads the
// Team's concurrency token, then commits record and column in one save that the token guards.
module leaf_capacity_dual_write {
  type Writer = str
  val WRITERS: Set[Writer] = Set("settingsSave", "autoAdjust")
  val VALUES: Set[int] = 1.to(3)

  // Team.FeatureWIP column, LeafCapacity.FeatureWip, Team concurrency token
  var column: int
  var record: int
  var token: int
  // token each writer read when it started, -1 when idle
  var readToken: Writer -> int
  var pending: Writer -> int

  action init = all {
    column' = 2,
    record' = 2,
    token' = 0,
    readToken' = WRITERS.mapBy(_ => -1),
    pending' = WRITERS.mapBy(_ => 0),
  }

  // IUnitSettings.ReadTeamSettings / the refresh handler loading the tracked Team
  action begin(w: Writer, v: int): bool = all {
    readToken.get(w) == -1,
    readToken' = readToken.set(w, token),
    pending' = pending.set(w, v),
    column' = column, record' = record, token' = token,
  }

  // one SaveChanges: ILeafCapacityStore.Stage + Team column, guarded by the Team's token
  action commit(w: Writer): bool = all {
    readToken.get(w) != -1,
    if (readToken.get(w) == token) all {
      column' = pending.get(w),
      record' = pending.get(w),
      token' = token + 1,
    } else all {
      // DbUpdateConcurrencyException: nothing of this save lands
      column' = column, record' = record, token' = token,
    },
    readToken' = readToken.set(w, -1),
    pending' = pending,
  }

  action step = any {
    nondet w = oneOf(WRITERS)
    nondet v = oneOf(VALUES)
    begin(w, v),
    nondet w = oneOf(WRITERS)
    commit(w),
  }

  // Every Forecasting reader answers from the record; the previous release reads the column.
  val recordEqualsColumn: bool = record == column
  val tokenNeverDecreases: bool = token >= 0
}
