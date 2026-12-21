// A new connection's starting types: the fixed proposal per tracker and place, and the one-shot write that
// stores the admin's chosen lists only while nothing is stored for the connection.
module starting_types {
  type Tracker = Jira | Ado | ServiceNow | Linear | Csv

  // place 1 is the leaf level, 2 the level right above it, 3 and up are the higher levels
  pure def proposed(t: Tracker, place: int): Set[str] =
    match t {
      | Jira => if (place == 1) Set("Story", "Bug") else if (place == 2) Set("Epic") else Set()
      | Ado => if (place == 1) Set("User Story", "Bug") else if (place == 2) Set("Feature") else Set()
      | ServiceNow => if (place == 1) Set("Incident") else Set()
      | Linear => Set()
      | Csv => Set()
    }

  pure val trackers = Set(Jira, Ado, ServiceNow, Linear, Csv)
  pure val places = 1.to(4)

  // one connection: nothing stored yet, or the lists stored, written by the wizard or by an admin edit
  type Writer = NoOne | Wizard | Admin
  var stored: Writer
  var wizardWrites: int
  var adminEdited: bool

  action init = all { stored' = NoOne, wizardWrites' = 0, adminEdited' = false }

  // the guard: the wizard write is taken only against the version "nothing stored"
  action wizardWrite = all {
    stored == NoOne,
    stored' = Wizard,
    wizardWrites' = wizardWrites + 1,
    adminEdited' = adminEdited,
  }
  action adminEdit = all {
    stored' = Admin,
    wizardWrites' = wizardWrites,
    adminEdited' = true,
  }
  // a second wizard write, such as a retry or a second tab, after something is stored
  action wizardWriteAgain = all {
    stored != NoOne,
    stored' = stored,
    wizardWrites' = wizardWrites,
    adminEdited' = adminEdited,
  }
  action step = any { wizardWrite, adminEdit, wizardWriteAgain }

  // the wizard never replaces what an admin stored, and writes at most once
  // once an admin edit happened, the stored lists are never the wizard's again
  val AdminEditsSurvive = not(adminEdited and stored == Wizard)
  val WizardWritesAtMostOnce = wizardWrites <= 1
  // a tracker above the leaf proposes nothing but the level right above; the leaf of a typed tracker is never empty
  val ProposalShape =
    trackers.forall(t => places.forall(p => p <= 2 or proposed(t, p) == Set()))
  val TypedLeafNotEmpty =
    Set(Jira, Ado, ServiceNow).forall(t => proposed(t, 1) != Set())
  val ServiceNowAboveLeafEmpty = places.forall(p => p == 1 or proposed(ServiceNow, p) == Set())
  val UntypedTrackersEmpty = places.forall(p => proposed(Linear, p) == Set() and proposed(Csv, p) == Set())
  val Safe = AdminEditsSurvive and WizardWritesAtMostOnce and ProposalShape and TypedLeafNotEmpty and ServiceNowAboveLeafEmpty and UntypedTrackersEmpty
}
