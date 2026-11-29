// One freshness value F per level (minutes) replaces two refresh types with Interval and Refresh After each.
// Unit 1 sits on the leaf level, unit 2 on the Feature level. The scheduler asks IDataFreshnessPolicy.For(unit)
// for the value of the unit's level, reads it at every check, and requests a refresh of every unit whose data
// is at least F - T minutes old, with T = max(1, F / 4) of that level. A saved value wakes the loop at once.
// The loop sleeps the smallest T over the levels.
// T = F / 4 is a design choice that keeps today's 60 / 180 behaviour at F = 240; this model does not check it:
// any 1 <= T <= F satisfies the invariants with the loop sleeping the smallest T (F / 2 passes them too).
module data_freshness_schedule {
  pure val UNITS = Set(1, 2)
  pure val LEVELS = Set(1, 2)
  pure val HORIZON = 30

  var teamInterval: int
  var teamRefreshAfter: int
  var featureInterval: int
  var featureRefreshAfter: int
  var upgradedFreshness: int -> int   // per level, the value the upgrade wrote
  var freshness: int -> int           // per level, the value in force (Level.Freshness)
  var clock: int
  var started: bool
  var lastRefresh: int -> int
  var pending: int -> bool
  var ageAtRequest: int -> int
  var freshnessAtRequest: int -> int

  // The level of a unit (UnitId.Role): unit 1 on the leaf level, unit 2 on the Feature level.
  pure def levelOf(u: int): int = u

  // DataFreshness.FromRefreshSettings: a level takes its own Interval + Refresh After.
  pure def upgradeFreshness(interval: int, refreshAfter: int): int = interval + refreshAfter + interval

  // DataFreshness.CheckPeriod
  pure def checkPeriod(f: int): int = if (f / 4 >= 1) f / 4 else 1

  // DataFreshness.IsDue: requested once the data is at least F - T old.
  pure def isDue(f: int, age: int): bool = age >= f - checkPeriod(f)

  // UnitUpdater sleeps the smallest check period over the levels.
  def loopPeriod: int = if (checkPeriod(freshness.get(1)) <= checkPeriod(freshness.get(2))) checkPeriod(freshness.get(1)) else checkPeriod(freshness.get(2))

  // One check of UnitUpdater with the per-level values fs read at this check.
  action check(c: int, fs: int -> int, counted: bool): bool = all {
    lastRefresh' = lastRefresh,
    pending' = UNITS.mapBy(u => pending.get(u) or isDue(fs.get(levelOf(u)), c - lastRefresh.get(u))),
    ageAtRequest' = UNITS.mapBy(u =>
      if (counted and not(pending.get(u)) and isDue(fs.get(levelOf(u)), c - lastRefresh.get(u))) c - lastRefresh.get(u)
      else ageAtRequest.get(u)),
    freshnessAtRequest' = UNITS.mapBy(u =>
      if (counted and not(pending.get(u)) and isDue(fs.get(levelOf(u)), c - lastRefresh.get(u))) fs.get(levelOf(u))
      else freshnessAtRequest.get(u)),
  }

  action keepSettings: bool = all {
    teamInterval' = teamInterval, teamRefreshAfter' = teamRefreshAfter, featureInterval' = featureInterval,
    featureRefreshAfter' = featureRefreshAfter, upgradedFreshness' = upgradedFreshness,
  }

  action init = {
    nondet ti = 1.to(3).oneOf()
    nondet tra = 1.to(6).oneOf()
    nondet fi = 1.to(3).oneOf()
    nondet fra = 1.to(6).oneOf()
    nondet a1 = 0.to(18).oneOf()
    nondet a2 = 0.to(18).oneOf()
    val up = Map(1 -> upgradeFreshness(ti, tra), 2 -> upgradeFreshness(fi, fra))
    all {
      teamInterval' = ti, teamRefreshAfter' = tra, featureInterval' = fi, featureRefreshAfter' = fra,
      upgradedFreshness' = up, freshness' = up,
      clock' = 0, started' = false,
      lastRefresh' = Map(1 -> -a1, 2 -> -a2),
      pending' = Map(1 -> false, 2 -> false),
      ageAtRequest' = Map(1 -> -1, 2 -> -1),
      freshnessAtRequest' = Map(1 -> 1, 2 -> 1),
    }
  }

  // UnitUpdater's first check runs when Start Delay is over (clock 0 here); data may be old already.
  // This is the stated exception: before and at the first check data may be older than F.
  action firstCheck = all {
    not(started), started' = true, clock' = clock, freshness' = freshness, check(clock, freshness, false), keepSettings,
  }

  // The loop sleeps, reads the values again and checks; time only reaches the scheduler at a check.
  action nextCheck = all {
    started, clock + loopPeriod <= HORIZON, started' = started, freshness' = freshness,
    clock' = clock + loopPeriod, check(clock + loopPeriod, freshness, true), keepSettings,
  }

  // An admin saves a new value for one level (DataFreshness.Create refuses values below 1); the save wakes
  // the loop, which checks at once with the new values and sleeps the new period from there. A unit already
  // older than a lowered value is requested by that check; like the first check, it is the stated exception.
  action setFreshness = {
    nondet l = LEVELS.oneOf()
    nondet f = 1.to(9).oneOf()
    all {
      started, freshness' = freshness.set(l, f), clock' = clock, started' = started,
      check(clock, freshness.set(l, f), false), keepSettings,
    }
  }

  // A requested refresh finishes between two checks; a failed one is modelled by never firing.
  action refreshDone = {
    nondet u = UNITS.oneOf()
    all {
      started, pending.get(u),
      lastRefresh' = lastRefresh.set(u, clock), pending' = pending.set(u, false),
      ageAtRequest' = ageAtRequest, freshnessAtRequest' = freshnessAtRequest,
      clock' = clock, started' = started, freshness' = freshness, keepSettings,
    }
  }

  action step = any { firstCheck, nextCheck, setFreshness, refreshDone }

  // After the first check, a unit not waiting for its refresh is no older than its level's F at the next check.
  val UnrequestedUnitIsFresh = started implies UNITS.forall(u => pending.get(u) or clock - lastRefresh.get(u) + loopPeriod <= freshness.get(levelOf(u)))

  // Every request after the first check is made no later than the value of its level in force at that check
  // (with whole minutes, F = 1 can only be met at age 1).
  val RequestedBeforeFreshnessIsReached = UNITS.forall(u => ageAtRequest.get(u) <= freshnessAtRequest.get(u))

  // Each level's upgraded value equals its old longest gap between two refreshes, so no level refreshes less often.
  val NoUnitRefreshesLessOften = upgradedFreshness.get(1) <= teamInterval + teamRefreshAfter and upgradedFreshness.get(2) <= featureInterval + featureRefreshAfter

  // Every value in force is at least 1, so every check period is at least 1 and the loop never spins.
  val FreshnessIsPositive = LEVELS.forall(l => freshness.get(l) >= 1)

  val All = UnrequestedUnitIsFresh and RequestedBeforeFreshnessIsReached and NoUnitRefreshesLessOften and FreshnessIsPositive
}
