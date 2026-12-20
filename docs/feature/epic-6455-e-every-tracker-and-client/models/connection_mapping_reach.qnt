// Mapping rows of each connection against the levels its tracker can fill, while levels move and the sweep runs.
module connection_mapping_reach {
  // Level ids: 1 = Team (leaf), 2 = the level created right above it, 3 = a level added later.
  pure val LevelIds = Set(1, 2, 3)
  pure val Connections = Set("jira", "linear", "servicenow")
  // Highest place a tracker fills; 0 = every place (LevelReach.Every).
  pure def reach(c: str): int = if (c == "linear") 2 else if (c == "servicenow") 1 else 0

  // places: held level id -> place counted from the leaf (OrganisationStructure.Levels / Level.Ordinal)
  var places: int -> int
  // rows: stored ConnectionLevelMappings rows (connection, level id)
  var rows: Set[(str, int)]
  // sweepPending: a level moved or the process started, and ConnectionMappingSweep has not run since
  var sweepPending: bool

  def held(l: int): bool = places.keys().contains(l)
  def fills(c: str, l: int): bool = held(l) and (reach(c) == 0 or places.get(l) <= reach(c))

  action init = all {
    places' = Map(1 -> 1, 2 -> 2),
    // the upgrade: every connection may hold rows on every level id
    rows' = tuples(Connections, LevelIds),
    sweepPending' = true,
  }

  action addLevelAbove = all {
    not(held(3)),
    places' = places.keys().mapBy(l => if (l == 1) 1 else places.get(l) + 1).put(3, 2),
    rows' = rows,
    sweepPending' = true,
  }

  action addLevelOnTop = all {
    not(held(3)),
    places' = places.put(3, places.keys().fold(0, (m, l) => if (places.get(l) > m) places.get(l) else m) + 1),
    rows' = rows,
    sweepPending' = true,
  }

  action removeLevel3 = all {
    held(3),
    val p3 = places.get(3)
    places' = places.keys().exclude(Set(3)).mapBy(l => if (places.get(l) > p3) places.get(l) - 1 else places.get(l)),
    rows' = rows,
    sweepPending' = true,
  }

  // ConnectionMappingAdministrationService.Add: refused with LevelNotFilledByConnector when the reach does not fill it
  action adminAdd = nondet c = Connections.oneOf() nondet l = LevelIds.oneOf() all {
    fills(c, l),
    rows' = rows.union(Set((c, l))),
    places' = places,
    sweepPending' = sweepPending,
  }

  // ConnectionMappingStore.CreateDefaultsOf: defaults on the leaf and the level above, only where the reach fills
  action createDefaults = nondet c = Connections.oneOf() all {
    rows' = rows.union(Set((c, 1), (c, 2)).filter(r => fills(r._1, r._2))),
    places' = places,
    sweepPending' = sweepPending,
  }

  // ConnectionMappingSweep.Run
  action sweep = all {
    rows' = rows.filter(r => not(held(r._2)) or fills(r._1, r._2)),
    places' = places,
    sweepPending' = false,
  }

  action step = any { addLevelAbove, addLevelOnTop, removeLevel3, adminAdd, createDefaults, sweep }

  // At rest (no move since the last sweep), no stored row sits on a held level its connection cannot fill.
  val noUnfillableRowAtRest = not(sweepPending) implies rows.forall(r => not(held(r._2)) or fills(r._1, r._2))
  // The leaf level is always filled by every connection.
  val everyConnectionFillsTheLeaf = Connections.forall(c => fills(c, 1))
}
