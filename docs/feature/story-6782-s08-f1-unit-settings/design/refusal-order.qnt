// The Team save checks run in a fixed order and the first failing one answers.
// Steps 0..6: state mappings, refinement, throughput, staleness, owner settings, rule sets, cycle times.
module refusal_order {
  val steps = 7
  val order = [0, 1, 2, 3, 4, 5, 6]

  var fails: int -> bool
  var pos: int
  var answer: int   // -1 = running, 0..6 = that step refused, 99 = accepted
  var ran: Set[int]

  action init = all {
    nondet f0 = Set(true, false).oneOf()
    nondet f1 = Set(true, false).oneOf()
    nondet f2 = Set(true, false).oneOf()
    nondet f3 = Set(true, false).oneOf()
    nondet f4 = Set(true, false).oneOf()
    nondet f5 = Set(true, false).oneOf()
    nondet f6 = Set(true, false).oneOf()
    all {
      fails' = Map(0 -> f0, 1 -> f1, 2 -> f2, 3 -> f3, 4 -> f4, 5 -> f5, 6 -> f6),
      pos' = 0, answer' = -1, ran' = Set(),
    }
  }

  action step = all {
    answer == -1,
    ran' = ran.union(Set(order[pos])),
    fails' = fails,
    if (fails.get(order[pos])) all { answer' = order[pos], pos' = pos }
    else all { answer' = if (pos == steps - 1) 99 else -1, pos' = pos + 1 },
  }

  action stay = all { answer != -1, answer' = answer, pos' = pos, ran' = ran, fails' = fails }
  action next_or_stay = any { step, stay }

  val lowestFailing = 0.to(steps - 1).filter(i => fails.get(i)).fold(99, (m, i) => if (i < m) i else m)
  // The answer is the lowest failing step, or accepted when none fails.
  val firstRefusalWins = answer == -1 or answer == lowestFailing
  // No step after the answering one has run.
  val noStepAfterTheAnswer = answer == -1 or answer == 99 or ran.forall(i => i <= answer)
}
