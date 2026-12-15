module levels_on_top {
  // Level ids in place order, leaf first. Add and remove only touch the top.
  var levels: List[int]
  var nextId: int
  val MAX = 5

  action init = all { levels' = [1, 2], nextId' = 3 }

  action addOnTop = all {
    length(levels) < MAX,
    levels' = levels.append(nextId),
    nextId' = nextId + 1,
  }

  action removeTop = all {
    length(levels) > 1,
    levels' = levels.slice(0, length(levels) - 1),
    nextId' = nextId,
  }

  action step = any { addOnTop, removeTop }

  // The leaf stays first and every id is held once.
  val leafFirst = levels[0] == 1
  val idsUnique = levels.indices().forall(i => levels.indices().forall(j => i == j or levels[i] != levels[j]))
}
