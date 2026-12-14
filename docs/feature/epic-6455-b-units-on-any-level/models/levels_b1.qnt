// Adding a level above the Teams (slice S1): two admins against one version check,
// the Premium allowance, ids that never follow the position, and the clean-up of
// per-Team work for an upper unit that leaves place 2 (handler plus its own refresh).
module levels_b1 {
  pure val Admins = Set("a1", "a2")
  // The upper unit whose level id is 2 (today's Portfolios).
  pure val UnitLevel = 2
  pure val MostLevels = 4

  // Level ids by position: index 0 is the Teams (id 1), index 1 is place 2.
  var levels: List[int]
  var version: int
  // What each admin read; an empty list means nothing read.
  var adminSnapshot: str -> List[int]
  var adminVersion: str -> int
  var premium: bool
  var cleanupPending: bool
  // The unit holds FeatureWork and forecast rows.
  var work: bool
  var refreshPhase: str
  var refreshOnPlaceTwo: bool
  var refreshVersion: int
  var freshRefreshDone: bool
  var staleWrite: bool
  var addsCommitted: int

  pure def placeOf(ls: List[int], id: int): int =
    ls.indices().fold(-1, (acc, i) => if (ls[i] == id) i else acc)
  pure def highest(ls: List[int]): int = ls.foldl(0, (m, x) => if (x > m) x else m)
  pure def insertAt(ls: List[int], pos: int, x: int): List[int] =
    ls.slice(0, pos).append(x).concat(ls.slice(pos, ls.length()))

  def unitOnPlaceTwo: bool = placeOf(levels, UnitLevel) == 1

  action init = {
    nondet p = Set(true, false).oneOf()
    all {
      levels' = [1, 2],
      version' = 0,
      adminSnapshot' = Admins.mapBy(a => []),
      adminVersion' = Admins.mapBy(a => -1),
      premium' = p,
      cleanupPending' = false,
      work' = true,
      refreshPhase' = "idle",
      refreshOnPlaceTwo' = false,
      refreshVersion' = -1,
      freshRefreshDone' = false,
      staleWrite' = false,
      addsCommitted' = 0,
    }
  }

  action unchangedRefresh = all {
    refreshPhase' = refreshPhase, refreshOnPlaceTwo' = refreshOnPlaceTwo,
    refreshVersion' = refreshVersion,
  }

  // LevelAdministrationService reads the structure with its version.
  action readStructure(a: str): bool = all {
    (adminVersion.get(a) == -1),
    adminSnapshot' = adminSnapshot.set(a, levels),
    adminVersion' = adminVersion.set(a, version),
    levels' = levels, version' = version, premium' = premium,
    cleanupPending' = cleanupPending, work' = work, unchangedRefresh,
    freshRefreshDone' = freshRefreshDone, staleWrite' = staleWrite,
    addsCommitted' = addsCommitted,
  }

  // OrganisationStructure.AddLevelAbove then the store's compare-and-set save.
  action commitAdd(a: str, pos: int): bool = {
    val snap = adminSnapshot.get(a)
    val allowed = premium or snap.length() < 2
    val current = adminVersion.get(a) == version
    all {
      adminVersion.get(a) != -1,
      pos >= 1, pos <= snap.length(), snap.length() < MostLevels,
      if (allowed and current) all {
        levels' = insertAt(snap, pos, highest(snap) + 1),
        version' = version + 1,
        cleanupPending' = true,
        addsCommitted' = addsCommitted + 1,
        freshRefreshDone' = false,
      } else all {
        // NeedsPremium or ChangedMeanwhile: nothing saved or published.
        levels' = levels, version' = version, cleanupPending' = cleanupPending,
        addsCommitted' = addsCommitted, freshRefreshDone' = freshRefreshDone,
      },
      adminSnapshot' = adminSnapshot.set(a, []),
      adminVersion' = adminVersion.set(a, -1),
      premium' = premium, work' = work, unchangedRefresh, staleWrite' = staleWrite,
    }
  }

  // LevelIntroducedUpperItemWorkCleanupHandler and its Forecasting twin.
  action handleLevelIntroduced: bool = all {
    cleanupPending,
    work' = if (unitOnPlaceTwo) work else false,
    cleanupPending' = false,
    staleWrite' = staleWrite,
    levels' = levels, version' = version, adminSnapshot' = adminSnapshot,
    adminVersion' = adminVersion, premium' = premium, unchangedRefresh,
    freshRefreshDone' = freshRefreshDone, addsCommitted' = addsCommitted,
  }

  // UpperUnitRefresh reads where its unit sits.
  action refreshRead: bool = all {
    refreshPhase == "idle",
    refreshPhase' = "read",
    refreshOnPlaceTwo' = unitOnPlaceTwo,
    refreshVersion' = version,
    levels' = levels, version' = version, adminSnapshot' = adminSnapshot,
    adminVersion' = adminVersion, premium' = premium, cleanupPending' = cleanupPending,
    work' = work, freshRefreshDone' = freshRefreshDone, staleWrite' = staleWrite,
    addsCommitted' = addsCommitted,
  }

  // UpperUnitRefresh writes per-Team work on place 2 and deletes it anywhere else.
  action refreshWrite: bool = {
    val written = if (refreshOnPlaceTwo) true else false
    all {
      refreshPhase == "read",
      work' = written,
      freshRefreshDone' = (refreshVersion == version),
      staleWrite' = (written and not(unitOnPlaceTwo)),
      refreshPhase' = "idle", refreshOnPlaceTwo' = false, refreshVersion' = -1,
      levels' = levels, version' = version, adminSnapshot' = adminSnapshot,
      adminVersion' = adminVersion, premium' = premium, cleanupPending' = cleanupPending,
      addsCommitted' = addsCommitted,
    }
  }

  action step = {
    nondet a = Admins.oneOf()
    nondet pos = 0.to(3).oneOf()
    any { readStructure(a), commitAdd(a, pos), handleLevelIntroduced, refreshRead, refreshWrite }
  }

  val IdsUnique = levels.indices().forall(i => levels.indices().forall(j => i == j or levels[i] != levels[j]))
  val TeamsStayFirst = levels[0] == 1
  val NewIdIsHighestPlusOne = levels.length() == 2 + addsCommitted and highest(levels) == 1 + levels.length() - 1
  val NoLostAdd = levels.length() == 2 + addsCommitted
  val FreeAtMostTwo = premium or levels.length() <= 2
  val HealedAfterFreshRefresh = (freshRefreshDone and not(unitOnPlaceTwo)) implies not(work)
  val HandlerCleans = (not(cleanupPending) and not(staleWrite)) implies (unitOnPlaceTwo or not(work))
  val All = IdsUnique and TeamsStayFirst and NoLostAdd and FreeAtMostTwo and HealedAfterFreshRefresh and HandlerCleans
}
