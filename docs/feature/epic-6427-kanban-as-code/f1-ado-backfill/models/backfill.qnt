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
  var commits: int
  var quiet: bool            // nothing changed in ADO or by hand since the last commit
  var idleRunCommitted: bool // a run with nothing to do made a commit

  action init = all {
    ado' = IDS.mapBy(_ => 1), snap' = IDS.mapBy(_ => 0), disk' = IDS.mapBy(_ => 0),
    repo' = IDS.mapBy(_ => 0), todo' = Set(), phase' = "idle", commits' = 0,
    quiet' = false, idleRunCommitted' = false }

  action trackerChanges = {
    nondet i = IDS.oneOf()
    nondet v = Set(0, 1, 2).oneOf()
    all { ado.get(i) != v, ado' = ado.set(i, v), quiet' = false,
      snap' = snap, disk' = disk, repo' = repo, todo' = todo, phase' = phase,
      commits' = commits, idleRunCommitted' = idleRunCommitted } }

  action handEdit = {
    nondet i = IDS.oneOf()
    all { phase == "idle", repo.get(i) != 0, disk' = disk.set(i, 9), repo' = repo.set(i, 9),
      quiet' = false, ado' = ado, snap' = snap, todo' = todo, phase' = phase,
      commits' = commits, idleRunCommitted' = idleRunCommitted } }

  // The whole tracker is read before anything is written. A read that is not complete never gets here.
  action startRun = all { phase == "idle", snap' = ado, todo' = IDS.filter(i => disk.get(i) != ado.get(i)),
    phase' = "writing", ado' = ado, disk' = disk, repo' = repo, commits' = commits,
    quiet' = quiet, idleRunCommitted' = idleRunCommitted }

  action writeOne = {
    nondet i = todo.oneOf()
    all { phase == "writing", todo != Set(), disk' = disk.set(i, snap.get(i)), todo' = todo.exclude(Set(i)),
      ado' = ado, snap' = snap, repo' = repo, phase' = phase, commits' = commits,
      quiet' = quiet, idleRunCommitted' = idleRunCommitted } }

  action finish = all { phase == "writing", todo == Set(), phase' = "idle", repo' = disk,
    commits' = if (disk != repo) commits + 1 else commits,
    idleRunCommitted' = (idleRunCommitted or (quiet and disk != repo)),
    quiet' = (ado == snap), ado' = ado, snap' = snap, disk' = disk, todo' = todo }

  action crash = all { phase == "writing", phase' = "idle", todo' = Set(), ado' = ado, snap' = snap,
    disk' = disk, repo' = repo, commits' = commits, quiet' = quiet, idleRunCommitted' = idleRunCommitted }

  action step = any { trackerChanges, handEdit, startRun, writeOne, finish, crash }

  // Right after a run finishes undisturbed, the commit is exactly the tracker: hand edits and removed items are gone.
  val committedIsTracker = quiet implies repo == ado
  // A run with nothing to do makes no commit.
  val idleRunIsSilent = not(idleRunCommitted)
  // A run that stopped halfway never reaches the commit: every commit holds one complete read or a hand edit.
  val noHalfRunCommitted = (phase == "writing" and todo == Set()) implies disk == snap
  val safe = committedIsTracker and idleRunIsSilent and noHalfRunCommitted
  // Must be violated: shows that the model does reach a quiet state after a commit.
  val neverQuiet = not(quiet and commits > 1)
}
