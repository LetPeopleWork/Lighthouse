// Reads of card repositories that share a download or a kept read (F2-S5, Story #6980).
//
// The question: when several readers want the same commit, does each of them get what its own server named, and does
// nobody fail because of somebody else, who gave up or whose token the server refuses?
//
// A reader first asks its own server for the newest commit, with its own address and token. Only then does it take a
// kept read, join a download that is running, or start one. These three are one step (one lock).
// Server 2 is a hostile one: it may name any commit, also one that it does not have.
//
// Readers 1 and 2 use connections to server 1, with the same token or with two. A running download is joined only by readers
// with the same token, because the reason of a failure may belong to the token. A kept read is for everybody the server admits.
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
    | Failed({ why: str, token: int })

  type Download = { starter: int, token: int, key: Key, files: Key }

  pure val READERS = Set(1, 2, 3)
  pure val COMMITS = Set(1, 2)

  // Readers 1 and 2 use connections to server 1, reader 3 one to server 2.
  pure def serverOf(reader: int): int = if (reader == 3) 2 else 1

  // What a kept read is found by.
  pure def keyOf(named: Key): Key = named

  // Stands for "no token has to do with this failure".
  pure val NOBODYS = 0

  var newest: int
  // The token of each reader, and whether its server admits that token.
  var tokens: int -> int
  var hasAccess: int -> bool
  var readers: int -> Reader
  var running: Set[Download]
  var kept: Set[{ key: Key, files: Key, whole: bool }]

  // What a running download is joined by: the key, and the token.
  def joins(reader: int, named: Key, download: Download): bool =
    keyOf(named) == download.key and tokens.get(reader) == download.token

  def waitsFor(reader: int, download: Download): bool = match readers.get(reader) {
    | Waiting(answer) => joins(reader, answer.named, download)
    | _ => false
  }

  action init = {
    nondet tokenOfTwo = Set(1, 2).oneOf()
    all {
      newest' = 1,
      tokens' = Map(1 -> 1, 2 -> tokenOfTwo, 3 -> 3),
      hasAccess' = READERS.mapBy(r => true),
      readers' = READERS.mapBy(r => Away),
      running' = Set(),
      kept' = Set(),
    }
  }

  action somebodyPushes = all {
    newest < 2,
    newest' = newest + 1, tokens' = tokens,
    hasAccess' = hasAccess, readers' = readers, running' = running, kept' = kept,
  }

  action accessChanges(token: int): bool = all {
    hasAccess' = hasAccess.set(token, not(hasAccess.get(token))),
    tokens' = tokens, newest' = newest, readers' = readers, running' = running, kept' = kept,
  }

  // The server names its newest commit, or refuses.
  action asks(reader: int, claimed: int): bool = all {
    match readers.get(reader) {
      | Waiting(answer) => false
      | Told(answer) => false
      | _ => true
    },
    readers' = readers.set(reader,
      if (not(hasAccess.get(tokens.get(reader)))) Failed({ why: "refused", token: tokens.get(reader) })
      else Told({
        named: { server: serverOf(reader), commit: if (serverOf(reader) == 2) claimed else newest },
        admitted: hasAccess.get(tokens.get(reader))
      })),
    tokens' = tokens, newest' = newest, hasAccess' = hasAccess, running' = running, kept' = kept,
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
      running' = if (found != Set() or running.exists(d => joins(reader, answer.named, d))) running
        else running.union(Set({ starter: reader, token: tokens.get(reader), key: key, files: answer.named })),
      tokens' = tokens, newest' = newest, hasAccess' = hasAccess, kept' = kept,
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
    tokens' = tokens, newest' = newest, hasAccess' = hasAccess, kept' = kept,
  }

  // The download is kept, leaves the running ones and answers everybody who waits, in one step (the same lock).
  action downloadEnds(download: Download): bool = all {
    readers' = READERS.mapBy(r => match readers.get(r) {
      | Waiting(answer) => if (waitsFor(r, download)) Got({ answer: answer, files: download.files }) else readers.get(r)
      | _ => readers.get(r)
    }),
    kept' = kept.union(Set({ key: download.key, files: download.files, whole: true })),
    running' = running.exclude(Set(download)),
    tokens' = tokens, newest' = newest, hasAccess' = hasAccess,
  }

  // The server breaks off, is silent for too long, or sends too much (nobody's token), or it refuses the token in the
  // middle. Everybody who waits is told.
  action downloadFails(download: Download, token: int): bool = all {
    readers' = READERS.mapBy(r => if (waitsFor(r, download)) Failed({ why: "broken", token: token }) else readers.get(r)),
    kept' = kept,
    running' = running.exclude(Set(download)),
    tokens' = tokens, newest' = newest, hasAccess' = hasAccess,
  }

  action isDropped = all {
    kept != Set(),
    nondet one = kept.oneOf()
    kept' = kept.exclude(Set(one)),
    tokens' = tokens, newest' = newest, hasAccess' = hasAccess, readers' = readers, running' = running,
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
      all { running != Set(), nondet download = running.oneOf() downloadFails(download, NOBODYS) },
      all { running != Set(), nondet download = running.oneOf() downloadFails(download, download.token) },
      isDropped,
    }
  }

  // R1: whoever gets files gets those of the commit its own server named for this very read, with access.
  val everyoneGetsWhatItsServerNamed = READERS.forall(r => match readers.get(r) {
    | Got(g) => g.files == g.answer.named and g.answer.named.server == serverOf(r) and g.answer.admitted
    | _ => true
  })

  // R2: nobody fails because somebody else gave up.
  val nobodyFailsForSomebodyElse = READERS.forall(r => match readers.get(r) {
    | Failed(f) => f.why != "stopped by somebody else"
    | _ => true
  })

  // R3: one commit of one repository is not downloaded twice at the same moment with the same token.
  val oneDownloadAtATime = running.forall(a => running.forall(b => (a.key == b.key and a.token == b.token) implies a == b))

  // R4: a download that did not end well is not kept.
  val onlyWholeReadsAreKept = kept.forall(k => k.whole)

  // R5: nobody waits for a download that is not running.
  val nobodyIsForgotten = READERS.forall(r => match readers.get(r) {
    | Waiting(answer) => running.exists(d => waitsFor(r, d))
    | _ => true
  })

  // R6: a reason that belongs to a token is told only to a reader with that token.
  val everyReasonIsOnesOwn = READERS.forall(r => match readers.get(r) {
    | Failed(f) => f.token == NOBODYS or f.token == tokens.get(r)
    | _ => true
  })

  val allRules = and {
    everyoneGetsWhatItsServerNamed,
    nobodyFailsForSomebodyElse,
    oneDownloadAtATime,
    onlyWholeReadsAreKept,
    nobodyIsForgotten,
    everyReasonIsOnesOwn,
  }

  // Three situations that must be possible, or the rules would hold for nothing.
  val nobodyEverJoins = running.forall(d => READERS.forall(r => r != d.starter implies not(waitsFor(r, d))))
  val twoNeverGetTheSameFiles = not(Set(1, 2).forall(r => match readers.get(r) {
    | Got(g) => g.files.commit == 1
    | _ => false
  }))
  val twoTokensNeverDownloadAtOnce = running.forall(a => running.forall(b => a.key == b.key implies a.token == b.token))
}
