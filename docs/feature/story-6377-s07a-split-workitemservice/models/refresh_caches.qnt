// Claim: moving the per-instance default-size caches out of WorkItemService into the remaining-work class
// changes no answer, because a scope runs one entry point and the Feature half runs before the remaining-work pass.
// Atoms: guessCached = WorkItemService.defaultSizeGuesses (keys); infers = DefaultSizeGuessValues.InfersDefaultFeatureSize;
// portfolioEntry = UpdateFeaturesForPortfolio; teamEntry = UpdateWorkItemsForTeam; newScope = a new DI scope (UpdateServiceBase.CreateScope).
// Model-only: percentile cache (reset at the start of every remaining-work pass, so it carries nothing between passes).
module refresh_caches {
  val portfolios = Set(1, 2)
  val inferring = Set(1)

  def differs(already: bool, cached: Set[int], p: int): bool = if (already) true else if (cached.contains(p)) inferring.contains(p) else false

  var guessCached: Set[int]
  var entryRan: bool
  var featureHalfDiffers: bool

  action init = all {
    guessCached' = Set(),
    entryRan' = false,
    featureHalfDiffers' = false,
  }

  action newScope = all {
    guessCached' = Set(),
    entryRan' = false,
    featureHalfDiffers' = featureHalfDiffers,
  }

  // The Feature half read of HeldBy(portfolio): before the split it sees the shared dictionary, after it sees nothing.
  action portfolioEntry(p: int): bool = all {
    entryRan == false,
    featureHalfDiffers' = differs(featureHalfDiffers, guessCached, p),
    guessCached' = guessCached.union(Set(p)),
    entryRan' = true,
  }

  action teamEntry(ps: Set[int]): bool = all {
    entryRan == false,
    guessCached' = guessCached.union(ps),
    entryRan' = true,
    featureHalfDiffers' = featureHalfDiffers,
  }

  action step = any {
    newScope,
    nondet p = portfolios.oneOf()
    portfolioEntry(p),
    nondet ps = portfolios.powerset().oneOf()
    teamEntry(ps),
  }

  val theSplitChangesNoAnswer = not(featureHalfDiffers)
}
