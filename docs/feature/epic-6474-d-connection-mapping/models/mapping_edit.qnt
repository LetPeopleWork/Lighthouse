// One level of one connection's mapping, edited by a System Admin (add, remove or copy: each replaces the level's
// list) while a unit save resolves its ticked types against the same level. The admin edit takes the level row by
// compare-and-set before it reads which units tick a type it drops; the unit save confirms the level row still
// carries the version it resolved against before it writes its subset.
module mapping_edit {
  pure val TYPES = Set("Story", "Bug", "Spike")
  pure val UNITS = Set("u1", "u2")
  // The unit whose save races the admin edit; it ticks no Spike at first, so only its save can add one.
  pure val SAVER = "u2"

  var mapping: Set[str]
  var token: int
  var lock: str
  var subsets: str -> Set[str]
  var aPhase: str
  var aToken: int
  var aNext: Set[str]
  var aSeen: Set[str]
  var uPhase: str
  var uToken: int
  var uWanted: Set[str]

  action init = all {
    mapping' = TYPES,
    token' = 0,
    lock' = "none",
    subsets' = Map("u1" -> Set("Story", "Spike"), "u2" -> Set("Bug")),
    aPhase' = "idle", aToken' = 0, aNext' = Set(), aSeen' = Set(),
    uPhase' = "idle", uToken' = 0, uWanted' = Set(),
  }

  action adminKeeps = all { aPhase' = aPhase, aToken' = aToken, aNext' = aNext, aSeen' = aSeen }
  action unitKeeps = all { uPhase' = uPhase, uToken' = uToken, uWanted' = uWanted }

  // ConnectionMappingAdministration: the admin's screen shows a version and the list it wants instead.
  action adminReads = {
    nondet wantedList = TYPES.powerset().oneOf()
    all {
      aPhase == "idle",
      aPhase' = "read", aToken' = token, aNext' = wantedList, aSeen' = aSeen,
      mapping' = mapping, token' = token, lock' = lock, subsets' = subsets,
      unitKeeps,
    }
  }

  // IConnectionMappingStore.LoadForChange + compare-and-set on the level row: waits for the row, refuses a stale version.
  action adminTakesTheRow = all {
    aPhase == "read",
    lock == "none",
    if (token == aToken) all { lock' = "admin", aPhase' = "locked" } else all { lock' = lock, aPhase' = "refused" },
    aToken' = aToken, aNext' = aNext, aSeen' = aSeen,
    mapping' = mapping, token' = token, subsets' = subsets,
    unitKeeps,
  }

  // Units ticking a type the level loses are read only once the row is held.
  action adminReadsUnits = all {
    aPhase == "locked",
    aSeen' = UNITS.filter(u => subsets.get(u).exists(t => not(aNext.contains(t)))),
    aPhase' = "seen", aToken' = aToken, aNext' = aNext,
    mapping' = mapping, token' = token, lock' = lock, subsets' = subsets,
    unitKeeps,
  }

  // One transaction: the level list, its new version and the narrowed units.
  action adminCommits = all {
    aPhase == "seen",
    mapping' = aNext,
    token' = token + 1,
    subsets' = subsets.keys().mapBy(u => if (aSeen.contains(u)) subsets.get(u).intersect(aNext) else subsets.get(u)),
    lock' = "none",
    aPhase' = "done", aToken' = aToken, aNext' = aNext, aSeen' = aSeen,
    unitKeeps,
  }

  // UnitItemTypes resolves the ticked types against the level list it reads, with the version it carries.
  action unitReads = {
    nondet wanted = mapping.powerset().oneOf()
    all {
      uPhase == "idle",
      uPhase' = "read", uToken' = token, uWanted' = wanted,
      mapping' = mapping, token' = token, lock' = lock, subsets' = subsets,
      adminKeeps,
    }
  }

  // The unit save confirms the level row unchanged (a conditional no-op update that waits for the row) and writes.
  action unitCommits = all {
    uPhase == "read",
    lock == "none",
    if (token == uToken) all { subsets' = subsets.set(SAVER, uWanted), uPhase' = "done" }
    else all { subsets' = subsets, uPhase' = "refused" },
    uToken' = uToken, uWanted' = uWanted,
    mapping' = mapping, token' = token, lock' = lock,
    adminKeeps,
  }

  action finished = all {
    aPhase == "done" or aPhase == "refused",
    uPhase == "done" or uPhase == "refused",
    mapping' = mapping, token' = token, lock' = lock, subsets' = subsets,
    adminKeeps, unitKeeps,
  }

  action step = any { adminReads, adminTakesTheRow, adminReadsUnits, adminCommits, unitReads, unitCommits, finished }

  // No unit ticks a type its connection no longer maps to its level.
  val noUnmappedTick = UNITS.forall(u => subsets.get(u).subseteq(mapping))

}
