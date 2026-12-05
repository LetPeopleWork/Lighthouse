// S13 #6395: a refresh and a forecast round on the same item, in parallel.
// Atoms -> runtime symbols:
//   itemExists        -> the Features row of one item (Feature)
//   rowsGen           -> the ForecastBase + IndividualSimulationResult rows of that item, by generation; -1 = none
//   refreshLoad       -> WorkItemService loading the item via FeatureRepository.FeatureWithReferenceId
//   refreshKeepItem   -> WorkItemService saving the item's own rows (featureRepository.Save)
//   refreshRemoveItem -> the refresh removing an item the tracker no longer returns (Save with the item removed)
//   roundLoad         -> ForecastService loading the item before simulating (FeaturesWorkedOnBy today)
//   roundWrite        -> ForecastService replacing the item's forecast rows (SetFeatureForecasts/SetStartForecasts + Save)
//   NAV_LOADED        -> whether the refresh load tracks the forecast rows (true before S13, false after)
// model-only: the generation counter. Not covered: timing, SQLite write queueing, retries, more than one item.
module refreshForecastWrites {
  // false = the design after S13. The witness mutant sets it to true (the include is back).
  pure val NAV_LOADED = false
  // true = the FK and cascade stay (D-6264-13). The witness mutant sets it to false.
  pure val FK_ENFORCED = true

  var itemExists: bool
  var rowsGen: int
  var refreshPc: str
  var refreshSeen: int
  var roundPc: str
  var refreshConflicts: int
  var roundRefusals: int

  action init = all {
    itemExists' = true,
    rowsGen' = 0,
    refreshPc' = "idle",
    refreshSeen' = -1,
    roundPc' = "idle",
    refreshConflicts' = 0,
    roundRefusals' = 0,
  }

  action refreshLoad = all {
    refreshPc == "idle",
    refreshPc' = "loaded",
    refreshSeen' = if (NAV_LOADED) rowsGen else -1,
    itemExists' = itemExists, rowsGen' = rowsGen, roundPc' = roundPc,
    refreshConflicts' = refreshConflicts, roundRefusals' = roundRefusals,
  }

  // The refresh writes only the item's own rows; tracked forecast rows are unchanged, so EF writes none.
  action refreshKeepItem = all {
    refreshPc == "loaded",
    refreshPc' = "done",
    itemExists' = itemExists, rowsGen' = rowsGen, refreshSeen' = refreshSeen, roundPc' = roundPc,
    refreshConflicts' = refreshConflicts, roundRefusals' = roundRefusals,
  }

  // Tracked forecast rows are deleted by id. Rows the round already replaced match no row: the save fails
  // on the concurrency check and nothing is written. Untracked rows go with the database cascade.
  action refreshRemoveItem = {
    val stale = refreshSeen >= 0 and refreshSeen != rowsGen
    all {
      refreshPc == "loaded",
      itemExists,
      refreshPc' = "done",
      itemExists' = stale,
      rowsGen' = if (stale) rowsGen else -1,
      refreshConflicts' = if (stale) refreshConflicts + 1 else refreshConflicts,
      refreshSeen' = refreshSeen, roundPc' = roundPc, roundRefusals' = roundRefusals,
    }
  }

  action roundLoad = all {
    roundPc == "idle",
    roundPc' = "loaded",
    itemExists' = itemExists, rowsGen' = rowsGen, refreshPc' = refreshPc, refreshSeen' = refreshSeen,
    refreshConflicts' = refreshConflicts, roundRefusals' = roundRefusals,
  }

  // The round replaces the item's rows. With the FK, an insert for a removed item is refused loudly.
  action roundWrite = {
    val refused = FK_ENFORCED and not(itemExists)
    all {
      roundPc == "loaded",
      roundPc' = "done",
      rowsGen' = if (refused) rowsGen else (if (rowsGen < 0) 1 else rowsGen + 1),
      roundRefusals' = if (refused) roundRefusals + 1 else roundRefusals,
      itemExists' = itemExists, refreshPc' = refreshPc, refreshSeen' = refreshSeen,
      refreshConflicts' = refreshConflicts,
    }
  }

  action finished = all {
    refreshPc == "done",
    roundPc == "done",
    itemExists' = itemExists, rowsGen' = rowsGen, refreshPc' = refreshPc, refreshSeen' = refreshSeen,
    roundPc' = roundPc, refreshConflicts' = refreshConflicts, roundRefusals' = roundRefusals,
  }

  action step = any { refreshLoad, refreshKeepItem, refreshRemoveItem, roundLoad, roundWrite, finished }

  // The refresh never fails because the round replaced the forecast rows under it.
  val NoRefreshConflict = refreshConflicts == 0

  // No forecast row outlives its item (the cascade and the FK stay).
  val NoOrphanRows = itemExists or rowsGen == -1
}
