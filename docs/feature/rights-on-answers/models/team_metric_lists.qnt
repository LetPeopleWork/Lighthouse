// What a Team's two metric lists tell a reader about items they may not open.
// One state is one answer and one page state. A size of 0 stands for "no size sent".
module team_metric_lists {
  type Page = Loading | Failed | Ready

  val ITEMS = 1.to(3)
  val UNITS = 1.to(2)
  val SIZES = 1.to(3)

  var items: Set[int]
  var unitsOf: int -> Set[int]
  var sizeOf: int -> int
  var readableUnits: Set[int]
  var seesAll: bool
  var page: Page
  // The answer: the items it names with their size, and how many it leaves out.
  var sent: Set[(int, int)]
  var hiddenCount: int

  pure def isReadable(units: Set[int], readable: Set[int], all_: bool): bool =
    all_ or units == Set() or units.intersect(readable) != Set()

  // What the page makes of the answer.
  def shownTotal: int = sent.size() + hiddenCount
  def lineCount: int = if (page == Ready) hiddenCount else 0
  def offersList: bool = page == Ready and shownTotal > 0
  def saysNothingToShow: bool = page == Ready and shownTotal == 0

  action init = {
    nondet its = ITEMS.powerset().oneOf()
    nondet held = ITEMS.setOfMaps(UNITS.powerset()).oneOf()
    nondet sizes = ITEMS.setOfMaps(SIZES).oneOf()
    nondet units = UNITS.powerset().oneOf()
    nondet all_ = Bool.oneOf()
    nondet p = Set(Loading, Failed, Ready).oneOf()
    val open = its.filter(i => isReadable(held.get(i), units, all_))
    all {
      items' = its, unitsOf' = held, sizeOf' = sizes, readableUnits' = units, seesAll' = all_, page' = p,
      sent' = open.map(i => (i, sizes.get(i))),
      hiddenCount' = its.size() - open.size(),
    }
  }
  action step = init

  // --- the promises ---
  val NothingAboutAHiddenItemIsSent = sent.forall(row =>
    seesAll or unitsOf.get(row._1) == Set() or readableUnits.exists(u => unitsOf.get(row._1).contains(u)))
  val TheTeamNumberCountsEveryItem = shownTotal == items.size()
  val NoCountWhileLoadingOrFailed = page != Ready implies lineCount == 0
  val TheListIsOfferedWheneverThereIsAnItem = page == Ready implies (offersList iff items != Set())
  val NeverSaysNothingToShowWhenSomeAreHidden = saysNothingToShow implies items == Set()
  val AsTodayWhenEverythingIsReadable = seesAll implies (hiddenCount == 0 and sent.size() == items.size())

  val All = NothingAboutAHiddenItemIsSent and TheTeamNumberCountsEveryItem and NoCountWhileLoadingOrFailed
    and TheListIsOfferedWheneverThereIsAnItem and NeverSaysNothingToShowWhenSomeAreHidden
    and AsTodayWhenEverythingIsReadable

  // Must be violated: the state with only hidden items can be reached.
  val NeverOnlyHidden = not(page == Ready and items != Set() and sent == Set())
}
