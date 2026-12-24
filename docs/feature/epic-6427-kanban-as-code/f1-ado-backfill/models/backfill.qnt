// Repeated one-way backfill: ADO wins, a run may stop halfway, and people may edit cards by hand.
// A version is a number: 0 = the item does not exist, 9 = a text only a person wrote.
module backfill {
  val IDS = Set(1, 2)
  var ado: int -> int        // the tracker now
  var snap: int -> int       // what this run has read
  var disk: int -> int       // card files in the working folder
  var repo: int -> int       // card files in the last commit
  var todo: Set[int]         // cards this run still has to write
  var phase: str             // "idle" or "writing"
  var marker: bool           // a run has started writing and has not finished
  var commits: int
  var settled: bool          // nothing changed in ADO or by hand since the last finished run
  var idleRunCommitted: bool // a run with nothing to do made a commit
  var badCommit: bool        // a run committed something else than one complete read
  var personsWorkLost: bool  // a run started over uncommitted work, without a stopped run before it

  action init = all {
    ado' = IDS.mapBy(_ => 1), snap' = IDS.mapBy(_ => 0), disk' = IDS.mapBy(_ => 0), repo' = IDS.mapBy(_ => 0),
    todo' = Set(), phase' = "idle", marker' = false, commits' = 0, settled' = false,
    idleRunCommitted' = false, badCommit' = false, personsWorkLost' = false }

  action trackerChanges = {
    nondet i = IDS.oneOf()
    nondet v = Set(0, 1, 2).oneOf()
    all { ado.get(i) != v, ado' = ado.set(i, v), settled' = false,
      snap' = snap, disk' = disk, repo' = repo, todo' = todo, phase' = phase, marker' = marker, commits' = commits,
      idleRunCommitted' = idleRunCommitted, badCommit' = badCommit, personsWorkLost' = personsWorkLost } }

  action personEdits = {
    nondet i = IDS.oneOf()
    all { phase == "idle", disk.get(i) != 0, disk' = disk.set(i, 9), settled' = false,
      ado' = ado, snap' = snap, repo' = repo, todo' = todo, phase' = phase, marker' = marker, commits' = commits,
      idleRunCommitted' = idleRunCommitted, badCommit' = badCommit, personsWorkLost' = personsWorkLost } }

  action personCommits = all { phase == "idle", not(marker), disk != repo, repo' = disk, settled' = false,
    ado' = ado, snap' = snap, disk' = disk, todo' = todo, phase' = phase, marker' = marker, commits' = commits,
    idleRunCommitted' = idleRunCommitted, badCommit' = badCommit, personsWorkLost' = personsWorkLost }

  // Refuses uncommitted changes, unless they are left over from a run that stopped: those are thrown away first.
  // The whole tracker is read before anything is written. An incomplete read never gets here.
  action startRun = all { phase == "idle",
    disk == repo or marker, // GUARD
    personsWorkLost' = (personsWorkLost or (disk != repo and not(marker))),
    snap' = ado, disk' = repo, todo' = IDS.filter(i => repo.get(i) != ado.get(i)), phase' = "writing", marker' = true,
    ado' = ado, repo' = repo, commits' = commits, settled' = settled,
    idleRunCommitted' = idleRunCommitted, badCommit' = badCommit }

  action writeOne = {
    nondet i = todo.oneOf()
    all { phase == "writing", todo != Set(), disk' = disk.set(i, snap.get(i)), todo' = todo.exclude(Set(i)),
      ado' = ado, snap' = snap, repo' = repo, phase' = phase, marker' = marker, commits' = commits, settled' = settled,
      idleRunCommitted' = idleRunCommitted, badCommit' = badCommit, personsWorkLost' = personsWorkLost } }

  action finish = all { phase == "writing",
    todo == Set(), // COMPLETE
    phase' = "idle", marker' = false, repo' = disk,
    commits' = if (disk != repo) commits + 1 else commits,
    badCommit' = (badCommit or disk != snap),
    idleRunCommitted' = (idleRunCommitted or (settled and disk != repo)),
    settled' = (ado == snap), ado' = ado, snap' = snap, disk' = disk, todo' = todo,
    personsWorkLost' = personsWorkLost }

  action stops = all { phase == "writing", phase' = "idle", todo' = Set(),
    ado' = ado, snap' = snap, disk' = disk, repo' = repo, marker' = marker, commits' = commits, settled' = settled,
    idleRunCommitted' = idleRunCommitted, badCommit' = badCommit, personsWorkLost' = personsWorkLost }

  action step = any { trackerChanges, personEdits, personCommits, startRun, writeOne, finish, stops }

  val cardsAreTheTracker = settled implies repo == ado
  val idleRunIsSilent = not(idleRunCommitted)
  val everyCommitIsComplete = not(badCommit)
  val personsWorkIsKept = not(personsWorkLost)
  val safe = and { cardsAreTheTracker, idleRunIsSilent, everyCommitIsComplete, personsWorkIsKept }

  // Must be violated, or the rules above hold only because nothing happens.
  val neverSettles = not(settled and commits > 1)
  val neverRecovers = not(marker and phase == "idle" and commits > 0 and disk != repo)
}
