// One freshness value F (minutes) replaces two refresh types with Interval and Refresh After each.
// The scheduler checks every T = max(1, F / 4) minutes and requests a refresh of every unit whose data
// is at least F - T minutes old, so a unit nobody has asked to refresh is always younger than F.
module data_freshness_schedule {
  pure val UNITS = Set(1, 2)
  pure val HORIZON = 30

  var teamInterval: int
  var teamRefreshAfter: int
  var featureInterval: int
  var featureRefreshAfter: int
  var freshness: int
  var clock: int
  var started: bool
  var lastRefresh: int -> int
  var pending: int -> bool
  var ageAtRequest: int -> int

  // DataFreshness.FromRefreshSettings: the smaller of the two sums Interval + Refresh After.
  pure def upgradeFreshness(ti: int, tra: int, fi: int, fra: int): int =
    if (ti + tra <= fi + fra) ti + tra else fi + fra

  // DataFreshness.CheckPeriod
  pure def checkPeriod(f: int): int = if (f / 4 >= 1) f / 4 else 1

  // DataFreshness.IsDue: requested once the data is at least F - T old.
  def isDue(c: int, u: int): bool = c - lastRefresh.get(u) >= freshness - checkPeriod(freshness)

  action check(c: int, counted: bool): bool = all {
    lastRefresh' = lastRefresh,
    pending' = UNITS.mapBy(u => pending.get(u) or isDue(c, u)),
    ageAtRequest' = UNITS.mapBy(u =>
      if (counted and not(pending.get(u)) and isDue(c, u)) c - lastRefresh.get(u)
      else ageAtRequest.get(u)),
  }

  action keepSettings: bool = all {
    teamInterval' = teamInterval, teamRefreshAfter' = teamRefreshAfter, featureInterval' = featureInterval,
    featureRefreshAfter' = featureRefreshAfter, freshness' = freshness,
  }

  action init = {
    nondet ti = 1.to(3).oneOf()
    nondet tra = 1.to(6).oneOf()
    nondet fi = 1.to(3).oneOf()
    nondet fra = 1.to(6).oneOf()
    nondet a1 = 0.to(18).oneOf()
    nondet a2 = 0.to(18).oneOf()
    all {
      teamInterval' = ti, teamRefreshAfter' = tra, featureInterval' = fi, featureRefreshAfter' = fra,
      freshness' = upgradeFreshness(ti, tra, fi, fra),
      clock' = 0, started' = false,
      lastRefresh' = Map(1 -> -a1, 2 -> -a2),
      pending' = Map(1 -> false, 2 -> false),
      ageAtRequest' = Map(1 -> -1, 2 -> -1),
    }
  }

  // UnitUpdater's first check runs when the start delay is over (clock 0 here); data may be old already.
  action firstCheck = all {
    not(started), started' = true, clock' = clock, check(clock, false), keepSettings,
  }

  // The loop sleeps T minutes and checks again; time only reaches the scheduler at a check.
  action nextCheck = all {
    started, clock + checkPeriod(freshness) <= HORIZON, started' = started,
    clock' = clock + checkPeriod(freshness), check(clock + checkPeriod(freshness), true), keepSettings,
  }

  // A requested refresh finishes between two checks; a failed one is modelled by never firing.
  action refreshDone = {
    nondet u = UNITS.oneOf()
    all {
      started, pending.get(u),
      lastRefresh' = lastRefresh.set(u, clock), pending' = pending.set(u, false), ageAtRequest' = ageAtRequest,
      clock' = clock, started' = started, keepSettings,
    }
  }

  action step = any { firstCheck, nextCheck, refreshDone }

  // After the first check, a unit that is not waiting for its refresh is no older than F at the next check either.
  val UnrequestedUnitIsFresh = started implies UNITS.forall(u => pending.get(u) or clock - lastRefresh.get(u) + checkPeriod(freshness) <= freshness)

  // Every request made while the server runs is made before the data reaches F.
  val RequestedBeforeFreshnessIsReached = UNITS.forall(u => ageAtRequest.get(u) < freshness)

  // The upgraded value is never longer than either of today's longest gaps between two refreshes.
  val NoUnitRefreshesLessOften = freshness <= teamInterval + teamRefreshAfter and freshness <= featureInterval + featureRefreshAfter

  val FreshnessIsPositive = freshness >= 1

  val All = UnrequestedUnitIsFresh and RequestedBeforeFreshnessIsReached and NoUnitRefreshesLessOften and FreshnessIsPositive
}
