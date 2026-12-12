// One counter numbers every new unit on every level (slice A2).
// Two writers insert units at the same time; a save may be refused after it took a number.
// The upgrade starts the counter above every number still named anywhere, also by a deleted unit's rows.
module unit_counter {
  type Writer = str
  val WRITERS: Set[Writer] = Set("w1", "w2")
  val LEVELS: Set[int] = Set(1, 2)

  // Before the upgrade: Team 1 and Portfolio 2 remain; Team 3 was deleted, but a role and a snapshot still name it.
  val UNITS_BEFORE: Set[(int, int)] = Set((1, 1), (2, 2))
  val NAMED_WITHOUT_KEY: Set[int] = Set(3)
  // SQLite forgets a deleted unit's number when EF rebuilds a table: the sequence only says 2.
  val SEQUENCE_BEFORE: int = 2

  def maxOf(s: Set[int]): int = s.fold(0, (a, b) => if (a > b) a else b)

  // UnitCounter start: highest of the old sequences, both tables and every table that names a unit without a key.
  val START: int = maxOf(Set(SEQUENCE_BEFORE).union(UNITS_BEFORE.map(u => u._2)).union(NAMED_WITHOUT_KEY)) // MUTANT-START

  var counter: int
  var units: Set[(int, int)]
  var taken: Writer -> int     // number taken in the writer's open transaction, 0 when none
  var reads: Writer -> int     // used only by the non-atomic mutant

  action init = all {
    counter' = START,
    units' = UNITS_BEFORE,
    taken' = WRITERS.mapBy(w => 0),
    reads' = WRITERS.mapBy(w => 0),
  }

  // UPDATE "UnitCounter" SET "Next" = "Next" + 1 RETURNING "Next", inside the insert's transaction.
  action take(w: Writer): bool = all {
    taken.get(w) == 0,
    counter' = counter + 1,                      // MUTANT-ATOMIC
    taken' = taken.set(w, counter + 1),       // MUTANT-ATOMIC
    units' = units,
    reads' = reads,
  }

  action save(w: Writer, level: int): bool = all {
    taken.get(w) != 0,
    units' = units.union(Set((level, taken.get(w)))),
    taken' = taken.set(w, 0),
    counter' = counter,
    reads' = reads,
  }

  // A refused save rolls the insert back; the number stays used, which leaves a gap.
  action refuse(w: Writer): bool = all {
    taken.get(w) != 0,
    taken' = taken.set(w, 0),
    units' = units,
    counter' = counter, // MUTANT-ROLLBACK
    reads' = reads,
  }

  // A writer reads the counter outside the update; only the non-atomic mutant uses what it read.
  action look(w: Writer): bool = all {
    reads' = reads.set(w, counter),
    counter' = counter,
    units' = units,
    taken' = taken,
  }

  action step = nondet w = WRITERS.oneOf()
    nondet level = LEVELS.oneOf()
    any { look(w), take(w), save(w, level), refuse(w) }

  val newUnits: Set[(int, int)] = units.exclude(UNITS_BEFORE)

  // No two units share a number, whatever their levels.
  val distinctNumbers: bool = units.forall(a => units.forall(b => a._2 == b._2 implies a == b))

  // A new unit never takes a number a deleted unit's rows still name.
  val freshNumbers: bool = newUnits.forall(u => not(NAMED_WITHOUT_KEY.contains(u._2)))

  // A refused save does not give its number back: the counter stays at or above every number taken or used.
  val counterAbove: bool = units.forall(u => u._2 <= counter) and WRITERS.forall(w => taken.get(w) <= counter)

  val safe: bool = distinctNumbers and freshNumbers and counterAbove
}
