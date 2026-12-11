// One item, read by the queries of up to three units above the Teams. Which unit holds it?
//
// Atom -> runtime symbol (all designed, none built):
//   owner      -> the holder columns on Features (0 = null)
//   claims     -> rows of the join table FeaturePortfolio: every unit whose query returned the item
//   rows       -> how many Features rows exist for one key; the model assumes the insert is safe, as today
//   alive      -> units that exist (rows of the table Units)
//   returned   -> units whose query returns the item in the tracker right now
//   pc, sees.. -> one refresh of one unit: it reads, then later commits
//
// Not modelled: more than one item, time, the tracker being unreachable (a failed fetch commits nothing).
module item_ownership {
  val Units: Set[int] = Set(1, 2, 3)

  var owner: int
  var claims: Set[int]
  var rows: int
  var alive: Set[int]
  var returned: Set[int]
  var pc: int -> str                // "idle" | "read"
  var seesReturned: int -> bool     // what the refresh read from the tracker
  var seesOwner: int -> int         // what the refresh read from the database
  var seesRow: int -> bool
  // history, only for the invariants
  var taken: bool                   // the item went from one holder straight to another
  var foreignWrite: bool            // a unit wrote the item's data while another unit held it
  var lastHolder: int
  var handedOver: bool

  action init = all {
    owner' = 0,
    claims' = Set(),
    rows' = 0,
    alive' = Units,
    returned' = Set(1, 2),
    pc' = Units.mapBy(_ => "idle"),
    seesReturned' = Units.mapBy(_ => false),
    seesOwner' = Units.mapBy(_ => 0),
    seesRow' = Units.mapBy(_ => false),
    taken' = false,
    foreignWrite' = false,
    lastHolder' = 0,
    handedOver' = false,
  }

  // The refresh reads the tracker and the database. Nothing is locked.
  action beginRefresh(u: int): bool = all {
    alive.contains(u),
    pc.get(u) == "idle",
    pc' = pc.set(u, "read"),
    seesReturned' = seesReturned.set(u, returned.contains(u)),
    seesOwner' = seesOwner.set(u, owner),
    seesRow' = seesRow.set(u, rows > 0),
    owner' = owner, claims' = claims, rows' = rows, alive' = alive, returned' = returned,
    taken' = taken, foreignWrite' = foreignWrite, lastHolder' = lastHolder, handedOver' = handedOver,
  }

  // The refresh commits. Each database decision is judged on what the row holds NOW, not on what was read.
  action commitRefresh(u: int): bool = {
    val unitStillThere = alive.contains(u)                                  // MUTANT-ALIVE
    val claiming = seesReturned.get(u) and unitStillThere
    val unheld = owner == 0                                                 // MUTANT-CAS
    val newRows = if (claiming and rows == 0) 1 else rows                   // MUTANT-INSERT
    val takes = claiming and unheld
    val releases = not(seesReturned.get(u)) and owner == u                  // MUTANT-RELEASE
    val newOwner = if (takes) u else if (releases) 0 else owner
    val newClaims =
      if (claiming) claims.union(Set(u))
      else claims.exclude(Set(u))
    val writes = claiming and (newOwner == u)                               // MUTANT-WRITE
    all {
      pc.get(u) == "read",
      pc' = pc.set(u, "idle"),
      owner' = newOwner,
      claims' = newClaims,
      rows' = newRows,
      taken' = (taken or (owner != 0 and newOwner != owner and not(owner == u and newOwner == 0))),
      foreignWrite' = (foreignWrite or (writes and newOwner != u)),
      lastHolder' = if (newOwner != 0) newOwner else lastHolder,
      handedOver' = (handedOver or (newOwner != 0 and lastHolder != 0 and newOwner != lastHolder)),
      alive' = alive, returned' = returned,
      seesReturned' = seesReturned, seesOwner' = seesOwner, seesRow' = seesRow,
    }
  }

  // The unit is deleted: the database drops its claim by cascade and clears the holder by "set null".
  action deleteUnit(u: int): bool = all {
    alive.contains(u),
    alive' = alive.exclude(Set(u)),
    claims' = claims.exclude(Set(u)),
    owner' = if (owner == u) 0 else owner,
    rows' = rows, returned' = returned,
    pc' = pc, seesReturned' = seesReturned, seesOwner' = seesOwner, seesRow' = seesRow,
    taken' = taken, foreignWrite' = foreignWrite, lastHolder' = lastHolder, handedOver' = handedOver,
  }

  // Cleanup deletes the row once no unit claims it.
  action cleanUp: bool = all {
    rows > 0, claims == Set(), owner == 0,                                  // MUTANT-CLEANUP
    rows' = 0,
    owner' = owner, claims' = claims, alive' = alive, returned' = returned,
    pc' = pc, seesReturned' = seesReturned, seesOwner' = seesOwner, seesRow' = seesRow,
    taken' = taken, foreignWrite' = foreignWrite, lastHolder' = lastHolder, handedOver' = handedOver,
  }

  // Somebody edits a query or the tracker, so a unit's query starts or stops returning the item.
  action trackerChanges(u: int): bool = all {
    returned' = if (returned.contains(u)) returned.exclude(Set(u)) else returned.union(Set(u)),
    owner' = owner, claims' = claims, rows' = rows, alive' = alive,
    pc' = pc, seesReturned' = seesReturned, seesOwner' = seesOwner, seesRow' = seesRow,
    taken' = taken, foreignWrite' = foreignWrite, lastHolder' = lastHolder, handedOver' = handedOver,
  }

  action step = any {
    nondet u = Units.oneOf()
    beginRefresh(u),
    nondet u = Units.oneOf()
    commitRefresh(u),
    nondet u = Units.oneOf()
    deleteUnit(u),
    nondet u = Units.oneOf()
    trackerChanges(u),
    cleanUp,
  }

  // The unit that holds an item keeps it until its own refresh finds it gone, or the unit is deleted.
  val holderKeepsIt = not(taken)
  // Only the holder's refresh writes the item, so two units' settings never overwrite each other.
  val onlyTheHolderWrites = not(foreignWrite)
  // A holder exists, and its query returned the item at its last refresh.
  val holderIsALiveClaimant = owner == 0 or (alive.contains(owner) and claims.contains(owner))
  // One tracker item is one row.
  val oneRow = rows <= 1
  // A claimed item has a row, so an item another unit still reads is not deleted with its history.
  val claimedItemIsKept = claims == Set() or rows > 0

  val safe = and { holderKeepsIt, onlyTheHolderWrites, holderIsALiveClaimant, oneRow, claimedItemIsKept }

  // Witness, expected to FAIL: a hand-over from one unit to another does happen.
  val neverHandedOver = not(handedOver)
}
