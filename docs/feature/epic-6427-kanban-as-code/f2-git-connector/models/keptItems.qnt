// Which stored items one refresh of a unit may remove, when its cards come from a git repository.
// A card is known by its number. What one read of the repository found for it:
//   "gone"      no file for it in the cards folders
//   "listed"    readable, in a state the unit lists
//   "unlisted"  readable, in a state the unit does not list
//   "broken"    cannot be read, but its ID is known
//   "nameless"  cannot be read, and nobody can say which card it is
module keptItems {
  val CARDS = Set(1, 2, 3)
  val FOUND = Set("gone", "listed", "unlisted", "broken", "nameless")

  var repository: int -> str     // the cards at the newest commit
  var stored: Set[int]           // items Lighthouse holds for the unit
  var removedUnseen: bool        // an item was removed that nobody could know to be gone or unlisted
  var goneButKept: bool          // a card seen to be gone kept its item
  var changedByFailure: bool     // a read that failed changed what is stored

  def idsWith(found: int -> str, kind: str): Set[int] = CARDS.filter(c => found.get(c) == kind)

  // The rule the runtime applies: the readable items, the unreadable ones with an ID, and, when one unreadable
  // card has no ID, everything that was stored before.
  def stillThere(found: int -> str, before: Set[int]): Set[int] = {
    val named = idsWith(found, "listed").union(idsWith(found, "broken"))
    if (idsWith(found, "nameless") != Set()) named.union(before) else named
  }

  action init = all {
    nondet at = CARDS.setOfMaps(FOUND).oneOf()
    repository' = at,
    stored' = Set(),
    removedUnseen' = false,
    goneButKept' = false,
    changedByFailure' = false,
  }

  action somebodyPushes = {
    nondet c = CARDS.oneOf()
    nondet now = FOUND.oneOf()
    all { repository' = repository.set(c, now), stored' = stored, removedUnseen' = removedUnseen, goneButKept' = goneButKept, changedByFailure' = changedByFailure }
  }

  action refreshReads = {
    val after = stored.intersect(stillThere(repository, stored)).union(idsWith(repository, "listed"))
    val removed = stored.exclude(after)
    all {
      stored' = after,
      // A nameless file may be any card, so while there is one nobody knows which card is gone.
      removedUnseen' = or {
        removedUnseen,
        removed.exists(c => not(repository.get(c).in(Set("gone", "unlisted")))),
        and { idsWith(repository, "nameless") != Set(), removed != Set() },
      },
      goneButKept' = or { goneButKept, and { idsWith(repository, "nameless") == Set(), after.exists(c => repository.get(c) == "gone") } },
      changedByFailure' = changedByFailure,
      repository' = repository,
    }
  }

  // No answer, a refused token, a missing folder, a folder without cards, a broken workflow file.
  action refreshFails = {
    val after = stored
    all { stored' = after, changedByFailure' = or { changedByFailure, after != stored }, removedUnseen' = removedUnseen, goneButKept' = goneButKept, repository' = repository }
  }

  action step = any { somebodyPushes, refreshReads, refreshFails }

  val nothingRemovedUnseen = not(removedUnseen)
  val aFailureChangesNothing = not(changedByFailure)
  val aGoneCardLosesItsItem = not(goneButKept)
}
