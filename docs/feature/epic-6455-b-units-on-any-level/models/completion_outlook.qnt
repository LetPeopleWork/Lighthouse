// CompletionOutlook (slices S3, S4): three named states, Blend, and what an item counts as.
module completion_outlook {
  // Forecast rows are (item, Team) codes; reasons are item or Team codes.
  type Outlook = NothingLeft | Forecast(Set[int]) | NoForecast(Set[int])

  pure val Codes = Set(1, 2, 3)
  pure val NonEmpty = Codes.powerset().exclude(Set(Set()))

  pure def reasons(o: Outlook): Set[int] = match o {
    | NothingLeft => Set()
    | Forecast(r) => Set()
    | NoForecast(x) => x
  }

  pure def isNothingLeft(o: Outlook): bool = match o {
    | NothingLeft => true
    | Forecast(r) => false
    | NoForecast(x) => false
  }

  pure def isNoForecast(o: Outlook): bool = reasons(o) != Set()

  pure def blend(a: Outlook, b: Outlook): Outlook = match a {
    | NothingLeft => b
    | Forecast(ra) => match b {
        | NothingLeft => a
        | Forecast(rb) => Forecast(ra.union(rb))
        | NoForecast(xb) => b
      }
    | NoForecast(xa) => match b {
        | NothingLeft => a
        | Forecast(rb) => a
        | NoForecast(xb) => NoForecast(xa.union(xb))
      }
  }

  // A level-2 item: rows come from the Teams with remaining Work Items, never from stored rows alone.
  pure def levelTwoOutlook(it: int, done: bool, hasWorkItems: bool, remainingTeams: Set[int],
                           teamsWithRows: Set[int], defaultSize: bool): Outlook =
    if (not(hasWorkItems))
      if (done) NothingLeft else if (defaultSize) Forecast(Set(it)) else NoForecast(Set(it))
    else if (remainingTeams == Set()) NothingLeft
    else if (remainingTeams.exists(t => not(teamsWithRows.contains(t))))
      NoForecast(remainingTeams.filter(t => not(teamsWithRows.contains(t))))
    else Forecast(remainingTeams)

  // An item on level 3 or higher: what its children say; no children means done or no forecast.
  pure def upperOutlook(it: int, done: bool, children: List[Outlook]): Outlook =
    if (children.length() == 0) (if (done) NothingLeft else NoForecast(Set(it)))
    else children.foldl(NothingLeft, (acc, c) => blend(acc, c))

  var a: Outlook
  var b: Outlook
  var c: Outlook
  var done: bool
  var hasWorkItems: bool
  var remainingTeams: Set[int]
  var teamsWithRows: Set[int]
  var defaultSize: bool

  action pick = {
    nondet ka = Set(0, 1, 2).oneOf()
    nondet kb = Set(0, 1, 2).oneOf()
    nondet kc = Set(0, 1, 2).oneOf()
    nondet sa = NonEmpty.oneOf()
    nondet sb = NonEmpty.oneOf()
    nondet sc = NonEmpty.oneOf()
    nondet d = Set(true, false).oneOf()
    nondet w = Set(true, false).oneOf()
    nondet rt = Codes.powerset().oneOf()
    nondet tr = Codes.powerset().oneOf()
    nondet ds = Set(true, false).oneOf()
    all {
      a' = if (ka == 0) NothingLeft else if (ka == 1) Forecast(sa) else NoForecast(sa),
      b' = if (kb == 0) NothingLeft else if (kb == 1) Forecast(sb) else NoForecast(sb),
      c' = if (kc == 0) NothingLeft else if (kc == 1) Forecast(sc) else NoForecast(sc),
      done' = d, hasWorkItems' = w, remainingTeams' = rt, teamsWithRows' = tr, defaultSize' = ds,
    }
  }
  action init = pick
  action step = pick

  val OrderDoesNotMatter = blend(a, b) == blend(b, a)
  val GroupingDoesNotMatter = blend(blend(a, b), c) == blend(a, blend(b, c))
  val BlendingTwiceChangesNothing = blend(a, a) == a
  val NothingLeftChangesNothing = blend(NothingLeft, a) == a and blend(a, NothingLeft) == a
  val ReasonsAreNeverLost = reasons(a).union(reasons(b)).subseteq(reasons(blend(a, b)))
  val AnyReasonWins = (isNoForecast(a) or isNoForecast(b)) implies isNoForecast(blend(a, b))
  val OpenWithoutWorkItemsStops =
    (not(done) and not(hasWorkItems) and not(defaultSize))
      implies isNoForecast(levelTwoOutlook(1, done, hasWorkItems, remainingTeams, teamsWithRows, defaultSize))
  val NeverNothingLeftWhileWorkRemains =
    (hasWorkItems and remainingTeams != Set())
      implies not(isNothingLeft(levelTwoOutlook(1, done, hasWorkItems, remainingTeams, teamsWithRows, defaultSize)))
      and not(isNothingLeft(upperOutlook(9, done, [NothingLeft, levelTwoOutlook(1, done, hasWorkItems, remainingTeams, teamsWithRows, defaultSize)])))
  val UpperWithoutChildrenHasNoForecast = not(done) implies isNoForecast(upperOutlook(9, done, []))
  val All = OrderDoesNotMatter and GroupingDoesNotMatter and BlendingTwiceChangesNothing and NothingLeftChangesNothing
    and ReasonsAreNeverLost and AnyReasonWins and OpenWithoutWorkItemsStops and NeverNothingLeftWhileWorkRemains
    and UpperWithoutChildrenHasNoForecast
}
