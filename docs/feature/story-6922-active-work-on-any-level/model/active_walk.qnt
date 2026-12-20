// Active Work below an item: the breadth-first walk of UpperItemOutlooks.BelowThe, over any parent links
// (cycles and repeated links included), and the activity verdict taken from the items right above the Teams.
module active_walk {
  val items: Set[int] = 0.to(4)
  // children(p): the items whose parent is p; an arbitrary relation over the five items.
  var links: Set[(int, int)]
  var seen: Set[int]
  var frontier: Set[int]
  var done: bool
  // Items right above the Teams that a readable Team works on today.
  var atWork: Set[int]
  var root: int

  pure def childrenOf(ls: Set[(int, int)], parents: Set[int]): Set[int] =
    ls.filter(l => parents.contains(l._1)).map(l => l._2)

  action init = {
    nondet ls = tuples(items, items).powerset().oneOf()
    nondet w = items.powerset().oneOf()
    nondet r = items.oneOf()
    all {
      links' = ls, atWork' = w, root' = r,
      seen' = Set(r), frontier' = Set(r), done' = false,
    }
  }

  // One depth: read the children of the frontier, keep only the ones not seen before.
  action walk = all {
    not(done),
    val fresh = childrenOf(links, frontier).exclude(seen)
    all {
      seen' = seen.union(fresh),
      frontier' = fresh,
      done' = fresh == Set(),
      links' = links, atWork' = atWork, root' = root,
    }
  }

  action ended = all { done, links' = links, seen' = seen, frontier' = frontier, done' = done, atWork' = atWork, root' = root }
  action step = any { walk, ended }

  // Reference closure by plain fixpoint, an independent oracle for the walk.
  pure def closure(ls: Set[(int, int)], r: int): Set[int] =
    1.to(5).fold(Set(r), (acc, _) => acc.union(childrenOf(ls, acc)))

  val activeVerdict = seen.exclude(Set(root)).intersect(atWork).size() > 0
  val reference = closure(links, root).exclude(Set(root)).intersect(atWork).size() > 0

  // The walk never revisits: the new frontier holds nothing seen before.
  val noRevisit = frontier.subseteq(seen)
  val seenIsReachable = seen.subseteq(closure(links, root))
  // Once the walk ends, it has found exactly what is reachable, so the verdict equals the reference.
  val endedIsComplete = done implies (seen == closure(links, root) and activeVerdict == reference)
}
