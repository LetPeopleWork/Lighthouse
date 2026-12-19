// The owner a report names, where its path leads, and the chance of a Delivery item above the Teams.
// Level 1 is the Teams level; levels 2..4 hold upper units, which share one number counter.
// Each law has a fixed definition and a mutant definition (suffix _N1, _N2, _N3, _N4) that encodes today's defect;
// `quint run --invariant=<law>_N<k>` must report a violation, `--invariant=<law>` must not.
module report_owner_and_item_chance {
  pure val TEAMS_LEVEL = 1
  pure val LEVELS = 1.to(4)
  pure val UPPER_LEVELS = 2.to(4)
  pure val NUMBERS = 1.to(3)
  pure val NO_CHANCE = -1
  pure val NOWHERE = (0, 0)

  type Outlook = NothingLeft | NoForecast | Forecast(int)
  // The stored owner of a report: Report.OwnerLevelId and OwnerUnitId on the server, ownerLevel/ownerId on the wire
  type Owner = { level: int, number: int }

  // Stored units: leaf units by Team number, upper units by their shared number with their own level
  var leafNumbers: Set[int]
  var upperLevelOf: int -> int
  // The owner of the report the user opens
  var owner: Owner
  // One Delivery item: whether it sits above the Teams, its own remaining Work Items, its blended outlook
  var itemIsUpper: bool
  var ownRemaining: int
  var blended: Outlook
  var daysToDeliveryDate: int

  // ---- Law 1: owner rows (PortfolioRepository.NamesAndCutoffs + TeamRepository.NamesAndCutoffs) ----
  // Fixed: UnitId.Of(portfolio), the unit's own level.
  def stampOwn(n: int): int = upperLevelOf.get(n)
  // Mutant N1: UnitId.ForPortfolio(n), level 2 for every upper unit.
  def stampLevel2(n: int): int = 2

  def rowsStampedBy(stamp: int => int): Set[(int, int)] =
    leafNumbers.map(n => (TEAMS_LEVEL, n)).union(upperLevelOf.keys().map(n => (stamp(n), n)))

  // Reference: a row is right when the unit it names is stored on that level (Portfolio.LevelId)
  def rowCarriesOwnLevel(row: (int, int)): bool =
    if (row._1 == TEAMS_LEVEL) leafNumbers.contains(row._2)
    else upperLevelOf.keys().contains(row._2) and upperLevelOf.get(row._2) == row._1

  val rowsCarryOwnLevel = rowsStampedBy(stampOwn).forall(row => rowCarriesOwnLevel(row))
  val rowsCarryOwnLevel_N1 = rowsStampedBy(stampLevel2).forall(row => rowCarriesOwnLevel(row))

  // ---- Law 2: report paths (reportOwner.ownerPathOf, then the router) ----
  // The unit a page (level, number) shows, or NOWHERE (the page says the unit is unavailable)
  def landsOn(page: (int, int)): (int, int) =
    if (page._1 == TEAMS_LEVEL and leafNumbers.contains(page._2)) page
    else if (page._1 != TEAMS_LEVEL and upperLevelOf.keys().contains(page._2) and upperLevelOf.get(page._2) == page._1) page
    else NOWHERE

  // Fixed: unitAddress(owner.level, owner.number)
  pure def pathOf(o: Owner): (int, int) = (o.level, o.number)
  // Mutant N2: /{kind}s/{n}; the kind keeps only leaf versus upper and OldUnitLink sends every upper owner to level 2
  pure def pathOfKindOnly(o: Owner): (int, int) = if (o.level == TEAMS_LEVEL) (TEAMS_LEVEL, o.number) else (2, o.number)

  def isStored(o: Owner): bool = landsOn((o.level, o.number)) != NOWHERE

  val pathLeadsToOwner = isStored(owner) implies landsOn(pathOf(owner)) == (owner.level, owner.number)
  val pathLeadsToOwner_N2 = isStored(owner) implies landsOn(pathOfKindOnly(owner)) == (owner.level, owner.number)

  // ---- Law 3: the chance of a Delivery item (DeliveryMetrics.ItemLikelihood, read by the grid DTO and the metrics) ----
  // ItemForecast.LikelihoodOn from the item's own work: certain when nothing of its own is left
  def chanceFromOwnWork: int = if (ownRemaining <= 0) 100 else 50

  // OutlookDates.Build + WhenForecast.GetLikelihood, reduced to the date step the law needs
  pure def chanceFromOutlook(o: Outlook, days: int): int = match o {
    | NothingLeft => 100
    | NoForecast => NO_CHANCE
    | Forecast(doneIn) => if (doneIn <= days) 100 else 0
  }

  // Fixed: an item above the Teams reads its blended outlook
  def itemChance: int = if (itemIsUpper) chanceFromOutlook(blended, daysToDeliveryDate) else chanceFromOwnWork
  // Mutant N3: every item reads its own work (today's ItemOutlook.LikelihoodOn)
  def itemChanceOwnWork: int = chanceFromOwnWork

  def chanceFollowsBlend(chance: int): bool =
    itemIsUpper implies (chance == chanceFromOutlook(blended, daysToDeliveryDate)
      and (match blended { | Forecast(d) => d > daysToDeliveryDate implies chance != 100 | _ => true }))

  val upperChanceFollowsBlend = chanceFollowsBlend(itemChance)
  val upperChanceFollowsBlend_N3 = chanceFollowsBlend(itemChanceOwnWork)

  // ---- Law 4: report API owner (ReportOwnerLookup.OnLevel behind /levels/{level}/units/{n}/reports) ----
  // Fixed: the unit numbered n on the requested level, else NOWHERE (404)
  def resolveOnLevel(level: int, n: int): (int, int) = landsOn((level, n))
  // Mutant N4: the upper unit numbered n on whichever level it sits, ignoring the requested level
  def resolveByNumberOnly(level: int, n: int): (int, int) =
    if (level == TEAMS_LEVEL) landsOn((level, n))
    else if (upperLevelOf.keys().contains(n)) (upperLevelOf.get(n), n)
    else NOWHERE

  def resolvesOnlyOnItsLevel(resolve: (int, int) => (int, int)): bool =
    LEVELS.forall(l => NUMBERS.forall(n => resolve(l, n) == NOWHERE or resolve(l, n) == (l, n)))
    and LEVELS.forall(l => NUMBERS.forall(n => landsOn((l, n)) != NOWHERE implies resolve(l, n) == (l, n)))

  val apiOwnerOnItsLevel = resolvesOnlyOnItsLevel(resolveOnLevel)
  val apiOwnerOnItsLevel_N4 = resolvesOnlyOnItsLevel(resolveByNumberOnly)

  val allLaws = rowsCarryOwnLevel and pathLeadsToOwner and upperChanceFollowsBlend and apiOwnerOnItsLevel

  // ---- Behaviour: units are added, a report owner is picked, a Delivery item is read ----
  action init = all {
    leafNumbers' = Set(),
    upperLevelOf' = Map(),
    owner' = { level: TEAMS_LEVEL, number: 1 },
    itemIsUpper' = false,
    ownRemaining' = 0,
    blended' = NothingLeft,
    daysToDeliveryDate' = 0,
  }

  action addLeaf = all {
    NUMBERS.exclude(leafNumbers) != Set(),
    nondet n = NUMBERS.exclude(leafNumbers).oneOf()
    all {
      leafNumbers' = leafNumbers.union(Set(n)),
      upperLevelOf' = upperLevelOf,
      owner' = owner,
      itemIsUpper' = itemIsUpper, ownRemaining' = ownRemaining,
      blended' = blended, daysToDeliveryDate' = daysToDeliveryDate,
    }
  }

  // Upper units share one counter: a number holds one upper unit, on one level
  action addUpper = all {
    NUMBERS.exclude(upperLevelOf.keys()) != Set(),
    nondet n = NUMBERS.exclude(upperLevelOf.keys()).oneOf()
    nondet lv = UPPER_LEVELS.oneOf()
    all {
      upperLevelOf' = upperLevelOf.put(n, lv),
      leafNumbers' = leafNumbers,
      owner' = owner,
      itemIsUpper' = itemIsUpper, ownRemaining' = ownRemaining,
      blended' = blended, daysToDeliveryDate' = daysToDeliveryDate,
    }
  }

  // A report names an owner; it may name a unit that is not stored
  action pickOwner = {
    nondet lv = LEVELS.oneOf()
    nondet n = NUMBERS.oneOf()
    all {
      owner' = { level: lv, number: n },
      leafNumbers' = leafNumbers,
      upperLevelOf' = upperLevelOf,
      itemIsUpper' = itemIsUpper, ownRemaining' = ownRemaining,
      blended' = blended, daysToDeliveryDate' = daysToDeliveryDate,
    }
  }

  action readItem = {
    nondet up = Set(true, false).oneOf()
    nondet rem = 0.to(2).oneOf()
    nondet d = 0.to(3).oneOf()
    nondet doneIn = 0.to(3).oneOf()
    nondet k = 0.to(2).oneOf()
    all {
      itemIsUpper' = up,
      // An item above the Teams holds no Work Items of its own
      ownRemaining' = if (up) 0 else rem,
      blended' = if (k == 0) NothingLeft else if (k == 1) NoForecast else Forecast(doneIn),
      daysToDeliveryDate' = d,
      leafNumbers' = leafNumbers,
      upperLevelOf' = upperLevelOf,
      owner' = owner,
    }
  }

  action step = any { addLeaf, addUpper, pickOwner, readItem }
}
