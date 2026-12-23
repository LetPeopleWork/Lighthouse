// How requests that carry an API key are checked at the same time, over one old key and one new key.
// One step is one database statement, one take from the limit, or one slow hash with the save that follows it.
module apiKeyCheck {
  type Sent = RightOld | WrongOld | RightNew
  type Place = Idle | Arrived | NeedsSlowCheck | Hashing | Answered
  type Answer = NoAnswer | SignedIn | Refused | TooMany
  type Request = { place: Place, switchedAtArrival: bool, answer: Answer }

  pure val LIMIT = 2
  pure val REQUESTS = Map("first" -> RightOld, "second" -> RightOld, "wrong" -> WrongOld, "new" -> RightNew)
  pure val IDLE: Request = { place: Idle, switchedAtArrival: false, answer: NoAnswer }

  // The old key has its fast digest stored.
  var switched: bool
  // Slow checks taken from the limit in this window.
  var taken: int
  // Slow checks really started in this window; counted apart from the limit so the limit can be judged.
  var slowStarted: int
  var requests: str -> Request

  action init = all {
    switched' = false,
    taken' = 0,
    slowStarted' = 0,
    requests' = REQUESTS.keys().mapBy(_ => IDLE),
  }

  action arrive(r: str): bool = all {
    requests.get(r).place == Idle,
    requests' = requests.set(r, { place: Arrived, switchedAtArrival: switched, answer: NoAnswer }),
    switched' = switched, taken' = taken, slowStarted' = slowStarted,
  }

  // One query reads the row with this digest and every row without a digest.
  action lookUp(r: str): bool = all {
    requests.get(r).place == Arrived,
    requests' = requests.setBy(r, q => match REQUESTS.get(r) {
      | RightNew => { ...q, place: Answered, answer: SignedIn }
      | RightOld => if (switched) { ...q, place: Answered, answer: SignedIn } else { ...q, place: NeedsSlowCheck }
      | WrongOld => if (switched) { ...q, place: Answered, answer: Refused } else { ...q, place: NeedsSlowCheck }
    }),
    switched' = switched, taken' = taken, slowStarted' = slowStarted,
  }

  action takeFromLimit(r: str): bool = all {
    requests.get(r).place == NeedsSlowCheck,
    if (taken < LIMIT) all {
      taken' = taken + 1,
      slowStarted' = slowStarted + 1,
      requests' = requests.setBy(r, q => { ...q, place: Hashing }),
    } else all {
      taken' = taken,
      slowStarted' = slowStarted,
      requests' = requests.setBy(r, q => { ...q, place: Answered, answer: TooMany }),
    },
    switched' = switched,
  }

  action finishSlowCheck(r: str): bool = all {
    requests.get(r).place == Hashing,
    requests' = requests.setBy(r, q => { ...q, place: Answered, answer: if (REQUESTS.get(r) == RightOld) SignedIn else Refused }),
    switched' = (switched or REQUESTS.get(r) == RightOld),
    taken' = taken, slowStarted' = slowStarted,
  }

  action sendAgain(r: str): bool = all {
    requests.get(r).place == Answered,
    requests' = requests.set(r, IDLE),
    switched' = switched, taken' = taken, slowStarted' = slowStarted,
  }

  action nextWindow = all {
    taken > 0,
    taken' = 0, slowStarted' = 0,
    switched' = switched, requests' = requests,
  }

  action step = {
    nondet r = REQUESTS.keys().oneOf()
    any { arrive(r), lookUp(r), takeFromLimit(r), finishSlowCheck(r), sendAgain(r), nextWindow }
  }

  // A valid key is never answered as an unknown one, whatever happens beside it.
  val validKeyIsNeverRefused = REQUESTS.keys().forall(r =>
    REQUESTS.get(r) == WrongOld or requests.get(r).answer != Refused)

  // Once a valid old key signed in, it is checked fast from then on.
  val signedInMeansSwitched = REQUESTS.keys().forall(r =>
    (REQUESTS.get(r) == RightOld and requests.get(r).answer == SignedIn) implies switched)

  // A new key, and an old key that was switched before the request came, never meet the limit.
  val limitNeverTouchesFastKeys = REQUESTS.keys().forall(r =>
    requests.get(r).answer == TooMany implies (REQUESTS.get(r) != RightNew and not(requests.get(r).switchedAtArrival)))

  val slowChecksStayWithinTheLimit = slowStarted <= LIMIT

  // Reached states, checked as witnesses: their negation must be violated.
  val noTwoFirstUsesSignedIn = not(requests.get("first").answer == SignedIn and requests.get("second").answer == SignedIn
    and not(requests.get("first").switchedAtArrival) and not(requests.get("second").switchedAtArrival))
  val noOneMeetsTheLimit = REQUESTS.keys().forall(r => requests.get(r).answer != TooMany)
}
