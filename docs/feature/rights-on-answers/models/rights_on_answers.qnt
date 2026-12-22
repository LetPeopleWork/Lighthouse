// What a reader is told about items and Teams they may not open.
// Every state is one answer: the item, its children, the Teams that hold back a forecast,
// the Team work items, and what this reader may open. No time passes between read and answer.
module rights_on_answers {
  type Answer = {
    listed: Set[int],
    hiddenCount: int,
    showsTeamWorkItems: bool,
    names: Set[int],
    reasonCount: int
  }

  val CHILDREN = 1.to(3)
  val UNITS = 1.to(2)
  val TEAMS = 1.to(3)

  var children: Set[int]
  var unitsOf: int -> Set[int]
  var readableUnits: Set[int]
  var hasTeamWorkItems: bool
  var teamsWithoutForecast: Set[int]
  var readableTeams: Set[int]
  var everythingReadable: bool
  var answer: Answer

  // --- the rules the code implements ---

  pure def isReadable(units: Set[int], readable: Set[int], seesAll: bool): bool =
    seesAll or units == Set() or units.intersect(readable) != Set()

  pure def listedOf(kids: Set[int], held: int -> Set[int], readable: Set[int], seesAll: bool): Set[int] =
    kids.filter(c => isReadable(held.get(c), readable, seesAll))

  pure def namesOf(missing: Set[int], readable: Set[int], seesAll: bool): Set[int] =
    if (seesAll) missing else missing.intersect(readable)

  pure def answerOf(kids: Set[int], held: int -> Set[int], readable: Set[int], teamItems: bool,
                    missing: Set[int], teams: Set[int], seesAll: bool): Answer = {
    val listed = listedOf(kids, held, readable, seesAll)
    {
      listed: listed,
      hiddenCount: kids.size() - listed.size(),
      showsTeamWorkItems: kids == Set() and teamItems,
      names: namesOf(missing, teams, seesAll),
      reasonCount: missing.size()
    }
  }

  // What the pages decide from the answer.
  pure def cannotBeForecast(a: Answer): bool = a.reasonCount > 0
  pure def showsHiddenLine(a: Answer): bool = a.hiddenCount > 0
  pure def saysNoItems(a: Answer): bool =
    a.listed == Set() and not(a.showsTeamWorkItems) and a.hiddenCount == 0

  action init = {
    nondet kids = CHILDREN.powerset().oneOf()
    nondet held = CHILDREN.setOfMaps(UNITS.powerset()).oneOf()
    nondet units = UNITS.powerset().oneOf()
    nondet teamItems = Bool.oneOf()
    nondet missing = TEAMS.powerset().oneOf()
    nondet teams = TEAMS.powerset().oneOf()
    nondet seesAll = Bool.oneOf()
    all {
      children' = kids,
      unitsOf' = held,
      readableUnits' = units,
      hasTeamWorkItems' = teamItems,
      teamsWithoutForecast' = missing,
      readableTeams' = teams,
      everythingReadable' = seesAll,
      answer' = answerOf(kids, held, units, teamItems, missing, teams, seesAll),
    }
  }

  // The next reader or the next item: every answer is computed afresh.
  action step = init

  // --- the promises, stated without the functions above ---

  val ListsOnlyOpenable = answer.listed.forall(c =>
    everythingReadable or unitsOf.get(c) == Set() or readableUnits.exists(u => unitsOf.get(c).contains(u)))

  val HidesOnlyWhatIsNotOpenable = children.exclude(answer.listed).forall(c =>
    not(everythingReadable) and unitsOf.get(c) != Set() and readableUnits.forall(u => not(unitsOf.get(c).contains(u))))

  val EveryChildIsListedOrCounted = answer.hiddenCount + answer.listed.size() == children.size()

  val HiddenChildrenNeverBecomeTeamWork = (children != Set()) implies not(answer.showsTeamWorkItems)

  val NeverSaysNoItemsWhenSomeAreHidden = saysNoItems(answer) implies children == Set()

  val NamesOnlyReadableTeams = answer.names.forall(t => everythingReadable or readableTeams.contains(t))

  val StaysNotForecastable = cannotBeForecast(answer) iff teamsWithoutForecast != Set()

  val NothingHiddenWhenEverythingIsReadable = everythingReadable implies
    (not(showsHiddenLine(answer)) and answer.listed == children and answer.names == teamsWithoutForecast)

  val All = ListsOnlyOpenable and HidesOnlyWhatIsNotOpenable and EveryChildIsListedOrCounted
    and HiddenChildrenNeverBecomeTeamWork and NeverSaysNoItemsWhenSomeAreHidden
    and NamesOnlyReadableTeams and StaysNotForecastable and NothingHiddenWhenEverythingIsReadable

  // Negations used as witnesses: each must be violated, so the wanted state can be reached.
  val NeverAllHidden = not(children != Set() and answer.listed == Set())
  val NeverPartlyNamed = not(answer.names != Set() and answer.names != teamsWithoutForecast)
}
