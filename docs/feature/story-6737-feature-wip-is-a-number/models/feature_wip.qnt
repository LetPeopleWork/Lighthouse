// Story 6737: a Team's Feature WIP is one whole number above 0 that no refresh changes.
// Atoms: teamWip = Team.FeatureWIP column; capacityWip = LeafCapacity.FeatureWip; migrated = the 6737 data migration ran;
// stale = an older release wrote the Team column after the last seed (rollback window).
module feature_wip {
  pure val Least = 1
  pure val Values = (-1).to(4)
  pure def carriedOver(stored: int): int = if (stored < Least) Least else stored
  // What a save leaves: a request below 1 is refused and the stored value stays.
  pure def saved(requested: int, stored: int): int = if (requested < Least) stored else requested
  // What a refresh leaves: the auto-adjust is gone, so the stored value stays.
  pure def afterRefresh(stored: int, inProgress: int): int = stored

  var teamWip: int
  var capacityWip: int
  var migrated: bool
  var stale: bool
  var refreshChangedWip: bool
  var refusedButWrote: bool

  // Before the upgrade a Team may hold 0 (Use Feature WIP off) and both stores agree (S5 seeder).
  action init = {
    nondet w = Values.oneOf()
    all {
      teamWip' = w, capacityWip' = w, migrated' = false, stale' = false,
      refreshChangedWip' = false, refusedButWrote' = false,
    }
  }

  // Create-Migration.ps1 migration: FeatureWIP < 1 -> 1 in Teams and LeafCapacities, once.
  action Migrate = all {
    not(migrated),
    teamWip' = carriedOver(teamWip), capacityWip' = carriedOver(capacityWip), migrated' = true,
    stale' = stale, refreshChangedWip' = false, refusedButWrote' = false,
  }

  // TeamController.UpdateTeam / TeamsController.CreateTeam: refused before any write when n < 1.
  // The new release serves requests only after its start seed, so never inside the rollback window.
  action Save(n: int): bool = all {
    migrated, not(stale),
    val kept = saved(n, teamWip)
    all {
      teamWip' = kept, capacityWip' = if (n < Least) capacityWip else kept,
      refusedButWrote' = (n < Least and kept != teamWip),
      migrated' = migrated, stale' = stale, refreshChangedWip' = false,
    }
  }

  // TeamMetricsService.UpdateTeamMetrics: the auto-adjust writer is gone.
  action Refresh(inProgress: int): bool = all {
    migrated, not(stale),
    val after = afterRefresh(teamWip, inProgress)
    all {
      teamWip' = after, capacityWip' = capacityWip,
      refreshChangedWip' = (after != teamWip),
      migrated' = migrated, stale' = stale, refusedButWrote' = false,
    }
  }

  // An older release (rollback) writes only the Team column, possibly 0.
  action OldReleaseWrites(n: int): bool = all {
    migrated,
    teamWip' = n, capacityWip' = capacityWip, stale' = true,
    migrated' = migrated, refreshChangedWip' = false, refusedButWrote' = false,
  }

  // LeafCapacitySeeder at start: the record takes the Team column, carried over to at least 1.
  action Seed = all {
    migrated,
    capacityWip' = carriedOver(teamWip), teamWip' = teamWip, stale' = false,
    migrated' = migrated, refreshChangedWip' = false, refusedButWrote' = false,
  }

  action step = any {
    Migrate,
    nondet n = Values.oneOf() Save(n),
    nondet c = 0.to(5).oneOf() Refresh(c),
    nondet n = Values.oneOf() OldReleaseWrites(n),
    Seed,
  }

  // P1: every Team's Feature WIP read through its capacity is a whole number of at least 1 after the upgrade.
  val capacityAtLeastOne = migrated implies capacityWip >= Least
  // P2: no refresh changes the Feature WIP.
  val refreshKeepsWip = not(refreshChangedWip)
  // P1: a refused save writes nothing.
  val refusalWritesNothing = not(refusedButWrote)
  // P3: outside the rollback window the capacity equals what the forecast drew from the column (0 read as 1).
  val forecastUnchanged = (migrated and not(stale)) implies capacityWip == carriedOver(teamWip)
  val allInvariants = capacityAtLeastOne and refreshKeepsWip and refusalWritesNothing and forecastUnchanged
}
