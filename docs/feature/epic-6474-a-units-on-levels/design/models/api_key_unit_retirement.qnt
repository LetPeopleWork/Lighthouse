// Two unit deletions (process 1 deletes unit 1, process 2 deletes unit 2) run RemoveUnitAssignmentsAsync
// concurrently, each in its own transaction: read the keys holding a row on its unit and their tokens,
// claim them (compare-and-set on ApiKey.ConcurrencyToken, which takes the row lock until commit),
// delete the rows of the claimed keys on its unit, re-count each claimed key's rows, retire a key on zero.
// A claim that finds the token changed rolls back and retries.
// Key K is restricted to units 1 and 2. Key L is created for unit 1 while the deletion of unit 1 runs,
// as ApiKeyService does it: one save creates the key, a second save adds its row.
// Read-committed visibility: a transaction sees committed rows plus its own pending deletes, and a DELETE
// statement removes the rows committed when it runs.
module api_key_unit_retirement {
  type Pc = Read | Claim | Remove | Count | Commit | Done
  type LPc = NotCreated | Created | Restricted | Retired

  val Procs = Set(1, 2)
  val MaxRetries = 3
  // false: step (3) deletes the unit's rows of the claimed keys only (the design); true: every row on the unit (refuted)
  pure val ScopeWideDelete = false

  var rows: Set[int]          // committed ApiKeyPermission rows of K, one per unit
  var keyExists: bool
  var token: int
  var lock: int               // 0 = free, else the process holding K's row lock
  var pc: int -> Pc
  var readToken: int -> int
  var retire: int -> bool
  var retries: int -> int
  var lRows: Set[int]         // committed rows of L
  var lPc: LPc
  var lSeen: bool             // process 1 found L with a row on unit 1 when it read, so it claimed L
  var lDel: bool              // process 1's DELETE removes L's row on unit 1

  action init = all {
    rows' = Set(1, 2), keyExists' = true, token' = 0, lock' = 0,
    pc' = Procs.mapBy(_ => Read), readToken' = Procs.mapBy(_ => 0),
    retire' = Procs.mapBy(_ => false), retries' = Procs.mapBy(_ => 0),
    lRows' = Set(), lPc' = NotCreated, lSeen' = false, lDel' = false,
  }

  action keepK = all { rows' = rows, keyExists' = keyExists, token' = token }
  action keepL = all { lRows' = lRows, lPc' = lPc, lSeen' = lSeen, lDel' = lDel }
  action keepProcs = all { lock' = lock, pc' = pc, readToken' = readToken, retire' = retire, retries' = retries }

  // ApiKeyService: the first save creates L with no row, the second save adds its row on unit 1
  action createL = all { lPc == NotCreated, lPc' = Created, lRows' = lRows, lSeen' = lSeen, lDel' = lDel, keepK, keepProcs }
  action addLRow = all { lPc == Created, lPc' = Restricted, lRows' = Set(1), lSeen' = lSeen, lDel' = lDel, keepK, keepProcs }

  action read(p: int): bool = all {
    pc.get(p) == Read,
    readToken' = readToken.set(p, token),
    pc' = pc.set(p, if (keyExists) Claim else Done),
    lSeen' = if (p == 1) lRows.contains(1) else lSeen,
    keepK, lock' = lock, retire' = retire, retries' = retries, lRows' = lRows, lPc' = lPc, lDel' = lDel,
  }

  action claimK(p: int): bool = all {
    pc.get(p) == Claim,
    lock == 0,
    if (token == readToken.get(p) and keyExists)
      all { lock' = p, pc' = pc.set(p, Remove), retries' = retries }
    else
      all { retries.get(p) < MaxRetries, lock' = lock, pc' = pc.set(p, Read), retries' = retries.set(p, retries.get(p) + 1) },
    keepK, readToken' = readToken, retire' = retire, keepL,
  }

  // step (3): delete this unit's rows of the claimed keys; L's row goes only if L was claimed,
  // unless the delete is scope-wide, which removes every row committed on the unit when it runs
  action removeRows(p: int): bool = all {
    pc.get(p) == Remove,
    pc' = pc.set(p, Count),
    lDel' = if (p == 1) (lSeen or (ScopeWideDelete and lRows.contains(1))) else lDel,
    keepK, lock' = lock, readToken' = readToken, retire' = retire, retries' = retries,
    lRows' = lRows, lPc' = lPc, lSeen' = lSeen,
  }

  action recount(p: int): bool = all {
    pc.get(p) == Count,
    retire' = retire.set(p, rows.exclude(Set(p)).size() == 0),
    pc' = pc.set(p, Commit),
    keepK, lock' = lock, readToken' = readToken, retries' = retries, keepL,
  }

  // commit; a claimed L held only its unit-1 row, so its re-count is zero and it is retired
  action commitTx(p: int): bool = all {
    pc.get(p) == Commit,
    rows' = if (retire.get(p)) Set() else rows.exclude(Set(p)),
    keyExists' = (keyExists and not(retire.get(p))),
    token' = token + 1,
    lock' = 0,
    pc' = pc.set(p, Done),
    readToken' = readToken, retire' = retire, retries' = retries,
    lRows' = if (p == 1 and lDel) lRows.exclude(Set(1)) else lRows,
    lPc' = if (p == 1 and lSeen) Retired else lPc,
    lSeen' = lSeen, lDel' = lDel,
  }

  action settled = all {
    Procs.forall(p => pc.get(p) == Done or (pc.get(p) == Claim and retries.get(p) >= MaxRetries)),
    lPc != Created,
    keepK, keepL, keepProcs,
  }

  action step = any {
    settled, createL, addLRow,
    nondet p = oneOf(Procs) any { read(p), claimK(p), removeRows(p), recount(p), commitTx(p) },
  }

  // A key that still exists is still restricted: it never has zero rows.
  val NoUnrestrictedKey = keyExists implies rows.size() > 0

  // A key created during a deletion, once its row is saved, keeps at least one row while it exists.
  val LateKeyStaysRestricted = lPc == Restricted implies lRows.size() > 0

  // When both deletions of K's two units have finished, K is deleted.
  val BothDoneRetiresKey = Procs.forall(p => pc.get(p) == Done) implies not(keyExists)
}
