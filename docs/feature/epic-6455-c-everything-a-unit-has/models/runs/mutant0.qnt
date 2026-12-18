// Feature C: two policies over units keyed by (place, number), place counted from the leaf (1 = Teams).
// 1. Free tier by position: without Premium, place 2 keeps one free unit, every unit above place 2 is frozen
//    (readable and deletable, never changed or refreshed); no level can be added; only the empty top level is removable.
// 2. Role reach: a role on one unit gives nothing on any other unit, below or above.
module unit_reach_and_freeze {
  pure val MUTANT = 0   // 0 = design; 1 = freeze counts all upper units with the place-2 limit; 2 = role reaches the units below

  type Unit = { place: int, num: int }

  val NUMS = Set(1, 2, 3)
  val PLACES = Set(1, 2, 3, 4)
  val USERS = Set("a", "b")

  var levels: int                       // highest place; leaf is 1
  var units: Set[Unit]
  var premium: bool
  var grants: Set[(str, Unit)]          // unit-scoped Admin roles
  var lastRefreshed: Set[Unit]
  var lastEdited: Set[Unit]

  pure def onPlace(us: Set[Unit], p: int): Set[Unit] = us.filter(u => u.place == p)

  def mayChange(u: Unit): bool =
    if (premium) true
    else if (u.place == 1) units.onPlace(1).size() <= 3
    else if (MUTANT == 1) units.filter(x => x.place > 1).size() <= 1
    else if (u.place == 2) units.onPlace(2).size() <= 1
    else false

  def reaches(user: str, target: Unit): bool =
    grants.exists(g => g._1 == user and (g._2 == target or (MUTANT == 2 and g._2.place == target.place + 1)))

  action init = all {
    levels' = 2, units' = Set(), premium' = true, grants' = Set(), lastRefreshed' = Set(), lastEdited' = Set(),
  }

  action keep = all { grants' = grants, lastRefreshed' = Set(), lastEdited' = Set() }

  action addUnit = nondet p = PLACES.oneOf() nondet n = NUMS.oneOf() all {
    p <= levels, not(units.exists(u => u.num == n)), premium or p <= 2,
    units' = units.union(Set({ place: p, num: n })), levels' = levels, premium' = premium, keep,
  }
  action addLevel = all { premium, levels < 4, levels' = levels + 1, units' = units, premium' = premium, keep }
  action removeTopLevel = all {
    levels > 2, units.onPlace(levels).size() == 0,
    levels' = levels - 1, units' = units, premium' = premium, keep,
  }
  action deleteUnit = nondet u = units.oneOf() all {
    units' = units.exclude(Set(u)), grants' = grants.filter(g => g._2 != u),
    levels' = levels, premium' = premium, lastRefreshed' = Set(), lastEdited' = Set(),
  }
  action lapse = all { premium' = not(premium), levels' = levels, units' = units, keep }
  action refresh = nondet u = units.oneOf() all {
    mayChange(u), lastRefreshed' = Set(u), lastEdited' = Set(),
    levels' = levels, units' = units, premium' = premium, grants' = grants,
  }
  action edit = nondet u = units.oneOf() all {
    mayChange(u), lastEdited' = Set(u), lastRefreshed' = Set(),
    levels' = levels, units' = units, premium' = premium, grants' = grants,
  }
  action grant = nondet u = units.oneOf() nondet who = USERS.oneOf() all {
    grants' = grants.union(Set((who, u))),
    levels' = levels, units' = units, premium' = premium, lastRefreshed' = Set(), lastEdited' = Set(),
  }

  action step = any { addUnit, addLevel, removeTopLevel, deleteUnit, lapse, refresh, edit, grant }

  // Without Premium nothing above place 2 is refreshed or changed.
  val noFrozenWrite = premium or (lastRefreshed.union(lastEdited)).forall(u => u.place <= 2)
  // Without Premium the single place-2 unit still refreshes when it is alone on its level.
  val placeTwoKeepsItsFreeUnit = premium or units.onPlace(2).size() != 1 or units.onPlace(2).forall(u => mayChange(u))
  // A level above the top never holds a unit, so removing the top level never orphans one.
  val noUnitAboveTop = units.forall(u => u.place <= levels)
  // A role on one unit reaches no other unit.
  val roleReachesOnlyItsUnit = USERS.forall(who => units.forall(t => reaches(who, t) implies grants.contains((who, t))))
}
