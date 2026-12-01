// Level 2 is removed only while it holds no Portfolio, and a Portfolio is created only while level 2 exists.
// Both writes run as: read the structure row's ConcurrencyToken and what they check, then commit with a
// compare-and-set of that token (UPDATE ... WHERE ConcurrencyToken = read; one affected row or the write is refused
// and rolled back). A Portfolio create that loses the compare-and-set reads again and retries, at most MAX_RETRIES
// times, then is refused (409 level-changed-meanwhile). Two creators race one remover; Add a level above and
// Portfolio deletion run alongside.
module level_removal_retry_stale_level {
  pure val CREATORS = Set(1, 2)
  pure val CHECK_CREATE_TOKEN = true
  pure val CHECK_REMOVE_TOKEN = true
  pure val REREAD_LEVEL_ON_RETRY = false
  pure val MAX_RETRIES = 2

  var level2: bool
  var portfolios: int
  var token: int
  var rPhase: int
  var rToken: int
  var rCount: int
  var rLevel: bool
  var cPhase: int -> int
  var cToken: int -> int
  var cLevel: int -> bool
  var cTries: int -> int

  action init = all {
    level2' = true, portfolios' = 0, token' = 0,
    rPhase' = 0, rToken' = 0, rCount' = 0, rLevel' = false,
    cPhase' = CREATORS.mapBy(c => 0), cToken' = CREATORS.mapBy(c => 0), cLevel' = CREATORS.mapBy(c => false),
    cTries' = CREATORS.mapBy(c => 0),
  }

  action unchangedCreators = all { cPhase' = cPhase, cToken' = cToken, cLevel' = cLevel, cTries' = cTries }
  action unchangedRemover = all { rPhase' = rPhase, rToken' = rToken, rCount' = rCount, rLevel' = rLevel }

  // LevelLifecycleService.RemoveLevelAbove reads the token, level 2 and the Portfolio count.
  action removeRead = all {
    rPhase == 0, rPhase' = 1, rToken' = token, rCount' = portfolios, rLevel' = level2,
    level2' = level2, portfolios' = portfolios, token' = token, unchangedCreators,
  }

  // OrganisationStructureStore commits the removal by compare-and-set, else the removal is refused.
  action removeCommit = all {
    rPhase == 1, rPhase' = 0, rToken' = rToken, rCount' = rCount, rLevel' = rLevel,
    if (rLevel and rCount == 0 and (not(CHECK_REMOVE_TOKEN) or rToken == token)) all { level2' = false, token' = token + 1 }
    else all { level2' = level2, token' = token },
    portfolios' = portfolios, unchangedCreators,
  }

  // UnitLifecycleService.CreatePortfolio reads the token and whether level 2 exists.
  action createRead(c: int): bool = all {
    cPhase.get(c) == 0,
    cPhase' = cPhase.set(c, 1), cToken' = cToken.set(c, token), cLevel' = cLevel.set(c, level2), cTries' = cTries,
    level2' = level2, portfolios' = portfolios, token' = token, unchangedRemover,
  }

  // The insert and the compare-and-set run in one transaction. Level 2 gone: refused (level-removed). Token moved:
  // rolled back, then read again (token and level 2) and retried while tries remain, else refused
  // (level-changed-meanwhile).
  action createCommit(c: int): bool = all {
    cPhase.get(c) == 1,
    level2' = level2, unchangedRemover,
    if (not(cLevel.get(c))) all {
      cPhase' = cPhase.set(c, 0), cToken' = cToken, cLevel' = cLevel, cTries' = cTries.set(c, 0),
      portfolios' = portfolios, token' = token,
    } else if (not(CHECK_CREATE_TOKEN) or cToken.get(c) == token) all {
      cPhase' = cPhase.set(c, 0), cToken' = cToken, cLevel' = cLevel, cTries' = cTries.set(c, 0),
      portfolios' = portfolios + 1, token' = token + 1,
    } else if (cTries.get(c) < MAX_RETRIES) all {
      // retry: read again within the same request
      cPhase' = cPhase, cToken' = cToken.set(c, token),
      cLevel' = if (REREAD_LEVEL_ON_RETRY) cLevel.set(c, level2) else cLevel,
      cTries' = cTries.set(c, cTries.get(c) + 1),
      portfolios' = portfolios, token' = token,
    } else all {
      cPhase' = cPhase.set(c, 0), cToken' = cToken, cLevel' = cLevel, cTries' = cTries.set(c, 0),
      portfolios' = portfolios, token' = token,
    },
  }

  // LevelLifecycleService.AddLevelAbove brings level 2 back with the seeded names.
  action addBack = all {
    not(level2), level2' = true, token' = token + 1,
    portfolios' = portfolios, unchangedRemover, unchangedCreators,
  }

  action deletePortfolio = all {
    portfolios > 0, portfolios' = portfolios - 1, token' = token, level2' = level2,
    unchangedRemover, unchangedCreators,
  }

  action step = any {
    removeRead, removeCommit, addBack, deletePortfolio,
    nondet c = oneOf(CREATORS)
    any { createRead(c), createCommit(c) },
  }

  // No Portfolio exists while level 2 is removed.
  val noPortfolioWithoutLevel2 = level2 or portfolios == 0
  val retriesBounded = CREATORS.forall(c => cTries.get(c) <= MAX_RETRIES)
  val safe = noPortfolioWithoutLevel2 and portfolios >= 0 and retriesBounded
}
