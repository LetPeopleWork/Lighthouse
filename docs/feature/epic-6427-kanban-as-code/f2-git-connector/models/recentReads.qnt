// Reads of card repositories that share a download or a kept read (F2-S5, Story #6980).
//
// The question: when several readers want the same commit, does each of them get what its own server named, and does
// nobody fail because somebody else gave up?
//
// A reader first asks its own server for the newest commit, with its own address and token. Only then does it take a
// kept read, join a download that is running, or start one. These three are one step (one lock).
// Server 2 is a hostile one: it may name any commit, also one that it does not have.
//
// Left out: the two limits, on what is kept and on downloads at once, because they only decide whether something is
// downloaded again or a little later; and time, so "dropped after 10 minutes" is a step that may happen at any moment.
module recentReads {
  type Key = { server: int, commit: int }

  // What its server told a reader, and whether the reader had access when it asked.
  type Answer = { named: Key, admitted: bool }

  type Reader =
    | Away
    | Told(Answer)
    | Waiting(Answer)
    | Got({ answer: Answer, files: Key })
    | GaveUp
    | Failed(str)

  type Download = { starter: int, key: Key, files: Key }

  pure val READERS = Set(1, 2, 3)
  pure val COMMITS = Set(1, 2)

  // Readers 1 and 2 use connections to server 1, reader 3 one to server 2.
  pure def serverOf(reader: int): int = if (reader == 3) 2 else 1

  // What a kept read and a running download are found by.
  pure def keyOf(named: Key): Key = named

  pure def waitsFor(reader: Reader, key: Key): bool = match reader {
    | Waiting(answer) => keyOf(answer.named) == key
    | _ => false
  }

  var newest: int
  var hasAccess: int -> bool
  var readers: int -> Reader
  var running: Set[Download]
  var kept: Set[{ key: Key, files: Key, whole: bool }]

  action init = all {
    newest' = 1,
    hasAccess' = READERS.mapBy(r => true),
    readers' = READERS.mapBy(r => Away),
    running' = Set(),
    kept' = Set(),
  }

  action somebodyPushes = all {
    newest < 2,
    newest' = newest + 1,
    hasAccess' = hasAccess, readers' = readers, running' = running, kept' = kept,
  }

  action accessChanges(reader: int): bool = all {
    hasAccess' = hasAccess.set(reader, not(hasAccess.get(reader))),
    newest' = newest, readers' = readers, running' = running, kept' = kept,
  }

  // The server names its newest commit, or refuses.
  action asks(reader: int, claimed: int): bool = all {
    match readers.get(reader) {
      | Waiting(answer) => false
      | Told(answer) => false
      | _ => true
    },
    readers' = readers.set(reader,
      if (not(hasAccess.get(reader))) Failed("refused")
      else Told({
        named: { server: serverOf(reader), commit: if (serverOf(reader) == 2) claimed else newest },
        admitted: hasAccess.get(reader)
      })),
    newest' = newest, hasAccess' = hasAccess, running' = running, kept' = kept,
  }

  pure def isTold(reader: Reader): bool = match reader {
    | Told(answer) => true
    | _ => false
  }

  pure def answerOf(reader: Reader): Answer = match reader {
    | Told(answer) => answer
    | _ => { named: { server: 0, commit: 0 }, admitted: false }
  }

  action takesJoinsOrStarts(reader: int): bool = {
    val answer = answerOf(readers.get(reader))
    val key = keyOf(answer.named)
    val found = kept.filter(k => k.key == key)
    all {
      isTold(readers.get(reader)),
      readers' = readers.set(reader,
        if (found != Set()) Got({ answer: answer, files: found.fold(key, (_, k) => k.files) }) else Waiting(answer)),
      running' = if (found != Set() or running.exists(d => d.key == key)) running
        else running.union(Set({ starter: reader, key: key, files: answer.named })),
      newest' = newest, hasAccess' = hasAccess, kept' = kept,
    }
  }

  // Only the reader itself stops waiting. A download that runs goes on and is kept for the next one.
  action givesUp(reader: int): bool = all {
    match readers.get(reader) {
      | Waiting(answer) => true
      | _ => false
    },
    readers' = readers.set(reader, GaveUp),
    running' = running,
    newest' = newest, hasAccess' = hasAccess, kept' = kept,
  }

  // The download is kept, leaves the running ones and answers everybody who waits, in one step (the same lock).
  action downloadEnds(download: Download): bool = all {
    readers' = READERS.mapBy(r => match readers.get(r) {
      | Waiting(answer) => if (keyOf(answer.named) == download.key) Got({ answer: answer, files: download.files }) else readers.get(r)
      | _ => readers.get(r)
    }),
    kept' = kept.union(Set({ key: download.key, files: download.files, whole: true })),
    running' = running.exclude(Set(download)),
    newest' = newest, hasAccess' = hasAccess,
  }

  // The server breaks off, is silent for too long, or sends too much. Everybody who waits is told.
  action downloadFails(download: Download): bool = all {
    readers' = READERS.mapBy(r => if (waitsFor(readers.get(r), download.key)) Failed("broken") else readers.get(r)),
    kept' = kept,
    running' = running.exclude(Set(download)),
    newest' = newest, hasAccess' = hasAccess,
  }

  action isDropped = all {
    kept != Set(),
    nondet one = kept.oneOf()
    kept' = kept.exclude(Set(one)),
    newest' = newest, hasAccess' = hasAccess, readers' = readers, running' = running,
  }

  action step = {
    nondet reader = READERS.oneOf()
    nondet claimed = COMMITS.oneOf()
    any {
      somebodyPushes,
      accessChanges(reader),
      asks(reader, claimed),
      takesJoinsOrStarts(reader),
      givesUp(reader),
      all { running != Set(), nondet download = running.oneOf() downloadEnds(download) },
      all { running != Set(), nondet download = running.oneOf() downloadFails(download) },
      isDropped,
    }
  }

  // R1: whoever gets files gets those of the commit its own server named for this very read, with access.
  val everyoneGetsWhatItsServerNamed = READERS.forall(r => match readers.get(r) {
    | Got(g) => g.files == g.answer.named and g.answer.named.server == serverOf(r) and g.answer.admitted
    | _ => true
  })

  // R2: nobody fails because somebody else gave up.
  val nobodyFailsForSomebodyElse = READERS.forall(r => readers.get(r) != Failed("stopped by somebody else"))

  // R3: one commit of one repository is not downloaded twice at the same moment.
  val oneDownloadAtATime = running.forall(a => running.forall(b => a.key == b.key implies a == b))

  // R4: a download that did not end well is not kept.
  val onlyWholeReadsAreKept = kept.forall(k => k.whole)

  // R5: nobody waits for a download that is not running.
  val nobodyIsForgotten = READERS.forall(r => match readers.get(r) {
    | Waiting(answer) => running.exists(d => d.key == keyOf(answer.named))
    | _ => true
  })

  val allRules = and {
    everyoneGetsWhatItsServerNamed,
    nobodyFailsForSomebodyElse,
    oneDownloadAtATime,
    onlyWholeReadsAreKept,
    nobodyIsForgotten,
  }

  // Two situations that must be possible, or the rules would hold for nothing.
  val nobodyEverJoins = running.forall(d => READERS.forall(r => r != d.starter implies not(waitsFor(readers.get(r), d.key))))
  val twoNeverGetTheSameFiles = not(Set(1, 2).forall(r => match readers.get(r) {
    | Got(g) => g.files.commit == 1
    | _ => false
  }))
}
