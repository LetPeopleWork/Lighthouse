// The level-defaults seeder runs at every start and after every database restore, not once.
// Claim: it fills a connection only while that connection holds no level-defaults row, and then writes a row for
// every level held at that moment; a level added afterwards (a new id, or a removed id given again) starts empty
// until an admin sets it, whatever number of restarts follows.
// Atoms: seed ~ LevelDefaultsSeeder.Seed, rows ~ ConnectionLevelDefaults (-1 = no row, 0 = row with no value),
// kind ~ the kind-keyed default columns of WorkTrackingSystemConnection, held ~ OrganisationStructure.Levels,
// addLevelOnTop / removeTop ~ OrganisationStructure.AddLevelOnTop / RemoveLevelAbove (ids: highest held + 1),
// adminSet ~ ILevelDefaultsAdministration.Set.
module level_defaults_seeding {
  val Connections = Set(1, 2)
  val MaxLevels = 4
  val Vals = Set(0, 1, 2)

  var held: Set[int]
  var rows: int -> (int -> int)
  var kind: int -> int
  var later: Set[int]
  var touched: Set[(int, int)]
  var seededOnce: bool

  pure def top(h: Set[int]): int = h.fold(0, (m, l) => if (l > m) l else m)
  def noRowYet(c: int): bool = 1.to(MaxLevels).forall(l => rows.get(c).get(l) == -1)

  action init = {
    nondet k = Connections.setOfMaps(Vals).oneOf()
    nondet h = Set(Set(1), Set(1, 2), Set(1, 2, 3)).oneOf()
    all {
      held' = h,
      rows' = Connections.mapBy(c => 1.to(MaxLevels).mapBy(l => -1)),
      kind' = k,
      later' = Set(),
      touched' = Set(),
      seededOnce' = false,
    }
  }

  // Every start: a connection without any row gets one row per held level, holding today's kind default.
  action seed = all {
    rows' = Connections.mapBy(c =>
      if (noRowYet(c)) 1.to(MaxLevels).mapBy(l => if (held.contains(l)) kind.get(c) else -1)
      else rows.get(c)),
    seededOnce' = true,
    held' = held, kind' = kind, later' = later, touched' = touched,
  }

  action addLevelOnTop = all {
    held.size() < MaxLevels,
    val id = top(held) + 1
    all {
      held' = held.union(Set(id)),
      later' = if (seededOnce) later.union(Set(id)) else later,
      rows' = rows, kind' = kind, touched' = touched, seededOnce' = seededOnce,
    }
  }

  // Removing the top level removes its rows on every connection in the same save.
  action removeTop = all {
    held.size() > 1,
    val t = top(held)
    all {
      held' = held.exclude(Set(t)),
      rows' = Connections.mapBy(c => rows.get(c).set(t, -1)),
      later' = later.exclude(Set(t)),
      touched' = touched.filter(p => p._2 != t),
      kind' = kind, seededOnce' = seededOnce,
    }
  }

  action adminSet = {
    nondet c = Connections.oneOf()
    nondet l = 1.to(MaxLevels).oneOf()
    nondet v = Vals.oneOf()
    all {
      seededOnce, held.contains(l),
      rows' = rows.set(c, rows.get(c).set(l, v)),
      touched' = touched.union(Set((c, l))),
      held' = held, kind' = kind, later' = later, seededOnce' = seededOnce,
    }
  }

  action step = any { seed, addLevelOnTop, removeTop, adminSet }

  // A level added after the upgrade holds no value on any connection until an admin sets it.
  val LaterLevelStartsEmpty = Connections.forall(c => later.forall(l =>
    touched.contains((c, l)) or rows.get(c).get(l) <= 0))

  // After the first start every level that existed then holds today's kind default, unless an admin changed it.
  val UpgradeKeepsTheKindDefault = seededOnce implies Connections.forall(c => held.forall(l =>
    later.contains(l) or touched.contains((c, l)) or rows.get(c).get(l) == kind.get(c)))
}
