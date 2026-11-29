// The startup migrator that gives a connection its item-type mapping per level and every unit its subset, and
// re-derives a subset after a rollback to the previous release. One connection, one Team (level 1), one
// Portfolio (level 2), two server instances. Spellings are integers; Fold maps a spelling to its case-folded
// identity (1 "Bug" and 2 "bug" are one type). A second connection, added after the upgrade, has one
// Team saved on it later. Majority spelling and order are left to the planner's property
// tests; the model keeps folded identities only.
module organisation_structure_migrator {
  pure val Units: Set[str] = Set("team", "portfolio")
  pure val LevelOf: str -> int = Map("team" -> 1, "portfolio" -> 2)
  pure val Spellings: Set[int] = Set(1, 2, 3, 4)
  pure val W: Set[int] = Set(1, 2)
  pure def Fold(s: int): int = if (s == 2) 1 else s
  pure def FoldAll(xs: Set[int]): Set[int] = xs.map(x => Fold(x))
  // today's create defaults: User Story (4), Bug (1) on level 1; Epic (3) on level 2
  pure val Defaults: int -> Set[int] = Map(1 -> Set(4, 1), 2 -> Set(3))

  // OrganisationStructureMigrationPlan.From: each level gets the union of its own units' types (no level wins).
  pure def Plan(old: str -> Set[int]): int -> Set[int] =
    Map(1 -> (if (old.get("team").size() == 0) Defaults.get(1) else FoldAll(old.get("team"))),
        2 -> (if (old.get("portfolio").size() == 0) Defaults.get(2) else FoldAll(old.get("portfolio"))))

  var oldTypes: str -> Set[int]       // Team/Portfolio.WorkItemTypes, the column the previous release reads
  var asWritten: str -> Set[int]      // WorkItemTypesAsWritten, what this release last wrote into that column
  var structureRows: int              // OrganisationStructures rows under the fixed key
  var mapping: int -> Set[int]        // ConnectionLevelMappings.ItemTypes
  var unitSubset: str -> Set[int]         // ItemTypeSubset
  var needsTypes: str -> bool         // NeedsItemTypes
  var phase: int -> str               // per instance: idle | read | done
  var sawStructure: int -> bool
  // ghosts
  var planned: int -> Set[int]
  var upgradeOld: str -> Set[int]
  var upgradeSubset: str -> Set[int]
  var reAdded: Set[(int, int)]
  var editedByPrevious: Set[str]
  // the connection added after the upgrade
  // The connection added after the upgrade: its ConnectionLevelMappings row for level 1, how that row was written
  // (Origin: CreateDefaults until an admin writes it, then WrittenByAdmin), a version standing for the row's
  // concurrency token, and two writers (1, 2) each saving a Team on it in its own transaction.
  type LateState = {
    row: bool, origin: str, mapping: Set[int], adminList: Set[int], adminWrote: bool, version: int,
    seen: int -> int, seenMap: int -> Set[int], seenOrigin: int -> str, want: int -> Set[int], subset: int -> Set[int], outcome: int -> str, requested: int -> Set[int],
    refusedOnDefaults: bool,
  }
  var late: LateState

  action unchangedGhosts = all {
    planned' = planned, upgradeOld' = upgradeOld, upgradeSubset' = upgradeSubset,
    reAdded' = reAdded, editedByPrevious' = editedByPrevious, late' = late,
  }

  action init = {
    nondet t = Spellings.powerset().oneOf()
    nondet p = Spellings.powerset().oneOf()
    all {
      oldTypes' = Map("team" -> t, "portfolio" -> p),
      asWritten' = Map("team" -> t, "portfolio" -> p),
      structureRows' = 0,
      mapping' = Map(1 -> Set(), 2 -> Set()),
      unitSubset' = Map("team" -> Set(), "portfolio" -> Set()),
      needsTypes' = Map("team" -> false, "portfolio" -> false),
      phase' = Map(1 -> "idle", 2 -> "idle"),
      sawStructure' = Map(1 -> false, 2 -> false),
      planned' = Map(1 -> Set(), 2 -> Set()),
      upgradeOld' = Map("team" -> Set(), "portfolio" -> Set()),
      upgradeSubset' = Map("team" -> Set(), "portfolio" -> Set()),
      reAdded' = Set(),
      editedByPrevious' = Set(),
      late' = {
        row: false, origin: "CreateDefaults", mapping: Set(), adminList: Set(), adminWrote: false, version: 0,
        seen: Map(1 -> -1, 2 -> -1), seenMap: Map(1 -> Set(), 2 -> Set()), seenOrigin: Map(1 -> "none", 2 -> "none"), want: Map(1 -> Set(), 2 -> Set()), subset: Map(1 -> Set(), 2 -> Set()),
        outcome: Map(1 -> "none", 2 -> "none"), requested: Map(1 -> Set(), 2 -> Set()), refusedOnDefaults: false,
      },
    }
  }

  // OrganisationStructureMigrator.SeedAsync, first half: read whether the structure row exists.
  action begin(i: int): bool = all {
    phase.get(i) == "idle",
    phase' = phase.set(i, "read"),
    sawStructure' = sawStructure.set(i, structureRows > 0),
    oldTypes' = oldTypes, asWritten' = asWritten, structureRows' = structureRows, mapping' = mapping,
    unitSubset' = unitSubset, needsTypes' = needsTypes, unchangedGhosts,
  }

  // Second half, one transaction; the fixed-key insert fails when another instance already committed.
  action commitFirstUpgrade(i: int): bool = {
    val m = Plan(oldTypes)
    val s = Units.mapBy(u => FoldAll(oldTypes.get(u)).intersect(m.get(LevelOf.get(u))))
    all {
      phase.get(i) == "read", not(sawStructure.get(i)),
      if (structureRows == 0) all {
        structureRows' = 1, mapping' = m, unitSubset' = s,
        needsTypes' = Units.mapBy(u => s.get(u).size() == 0),
        asWritten' = oldTypes,
        planned' = m, upgradeOld' = Units.mapBy(u => FoldAll(oldTypes.get(u))), upgradeSubset' = s,
      } else all {
        structureRows' = structureRows, mapping' = mapping, unitSubset' = unitSubset, needsTypes' = needsTypes,
        asWritten' = asWritten, planned' = planned, upgradeOld' = upgradeOld, upgradeSubset' = upgradeSubset,
      },
      phase' = phase.set(i, "done"),
      sawStructure' = sawStructure, oldTypes' = oldTypes, reAdded' = reAdded, editedByPrevious' = editedByPrevious, late' = late,
    }
  }

  // Later starts: re-derive only a subset whose WorkItemTypes column differs from what this release wrote there.
  action rederive(i: int): bool = {
    val changed = Units.filter(u => oldTypes.get(u) != asWritten.get(u))
    val s = Units.mapBy(u =>
      if (changed.contains(u)) FoldAll(oldTypes.get(u)).intersect(mapping.get(LevelOf.get(u))) else unitSubset.get(u))
    all {
      phase.get(i) == "read", sawStructure.get(i),
      unitSubset' = s,
      needsTypes' = Units.mapBy(u => if (changed.contains(u)) s.get(u).size() == 0 else needsTypes.get(u)),
      asWritten' = oldTypes,
      phase' = phase.set(i, "done"),
      sawStructure' = sawStructure, oldTypes' = oldTypes, structureRows' = structureRows, mapping' = mapping,
      unchangedGhosts,
    }
  }

  // A process dies before its commit: its transaction never happened, and it starts again.
  action crash(i: int): bool = all {
    phase.get(i) == "read",
    phase' = phase.set(i, "idle"), sawStructure' = sawStructure.set(i, false),
    oldTypes' = oldTypes, asWritten' = asWritten, structureRows' = structureRows, mapping' = mapping,
    unitSubset' = unitSubset, needsTypes' = needsTypes, unchangedGhosts,
  }

  // Rollback: the previous release runs, edits one unit's WorkItemTypes, and this release starts again.
  action previousReleaseEdits(u: str, t: Set[int]): bool = all {
    structureRows > 0, phase.get(1) != "read", phase.get(2) != "read",
    oldTypes' = oldTypes.set(u, t),
    phase' = Map(1 -> "idle", 2 -> "idle"), sawStructure' = Map(1 -> false, 2 -> false),
    editedByPrevious' = editedByPrevious.union(Set(u)),
    asWritten' = asWritten, structureRows' = structureRows, mapping' = mapping, unitSubset' = unitSubset,
    needsTypes' = needsTypes, planned' = planned, upgradeOld' = upgradeOld, upgradeSubset' = upgradeSubset,
    reAdded' = reAdded, late' = late,
  }

  // A System Admin removes a mapped type (units that tick it are narrowed in the same transaction; the save
  // dual-writes WorkItemTypes, and a unit left empty keeps its last list there) and later re-adds it, ticked
  // for no unit.
  action removeThenReAdd(lvl: int, t: int): bool = {
    val narrowed = Units.mapBy(u => if (LevelOf.get(u) == lvl) unitSubset.get(u).exclude(Set(t)) else unitSubset.get(u))
    val written = Units.mapBy(u => if (narrowed.get(u).size() == 0) oldTypes.get(u) else narrowed.get(u))
    all {
      structureRows > 0, mapping.get(lvl).contains(t), phase.get(1) != "read", phase.get(2) != "read",
      unitSubset' = narrowed,
      needsTypes' = Units.mapBy(u => narrowed.get(u).size() == 0),
      oldTypes' = written, asWritten' = written,
      reAdded' = reAdded.union(Set((lvl, t))),
      mapping' = mapping, structureRows' = structureRows, phase' = phase, sawStructure' = sawStructure,
      planned' = planned, upgradeOld' = upgradeOld, upgradeSubset' = upgradeSubset,
      editedByPrevious' = editedByPrevious, late' = late,
    }
  }

  // UnitItemTypes.NarrowToItsLevel, first half: a save or create of a Team on the added connection reads the row (or
  // its absence) and the version it saw.
  action lateBegin(w: int, t: Set[int]): bool = all {
    structureRows > 0, late.seen.get(w) == -1,
    late' = late.with("seen", late.seen.set(w, late.version)).with("want", late.want.set(w, t))
      .with("seenMap", late.seenMap.set(w, if (late.row) late.mapping else Defaults.get(1)))
      .with("seenOrigin", late.seenOrigin.set(w, if (late.row) late.origin else "CreateDefaults")),
    oldTypes' = oldTypes, asWritten' = asWritten, structureRows' = structureRows, mapping' = mapping,
    unitSubset' = unitSubset, needsTypes' = needsTypes, phase' = phase, sawStructure' = sawStructure,
    planned' = planned, upgradeOld' = upgradeOld, upgradeSubset' = upgradeSubset, reAdded' = reAdded,
    editedByPrevious' = editedByPrevious,
  }

  // Second half, one transaction. A missing row gets today's create defaults (ConnectionMappingStore.ForConnection);
  // while the row is CreateDefaults, ConnectionMapping.Resolve adds the requested types to the level; a row written by
  // an admin refuses a type it does not list. The commit fails when another writer changed the row since it was read.
  action lateCommit(w: int): bool = {
    val m0 = late.seenMap.get(w)
    val origin0 = late.seenOrigin.get(w)
    val req = FoldAll(late.want.get(w))
    val widened = if (origin0 == "CreateDefaults") m0.union(req) else m0
    val ok = req.subseteq(widened)
    all {
      structureRows > 0, late.seen.get(w) >= 0,
      if (late.seen.get(w) != late.version)
        late' = late.with("seen", late.seen.set(w, -1)).with("outcome", late.outcome.set(w, "conflict"))
      else
        late' = {
          row: true, origin: origin0, mapping: if (ok) widened else m0, adminList: late.adminList,
          adminWrote: late.adminWrote, version: late.version + 1,
          seen: late.seen.set(w, -1), seenMap: late.seenMap, seenOrigin: late.seenOrigin, want: late.want,
          subset: if (ok) late.subset.set(w, req) else late.subset,
          outcome: late.outcome.set(w, if (ok) "saved" else "refused"),
          requested: late.requested.set(w, late.want.get(w)),
          refusedOnDefaults: late.refusedOnDefaults or (not(ok) and origin0 == "CreateDefaults"),
        },
      oldTypes' = oldTypes, asWritten' = asWritten, structureRows' = structureRows, mapping' = mapping,
    unitSubset' = unitSubset, needsTypes' = needsTypes, phase' = phase, sawStructure' = sawStructure,
    planned' = planned, upgradeOld' = upgradeOld, upgradeSubset' = upgradeSubset, reAdded' = reAdded,
    editedByPrevious' = editedByPrevious,
    }
  }

  // Feature D (model-only here): an admin writes the added connection's level-1 list; Teams there are narrowed to it
  // in the same transaction, and the row is WrittenByAdmin from then on.
  action adminWritesLate(t: Set[int]): bool = all {
    late.row, W.forall(w => late.seen.get(w) == -1),
    late' = late.with("origin", "WrittenByAdmin").with("mapping", FoldAll(t)).with("adminList", FoldAll(t))
      .with("adminWrote", true).with("version", late.version + 1)
      .with("subset", W.mapBy(w => late.subset.get(w).intersect(FoldAll(t)))),
    oldTypes' = oldTypes, asWritten' = asWritten, structureRows' = structureRows, mapping' = mapping,
    unitSubset' = unitSubset, needsTypes' = needsTypes, phase' = phase, sawStructure' = sawStructure,
    planned' = planned, upgradeOld' = upgradeOld, upgradeSubset' = upgradeSubset, reAdded' = reAdded,
    editedByPrevious' = editedByPrevious,
  }

  // UnitSettingsService.SaveTeam on the migrated connection, whose lists the upgrade filled from its units: a type the
  // level does not list is refused and nothing is saved; an accepted save dual-writes WorkItemTypes (a Team left
  // empty keeps its last list there) and ticks what it names.
  action saveTeamOnUpgradedConnection(t: Set[int]): bool = {
    val req = FoldAll(t)
    val ok = req.subseteq(mapping.get(1))
    val written = if (req.size() == 0) oldTypes.get("team") else req
    all {
      structureRows > 0, phase.get(1) != "read", phase.get(2) != "read",
      if (ok) all {
        unitSubset' = unitSubset.set("team", req), needsTypes' = needsTypes.set("team", req.size() == 0),
        oldTypes' = oldTypes.set("team", written), asWritten' = asWritten.set("team", written),
        reAdded' = reAdded.filter(e => e._1 != 1 or not(req.contains(e._2))),
      } else all {
        unitSubset' = unitSubset, needsTypes' = needsTypes, oldTypes' = oldTypes, asWritten' = asWritten, reAdded' = reAdded,
      },
      mapping' = mapping, structureRows' = structureRows, phase' = phase, sawStructure' = sawStructure,
      planned' = planned, upgradeOld' = upgradeOld, upgradeSubset' = upgradeSubset,
      editedByPrevious' = editedByPrevious, late' = late,
    }
  }

  action step = {
    nondet i = Set(1, 2).oneOf()
    nondet u = Units.oneOf()
    nondet t = Spellings.powerset().oneOf()
    nondet lvl = Set(1, 2).oneOf()
    nondet t1 = Spellings.oneOf()
    nondet w = W.oneOf()
    any { begin(i), commitFirstUpgrade(i), rederive(i), crash(i), previousReleaseEdits(u, t), removeThenReAdd(lvl, t1),
          lateBegin(w, t), lateCommit(w), adminWritesLate(t), saveTeamOnUpgradedConnection(t) }
  }

  // Two racing instances never both migrate.
  val SingleStructure = structureRows <= 1
  // A unit reads only what its connection maps to its level.
  val SubsetWithinMapping = Units.forall(u => unitSubset.get(u).subseteq(mapping.get(LevelOf.get(u))))
  // After the first upgrade the migrator never changes the mapping (only System Admins add types).
  val MappingNeverGrowsFromUnits = structureRows == 0 or mapping == planned
  // A unit is marked as needing item types exactly when it reads none.
  val MarkMatchesEmptiness = structureRows == 0 or Units.forall(u => needsTypes.get(u) == (unitSubset.get(u).size() == 0))
  // At the first upgrade every unit keeps every type it read, ignoring case (a type both levels read sits on both).
  val UpgradeKeepsEveryType = structureRows == 0 or Units.forall(u => upgradeSubset.get(u) == upgradeOld.get(u))
  // A type removed from a level and re-added there is ticked again for no unit on that level the previous release did not edit.
  val ReAddTicksNoUnit = Units.forall(u => editedByPrevious.contains(u) or reAdded.forall(e => e._1 != LevelOf.get(u) or not(unitSubset.get(u).contains(e._2))))

  // While the added connection's row holds only what create defaults and saves put there, no save is refused.
  val LateCreateDefaultsAcceptsEveryType = not(late.refusedOnDefaults)
  // Widening only adds: a CreateDefaults row keeps today's create defaults.
  val LateCreateDefaultsKeepsDefaults = not(late.row) or late.origin != "CreateDefaults" or Defaults.get(1).subseteq(late.mapping)
  // A row an admin wrote never grows from a unit's save.
  val LateAdminListNeverGrowsFromUnits = late.origin != "WrittenByAdmin" or late.mapping == late.adminList
  // Once an admin wrote the row it never returns to CreateDefaults.
  val LateOriginStaysAdmin = not(late.adminWrote) or late.origin == "WrittenByAdmin"
  // Every Team on the added connection reads only what that connection maps, also after two concurrent saves.
  val LateSubsetWithinMapping = W.forall(w => late.subset.get(w).subseteq(late.mapping))
}
