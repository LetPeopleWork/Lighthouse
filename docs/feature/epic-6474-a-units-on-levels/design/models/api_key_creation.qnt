// One CreateApiKeyAsync call with a non-empty scope, run through the database's execution strategy.
// Each attempt: begin a transaction, save the key (the store assigns its id), save its permission rows,
// commit. A save or the commit can fail; the transaction then rolls back and the strategy may run the
// attempt again (Postgres retries transient failures; SQLite runs it once). Other readers see only
// committed rows. No foreign key from a permission row to its key is assumed, so a row saved for a key
// that never committed shows up as an orphan rather than as a refused save.
module api_key_creation {
  type Pc = Idle | Began | KeySaved | RowsSaved | Done | Failed

  // true: both saves run inside one transaction (the design); false: each save commits on its own (today)
  pure val Transactional = true
  // true: a failed attempt detaches the key and rows it added, so the next attempt starts clean (the design)
  pure val DetachOnFailure = true
  pure val MaxAttempts = 3

  var committedKeys: Set[int]   // ids of committed ApiKey rows
  var committedRows: Set[int]   // key ids that committed ApiKeyPermission rows point at
  var txKey: int                // key id saved in the open transaction, 0 if none
  var txRows: Set[int]          // key ids of rows saved in the open transaction
  var stale: Set[int]           // key ids of row entities a failed attempt left tracked as Added
  var nextId: int
  var attempts: int
  var pc: Pc

  action init = all {
    committedKeys' = Set(), committedRows' = Set(), txKey' = 0, txRows' = Set(),
    stale' = Set(), nextId' = 1, attempts' = 1, pc' = Idle,
  }

  action begin = all {
    pc == Idle, pc' = Began,
    committedKeys' = committedKeys, committedRows' = committedRows, txKey' = txKey, txRows' = txRows,
    stale' = stale, nextId' = nextId, attempts' = attempts,
  }

  // SaveChanges writes every tracked Added entity, so rows a failed attempt left tracked go out with the key
  action saveKey = all {
    pc == Began, pc' = KeySaved,
    nextId' = nextId + 1,
    if (Transactional)
      all { txKey' = nextId, txRows' = txRows.union(stale), committedKeys' = committedKeys, committedRows' = committedRows }
    else
      all { txKey' = nextId, txRows' = txRows, committedKeys' = committedKeys.union(Set(nextId)), committedRows' = committedRows.union(stale) },
    stale' = Set(), attempts' = attempts,
  }

  action saveRows = all {
    pc == KeySaved, pc' = RowsSaved,
    if (Transactional)
      all { txRows' = txRows.union(Set(txKey)), committedRows' = committedRows }
    else
      all { txRows' = txRows, committedRows' = committedRows.union(Set(txKey)) },
    committedKeys' = committedKeys, txKey' = txKey, stale' = stale, nextId' = nextId, attempts' = attempts,
  }

  action commit = all {
    pc == RowsSaved, pc' = Done,
    committedKeys' = if (Transactional) committedKeys.union(Set(txKey)) else committedKeys,
    committedRows' = if (Transactional) committedRows.union(txRows) else committedRows,
    txKey' = 0, txRows' = Set(), stale' = stale, nextId' = nextId, attempts' = attempts,
  }

  // a failure while saving the rows or committing: roll back, then retry or give up with the error
  action failAttempt = all {
    pc == KeySaved or pc == RowsSaved,
    txKey' = 0, txRows' = Set(),
    stale' = if (DetachOnFailure) Set() else Set(txKey),
    committedKeys' = committedKeys, committedRows' = committedRows, nextId' = nextId,
    if (attempts < MaxAttempts) all { pc' = Idle, attempts' = attempts + 1 }
    else all { pc' = Failed, attempts' = attempts },
  }

  action settled = all {
    pc == Done or pc == Failed,
    committedKeys' = committedKeys, committedRows' = committedRows, txKey' = txKey, txRows' = txRows,
    stale' = stale, nextId' = nextId, attempts' = attempts, pc' = pc,
  }

  action step = any { begin, saveKey, saveRows, commit, failAttempt, settled }

  // No reader ever sees a committed key without a permission row: it would read as the owner's full access.
  val NoKeyWithoutRows = committedKeys.forall(k => committedRows.contains(k))

  // Every committed permission row belongs to a committed key.
  val RowsBelongToKeys = committedRows.subseteq(committedKeys)

  // One call creates at most one key, however often the strategy retries.
  val AtMostOneKey = committedKeys.size() <= 1

  // A call that ends with the error leaves nothing behind.
  val FailedCreateLeavesNothing = pc == Failed implies (committedKeys == Set() and committedRows == Set())

  val Safe = NoKeyWithoutRows and RowsBelongToKeys and AtMostOneKey and FailedCreateLeavesNothing
}
