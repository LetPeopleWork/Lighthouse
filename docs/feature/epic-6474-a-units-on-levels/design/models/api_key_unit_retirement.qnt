// Two unit deletions remove their own row of one API key K concurrently.
// K is restricted to two units; each deletion runs RemoveUnitAssignmentsAsync in its own
// transaction: read K's token, claim K (compare-and-set on its token, which takes the row lock
// until commit), delete its own row, re-count K's committed rows minus its own pending delete,
// and retire K on zero. A claim that finds the token changed rolls back and retries.
// Read-committed visibility: a transaction sees committed rows plus its own pending delete.
module api_key_unit_retirement {
  type Pc = Read | Claim | Remove | Count | Commit | Done

  val Procs = Set(1, 2)
  val MaxRetries = 3

  var rows: Set[int]          // committed ApiKeyPermission rows of K, one per unit (1, 2)
  var keyExists: bool         // ApiKey row K
  var token: int              // ApiKey.ConcurrencyToken, bumped by every committed claim
  var lock: int               // 0 = free, else the process holding K's row lock
  var pc: int -> Pc
  var readToken: int -> int
  var retire: int -> bool
  var retries: int -> int

  action init = all {
    rows' = Set(1, 2),
    keyExists' = true,
    token' = 0,
    lock' = 0,
    pc' = Procs.mapBy(_ => Read),
    readToken' = Procs.mapBy(_ => 0),
    retire' = Procs.mapBy(_ => false),
    retries' = Procs.mapBy(_ => 0),
  }

  action unchangedShared = all { rows' = rows, keyExists' = keyExists, token' = token }

  action read(p: int): bool = all {
    pc.get(p) == Read,
    readToken' = readToken.set(p, token),
    pc' = pc.set(p, if (keyExists) Claim else Done),
    unchangedShared, lock' = lock, retire' = retire, retries' = retries,
  }

  // claimK: UPDATE ApiKeys SET token = new WHERE Id = K AND token = read; blocks while another holds the lock
  action claimK(p: int): bool = all {
    pc.get(p) == Claim,
    lock == 0,
    if (token == readToken.get(p) and keyExists)
      all { lock' = p, pc' = pc.set(p, Remove), retries' = retries }
    else
      all { retries.get(p) < MaxRetries, lock' = lock, pc' = pc.set(p, Read), retries' = retries.set(p, retries.get(p) + 1) },
    unchangedShared, readToken' = readToken, retire' = retire,
  }

  action removeOwnRow(p: int): bool = all {
    pc.get(p) == Remove,
    pc' = pc.set(p, Count),
    unchangedShared, lock' = lock, readToken' = readToken, retire' = retire, retries' = retries,
  }

  // recount: committed rows minus this transaction's own pending delete
  action recount(p: int): bool = all {
    pc.get(p) == Count,
    retire' = retire.set(p, rows.exclude(Set(p)).size() == 0),
    pc' = pc.set(p, Commit),
    unchangedShared, lock' = lock, readToken' = readToken, retries' = retries,
  }

  action commitTx(p: int): bool = all {
    pc.get(p) == Commit,
    rows' = if (retire.get(p)) Set() else rows.exclude(Set(p)),
    keyExists' = (keyExists and not(retire.get(p))),
    token' = token + 1,
    lock' = 0,
    pc' = pc.set(p, Done),
    readToken' = readToken, retire' = retire, retries' = retries,
  }

  // Once no transaction can move (both finished, or one out of retries), the state stays as it is.
  action settled = all {
    Procs.forall(p => pc.get(p) == Done or (pc.get(p) == Claim and retries.get(p) >= MaxRetries)),
    unchangedShared, lock' = lock, pc' = pc, readToken' = readToken, retire' = retire, retries' = retries,
  }

  action step = any {
    settled,
    nondet p = oneOf(Procs) any { read(p), claimK(p), removeOwnRow(p), recount(p), commitTx(p) },
  }

  // A key that still exists is still restricted: it never has zero rows.
  val NoUnrestrictedKey = keyExists implies rows.size() > 0

  // When both deletions finished, K is gone (both of its units were deleted).
  val BothDoneRetiresKey = Procs.forall(p => pc.get(p) == Done) implies not(keyExists)
}
