// The Teams, size and children of an item above the Teams, found through the items below it.
// Items sit on levels 2..4; level 2 is the level right above the Teams and only its items hold Team work.
// A parent link is kept only when the parent sits exactly one level up, as the tracker query admits it.
module upper_items_below {
  pure val ITEMS = 0.to(4)
  pure val NONE = -1
  pure val TEAMS = Set(1, 2)
  pure val RIGHT_ABOVE_THE_TEAMS = 2
  pure val TOP = 4

  var parentOf: int -> int
  var levelOf: int -> int
  var workOf: int -> Set[int]
  var sizeOf: int -> int
  var held: Set[int]

  // FeatureWorkReader.ChildrenOf
  pure def childrenOf(p: int -> int, x: int): Set[int] = ITEMS.filter(c => p.get(c) == x and c != x)

  // UpperItemOutlooks.BelowThe: frontier walk, one round per level, stops at the items right above the Teams
  pure def walkBelow(p: int -> int, l: int -> int, root: int): Set[int] = {
    pure val r1 = childrenOf(p, root)
    pure val f1 = r1.filter(c => l.get(c) > RIGHT_ABOVE_THE_TEAMS)
    pure val r2 = f1.fold(Set(), (acc, x) => acc.union(childrenOf(p, x)))
    pure val f2 = r2.filter(c => l.get(c) > RIGHT_ABOVE_THE_TEAMS)
    pure val r3 = f2.fold(Set(), (acc, x) => acc.union(childrenOf(p, x)))
    r1.union(r2).union(r3)
  }

  pure def rightAboveTheTeamsBelow(p: int -> int, l: int -> int, root: int): Set[int] =
    walkBelow(p, l, root).filter(d => l.get(d) == RIGHT_ABOVE_THE_TEAMS)

  // Reference encoding: d is below root when following parent links up reaches root
  pure def up(p: int -> int, x: int): int = if (x == NONE) NONE else p.get(x)
  pure def isBelow(p: int -> int, d: int, root: int): bool =
    d != root and (up(p, d) == root or up(p, up(p, d)) == root or up(p, up(p, up(p, d))) == root)
  pure def referenceTeams(p: int -> int, l: int -> int, w: int -> Set[int], root: int): Set[int] =
    ITEMS.filter(d => isBelow(p, d, root) and l.get(d) == RIGHT_ABOVE_THE_TEAMS)
         .fold(Set(), (acc, d) => acc.union(w.get(d)))
  pure def referenceSize(p: int -> int, l: int -> int, s: int -> int, root: int): int =
    ITEMS.filter(d => isBelow(p, d, root) and l.get(d) == RIGHT_ABOVE_THE_TEAMS)
         .fold(0, (acc, d) => acc + s.get(d))

  // The runtime answers under test
  def teamsOfItem(x: int): Set[int] =
    if (levelOf.get(x) == RIGHT_ABOVE_THE_TEAMS) workOf.get(x)
    else rightAboveTheTeamsBelow(parentOf, levelOf, x).fold(Set(), (acc, d) => acc.union(workOf.get(d)))
  def sizeOfItem(x: int): int =
    if (levelOf.get(x) == RIGHT_ABOVE_THE_TEAMS) sizeOf.get(x)
    else rightAboveTheTeamsBelow(parentOf, levelOf, x).fold(0, (acc, d) => acc + sizeOf.get(d))
  def hasNoChildrenYet(x: int): bool =
    if (levelOf.get(x) == RIGHT_ABOVE_THE_TEAMS) sizeOf.get(x) == 0
    else childrenOf(parentOf, x).size() == 0
  def teamsOfUnit: Set[int] = held.fold(Set(), (acc, x) => acc.union(teamsOfItem(x)))

  action init = {
    nondet l = ITEMS.setOfMaps(RIGHT_ABOVE_THE_TEAMS.to(TOP)).oneOf()
    nondet p = ITEMS.setOfMaps(ITEMS.union(Set(NONE))).oneOf()
    nondet w = ITEMS.setOfMaps(TEAMS.powerset()).oneOf()
    nondet s = ITEMS.setOfMaps(0.to(3)).oneOf()
    nondet h = ITEMS.powerset().oneOf()
    nondet unitLevel = (RIGHT_ABOVE_THE_TEAMS + 1).to(TOP).oneOf()
    all {
      levelOf' = l,
      parentOf' = ITEMS.mapBy(i => if (p.get(i) != NONE and l.get(p.get(i)) == l.get(i) + 1) p.get(i) else NONE),
      workOf' = ITEMS.mapBy(i => if (l.get(i) == RIGHT_ABOVE_THE_TEAMS) w.get(i) else Set()),
      sizeOf' = ITEMS.mapBy(i => if (l.get(i) == RIGHT_ABOVE_THE_TEAMS) s.get(i) else 0),
      held' = h.filter(i => l.get(i) == unitLevel),
    }
  }

  action step = all {
    parentOf' = parentOf, levelOf' = levelOf, workOf' = workOf, sizeOf' = sizeOf, held' = held,
  }

  // Law: an upper item's Teams are the Team work of the items right above the Teams below it
  val teamsThroughBelow = ITEMS.forall(x => levelOf.get(x) == RIGHT_ABOVE_THE_TEAMS or teamsOfItem(x) == referenceTeams(parentOf, levelOf, workOf, x))
  // Law: an upper item's size is the sum of the sizes of the items right above the Teams below it, each counted once
  val sizeThroughBelow = ITEMS.forall(x => levelOf.get(x) == RIGHT_ABOVE_THE_TEAMS or sizeOfItem(x) == referenceSize(parentOf, levelOf, sizeOf, x))
  // Law: an upper item with an item below it never says it has no children
  val childrenThroughBelow = ITEMS.forall(x => levelOf.get(x) == RIGHT_ABOVE_THE_TEAMS or (hasNoChildrenYet(x) iff ITEMS.forall(d => not(isBelow(parentOf, d, x)))))
  // Law: a unit's Teams are the union of its items' Teams
  val unitTeamsAreItemTeams = teamsOfUnit == held.fold(Set(), (acc, x) => acc.union(referenceTeams(parentOf, levelOf, workOf, x)))
}
