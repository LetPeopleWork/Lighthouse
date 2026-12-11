// The days of a Throughput, each holding the numbers of the items finished on it. Four days, four items.
module throughput {
  type Day = Set[int]
  val ITEMS = Set(1, 2, 3, 4)

  var days: List[Day]
  var kept: Set[int]
  var left: Set[int]

  pure def keeping(ds: List[Day], k: Set[int]): List[Day] =
    ds.foldl([], (acc, d) => acc.append(d.intersect(k)))

  pure def withoutDays(ds: List[Day], out: Set[int]): List[Day] =
    range(0, ds.length()).foldl([], (acc, i) => if (out.contains(i)) acc else acc.append(ds[i]))

  action init = all {
    days' = [], kept' = Set(), left' = Set(),
  }

  action step = any {
    all {
      days.length() < 4,
      nondet d = ITEMS.powerset().oneOf()
      days' = days.append(d),
      kept' = kept, left' = left,
    },
    nondet k = ITEMS.powerset().oneOf()
    nondet o = 0.to(3).powerset().oneOf()
    all { days' = days, kept' = k, left' = o },
  }

  val keepingKeepsTheDays = keeping(days, kept).length() == days.length()

  val leavingOutChangesNoOtherDay =
    withoutDays(days, left) == range(0, days.length()).select(i => not(left.contains(i))).foldl([], (acc, i) => acc.append(days[i]))

  val eitherOrder = withoutDays(keeping(days, kept), left) == keeping(withoutDays(days, left), kept)

  val sideBySide = range(0, days.length() + 1).foldl(true, (ok, cut) =>
    ok and keeping(days.slice(0, cut), kept).concat(keeping(days.slice(cut, days.length()), kept)) == keeping(days, kept))
}
