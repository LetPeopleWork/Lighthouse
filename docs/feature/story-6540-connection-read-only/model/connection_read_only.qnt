module connection_read_only {
  // One Jira connection. rows = stored predefined rows; cache = the reference the connector resolves now.
  type Row = { id: int, ref: str }
  type Served = { present: bool, id: int, ref: str }
  var rows: Set[Row]
  var cache: str
  var nextId: int
  var idsEverIssued: Set[int]
  var served: Served
  var created: bool
  var readWrote: bool

  pure def project(rs: Set[Row], c: str): Served =
    if (rs.size() == 0) { present: false, id: 0, ref: "" }
    else { val r = rs.fold({ id: 0, ref: "" }, (_, x) => x)
           { present: true, id: r.id, ref: c } }

  action init = all {
    rows' = Set(), cache' = "default", nextId' = 1, idsEverIssued' = Set(),
    served' = { present: false, id: 0, ref: "" }, created' = false, readWrote' = false,
  }

  // create or save: keyed on the predefined name, update in place, never duplicate
  action reconcile = all {
    rows' = if (rows.size() == 0) Set({ id: nextId, ref: cache }) else rows.map(r => { id: r.id, ref: cache }),
    nextId' = if (rows.size() == 0) nextId + 1 else nextId,
    idsEverIssued' = if (rows.size() == 0) idsEverIssued.union(Set(nextId)) else idsEverIssued,
    created' = true, cache' = cache, served' = served, readWrote' = readWrote,
  }

  // the first sync resolves the real field key; the stored row drifts until a save
  action sync = all {
    cache' = "resolved",
    rows' = rows, nextId' = nextId, idsEverIssued' = idsEverIssued, served' = served, created' = created, readWrote' = readWrote,
  }

  // the read touches no stored variable and serves the projection
  action readOne = all {
    served' = project(rows, cache), readWrote' = false,
    rows' = rows, cache' = cache, nextId' = nextId, idsEverIssued' = idsEverIssued, created' = created,
  }

  action step = any { reconcile, sync, readOne }

  val atMostOneRow = rows.size() <= 1
  val idStable = idsEverIssued.size() <= 1
  val noReadWrites = not(readWrote)
  val createdMeansRow = created implies rows.size() == 1
  val servedHasRowId = served.present implies idsEverIssued.contains(served.id)
}
