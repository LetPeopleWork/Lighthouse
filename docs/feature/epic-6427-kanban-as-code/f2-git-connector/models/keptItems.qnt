// Which stored items one refresh of a unit may remove, when its cards come from a git repository.
// A card is known here by its true number. Its file can say something else: a header or a file name can hold
// a wrong ID, or none. Lighthouse sees only the files, never the true number.
module keptItems {
  val CARDS = Set(1, 2, 3)
  val NONE = 0

  // state   "gone"      no file for the card in the cards folders
  //         "listed"    in a state the unit lists
  //         "unlisted"  in a state the unit does not list
  //         "broken"    breaks a rule of a card, so it cannot be read
  // header  the ID in the header; NONE when it is missing, unreadable, or without the key of the workflow
  // name    the ID the file name begins with; NONE when it begins with no ID
  type File = { state: str, header: int, name: int }

  val FILES: Set[File] =
    tuples(Set("gone", "listed", "unlisted", "broken"), CARDS.union(Set(NONE)), CARDS.union(Set(NONE)))
      .map(((s, h, n)) => { state: s, header: h, name: n })

  var repository: int -> File    // the newest commit
  var stored: Set[int]           // items Lighthouse holds for the unit
  var removedUnseen: bool        // an item was removed although nobody could know its card to be gone or unlisted
  var goneButKept: bool          // every ID was known, and the item of a card that is gone stayed
  var changedByFailure: bool     // a read that failed changed what is stored

  def present(repo: int -> File): Set[int] = CARDS.filter(c => repo.get(c).state != "gone")

  def shared(repo: int -> File, id: int): bool = present(repo).filter(c => repo.get(c).header == id).size() > 1

  // A card without an ID, or with an ID another file has too, cannot be read.
  def readable(repo: int -> File, c: int): bool = {
    val file = repo.get(c)
    and { file.state.in(Set("listed", "unlisted")), file.header != NONE, not(shared(repo, file.header)) }
  }

  // What the file name says, as far as it matters: its own ID, or the ID of another stored item.
  def nameSays(file: File, before: Set[int]): int =
    if (file.name == file.header or file.name.in(before)) file.name else NONE

  // The rule the runtime applies. An ID is known when the header gives one and the file name does not name another
  // stored item. When two files have the same ID, the file name must also confirm it.
  def idIsKnown(repo: int -> File, before: Set[int], c: int): bool = {
    val file = repo.get(c)
    val says = nameSays(file, before)
    and { file.header != NONE, says == file.header or (says == NONE and not(shared(repo, file.header))) }
  }

  def everyIdIsKnown(repo: int -> File, before: Set[int]): bool = present(repo).forall(c => idIsKnown(repo, before, c))

  def itemsRead(repo: int -> File): Set[int] =
    present(repo).filter(c => readable(repo, c) and repo.get(c).state == "listed").map(c => repo.get(c).header)

  // A card in doubt is not stored under an ID that is not stored yet, or the next refresh would take that ID for known.
  // An ID that begins with another one, such as 12-login beside 12, is not in this model; the test of the runtime's
  // CardFolder holds that case, with two refreshes in a row.
  def itemsToStore(repo: int -> File, before: Set[int]): Set[int] =
    present(repo).filter(c => and {
      readable(repo, c),
      repo.get(c).state == "listed",
      idIsKnown(repo, before, c) or repo.get(c).header.in(before),
    }).map(c => repo.get(c).header)

  def unreadableIds(repo: int -> File): Set[int] =
    present(repo).filter(c => not(readable(repo, c))).map(c => repo.get(c).header).exclude(Set(NONE))

  def stillThere(repo: int -> File, before: Set[int]): Set[int] = {
    val named = itemsRead(repo).union(unreadableIds(repo))
    if (everyIdIsKnown(repo, before)) named else named.union(before)
  }

  // The limit of the rule: nothing in the file hints at the old ID any more, which looks the same as a new card.
  def renumbered(repo: int -> File, c: int): bool = {
    val file = repo.get(c)
    and { file.header != NONE, file.header != c, file.name != c, file.name == file.header or not(shared(repo, file.header)) }
  }

  def mayGo(repo: int -> File, c: int): bool = or {
    repo.get(c).state == "gone",
    repo.get(c).state == "unlisted" and repo.get(c).header == c,
    renumbered(repo, c),
  }

  action init = {
    nondet one = FILES.oneOf()
    nondet two = FILES.oneOf()
    nondet three = FILES.oneOf()
    all {
      repository' = Map(1 -> one, 2 -> two, 3 -> three),
      stored' = Set(),
      removedUnseen' = false,
      goneButKept' = false,
      changedByFailure' = false,
    }
  }

  action somebodyPushes = {
    nondet c = CARDS.oneOf()
    nondet now = FILES.oneOf()
    all { repository' = repository.set(c, now), stored' = stored, removedUnseen' = removedUnseen, goneButKept' = goneButKept, changedByFailure' = changedByFailure }
  }

  action refreshReads = {
    val after = stored.intersect(stillThere(repository, stored)).union(itemsToStore(repository, stored))
    val removed = stored.exclude(after)
    val named = present(repository).map(c => repository.get(c).header)
    all {
      stored' = after,
      removedUnseen' = or { removedUnseen, removed.exists(c => not(mayGo(repository, c))) },
      goneButKept' = or { goneButKept, and { everyIdIsKnown(repository, stored), after.exists(c => repository.get(c).state == "gone" and not(c.in(named))) } },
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
