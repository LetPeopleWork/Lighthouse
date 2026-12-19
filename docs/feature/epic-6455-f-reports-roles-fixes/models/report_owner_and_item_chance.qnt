// The owner a report names, where its path leads, and the chance of a Delivery item above the Teams.
// Level 1 is the Teams level; levels 2..4 hold upper units, which share one number counter.
module report_owner_and_item_chance {
  pure val TEAMS_LEVEL = 1
  pure val LEVELS = 1.to(4)
  pure val NUMBERS = 1.to(3)
  pure val NO_CHANCE = -1

  type Outlook = NothingLeft | NoForecast | Forecast(int)

  // Stored units: leaf units by Team number, upper units by their shared number with their own level
  var leafNumbers: Set[int]
  var upperLevelOf: int -> int
  // The owner of the report the user opens
  var owner: (int, int)
  // One Delivery item: whether it sits above the Teams, its own remaining Work Items, its blended outlook
  var itemIsUpper: bool
  var ownRemaining: int
  var blended: Outlook
  var daysToDeliveryDate: int

  // PortfolioRepository.NamesAndCutoffs + TeamRepository.NamesAndCutoffs (IUnitReader.AllUnitNamesAndCutoffs)
  def ownerRows: Set[(int, int)] =
    leafNumbers.map(n => (TEAMS_LEVEL, n)).union(upperLevelOf.keys().map(n => (upperLevelOf.get(n), n)))

  // Reference: every stored unit, named by its own level and number
  def storedUnits: Set[(int, int)] =
    leafNumbers.map(n => (TEAMS_LEVEL, n)).union(upperLevelOf.keys().map(n => (upperLevelOf.get(n), n)))

  // reportOwner.ownerPathOf -> unitAddress(level, number): the page route the browser lands on
  def pathOf(o: (int, int)): (int, int) = (o._1, o._2)

  // UpperUnitOnItsLevel / LeafUnitDetail: the unit a page (level, number) shows, or none
  def landsOn(page: (int, int)): (int, int) =
    if (storedUnits.contains(page)) page else (0, 0)

  // ItemForecast.LikelihoodOn from the item's own work: certain when nothing of its own is left
  def chanceFromOwnWork: int = if (ownRemaining <= 0) 100 else 50

  // OutlookDates.Build + WhenForecast.GetLikelihood, reduced to the date step the law needs
  pure def chanceFromOutlook(o: Outlook, days: int): int = match o {
    | NothingLeft => 100
    | NoForecast => NO_CHANCE
    | Forecast(doneIn) => if (doneIn <= days) 100 else 0
  }

  // DeliveryContents.LikelihoodOf (grid) and DeliveryMetrics per-feature metric
  def itemChance: int = if (itemIsUpper) chanceFromOutlook(blended, daysToDeliveryDate) else chanceFromOwnWork

  // Law 1: every owner row carries the unit's own level
  val rowsCarryOwnLevel = ownerRows == storedUnits
  // Law 2: a report path built for a stored owner leads to that owner
  val pathLeadsToOwner = storedUnits.contains(owner) implies landsOn(pathOf(owner)) == owner
  // Law 3: an item above the Teams takes its chance from its blended outlook, never 100 when that runs past the date
  val upperChanceFollowsBlend =
    itemIsUpper implies (itemChance == chanceFromOutlook(blended, daysToDeliveryDate)
      and (match blended { | Forecast(d) => d > daysToDeliveryDate implies itemChance != 100 | _ => true }))
  val allLaws = rowsCarryOwnLevel and pathLeadsToOwner and upperChanceFollowsBlend

  action init = all {
    nondet leaves = NUMBERS.powerset().oneOf()
    nondet uppers = NUMBERS.powerset().oneOf()
    nondet lv = uppers.setOfMaps(2.to(4)).oneOf()
    nondet ol = LEVELS.oneOf()
    nondet on = NUMBERS.oneOf()
    nondet up = Set(true, false).oneOf()
    nondet rem = 0.to(2).oneOf()
    nondet d = 0.to(3).oneOf()
    nondet doneIn = 0.to(3).oneOf()
    nondet kind = 0.to(2).oneOf()
    all {
      leafNumbers' = leaves,
      upperLevelOf' = lv,
      owner' = (ol, on),
      itemIsUpper' = up,
      // An item above the Teams holds no Work Items of its own
      ownRemaining' = if (up) 0 else rem,
      blended' = if (kind == 0) NothingLeft else if (kind == 1) NoForecast else Forecast(doneIn),
      daysToDeliveryDate' = d,
    }
  }

  action step = init
}
