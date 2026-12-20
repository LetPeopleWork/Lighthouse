# Architecture brief: story\-6922\-active\-work\-on\-any\-level

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
Paradigm object_oriented (repository evidence: classes with injected ports under Services/Implementation and Modules/Forecasting/Application). Decision owners: UpperItemOutlooks (Forecasting.Application) owns the walk below an item and which items sit right above the Teams; FeatureListActiveWork (Work Items list read) owns which listed item a Team is at work under today and which of those Teams the reader may see; Feature keeps owning its FeatureWork and ReferenceId. No decision about one item moves into the controller, FeatureListRows or the frontend.
```

#### D2

```text
One walk, one owner: IUpperItemOutlookReader gains ItemsRightAboveTheTeamsBelowEach(IReadOnlyList<Feature> itemsAsLoaded), answered by UpperItemOutlooks.BelowThe (BFS, seen-set, ChildrenOf batched per depth) via ItemsBelow.RightAboveTheTeamsUnder. It returns, for each given item above the Teams, the distinct items right above the Teams anywhere below it; an item right above the Teams, or held by no unit, is absent from the answer. The level is decided by the structure (Feature.IsAboveTheItemsOfLeafUnits over StructureRead.IsRightAboveTheLeaf), never by a level number, as LeafUnitsWorkingOnEach does. No second walk is written in FeatureListActiveWork, the controller or the frontend.
```

#### D3

```text
Activity rule (D3): a listed item is active when some Team T and some item R that T holds work on (R is the item itself when it is right above the Teams, else an item from the walk below it) have R's reference id among T's in-progress references today (ITeamMetricsService.GetInProgressFeatureReferences, unchanged). A reference id of length 0 is never matched and its item is never named. A Team is named once per item however many paths or duplicate links reach it. The item right above the Teams keeps today's check: its entries are today's (involved Teams, in-progress references intersected with the listed reference ids).
```

#### D4

```text
Wire (additive): FeatureListDto.ActiveWork keeps its shape {teamId, featureReferenceIds}; for an item above the Teams, the Team's featureReferenceIds also carry that item's reference id when the Team is at work below it, so the frontend rule stays 'Teams whose featureReferenceIds contain the row'. A new array FeatureListDto.ActiveThroughUnreadableTeams (JSON activeThroughUnreadableTeams) holds the reference ids of listed items that are in progress through at least one Team the reader may not read; it holds reference ids of items the reader already sees and no Team id or name (D2/D4). FeatureListRead gains the same list as a trailing optional member so existing construction sites compile. Old clients ignore the new array.
```

#### D5

```text
Readability (D2): all involved Teams, those right above and those found below, are read once with GetReadableTeamIdsAsync (the existing call, one batch). Unreadable Teams are dropped from ActiveWork exactly as today and instead mark the reference id in ActiveThroughUnreadableTeams, at every level including level 2. An item active only through unreadable Teams therefore shows active with no names.
```

#### D6

```text
Team names for deep Teams need no new source: UpperUnitFeatureList filters ActiveWork by upperUnit.involvedTeams, and the unit's involvedTeams is already the union of the Teams below all of its items at any depth (UpperUnitEndpoints.Get -> LeafUnitsWorkingOnTheItemsOf, same walk). A readable Team named in ActiveWork is therefore in involvedTeams.
```

#### D7

```text
Frontend words (D1): ActiveWorkIndicator reads the terminology rendered inside UpperUnitFeatureList's TerminologyOverride (FEATURE = the level's item word) and the Team plural (TERMINOLOGY_KEYS.TEAMS), and keeps today's sentences with those words: 'This {item} is actively being worked on by: {links}', 'No {teams} are currently working on this {item}', and, new for D4, 'This {item} is actively being worked on.' for active without readable Teams. The grid takes an optional predicate isActiveThroughUnreadableTeams(feature) fed from featureList.data.activeThroughUnreadableTeams; the Active Work column value is teams.length>0 or that predicate. The Team's own list does not pass it and is unchanged. The tests assert the sentences fixed in D1/D4.
```

#### D8

```text
Loading and failure look: unchanged and inherited. The column renders from the same list answer (featureList.data) as every other column, so it shows the list's existing loading and could-not-load looks and never a stale or invented idle hourglass; no new fetch, request or state. Context map (ADR-270): touches Work Items (list read) reading Forecasting's Contracts (existing legal edge Work Items -> Forecasting) and Flow metrics (in-progress references, read only); no new concept, term, domain event or edge, so ADR-270 and ARCHITECTURE.md need no change. UI surface (ADR-271): the item list tab of a unit page, existing; no move.
```

#### D9

```text
Claims and checkers: Quint (model/active_walk.qnt, quint run and quint verify) covers the walk on arbitrary parent links with cycles: it never revisits an item, finds only reachable items and, when it ends, exactly the reachable set, so the verdict equals an independent fixpoint. Type strength: C# nominal types, no proof assistant; construction is centralised in UpperItemOutlooks and FeatureListActiveWork, predicates are not proved. Property testing: one broad property over generated item forests. TLA+/TLC and Agda are not needed: no concurrency or protocol claim, the walk is a synchronous finite read.
```

### Constraints

#### K1

```text
Bounds: parent links, depth and item counts are unbounded by authority (any number of levels, any tree size); the design adds no bound. The walk is batched, one ChildrenOf query per depth, and loads full rows (known cost); on levels above 2 it runs once more per list read than the list's own outlook walk; on level 2 the reader answers without any ChildrenOf read. Narrower than authority: none. In-progress semantics and work item states are unchanged (scope out).
```

#### K2

```text
Known edge kept: a reference id stored on two items is matched by reference id, so a Team in progress on 'X' is attributed to every item carrying 'X' that the Team holds work on (today's behaviour at level 2, not widened). Docs prose and screenshots are deferred to the joint Epic 6455 + 6349 finalize (maintainer 2026-12-20); no usage-data event (D5).
```

#### K3

```text
D1 (maintainer 2026-12-20): keep today's tooltip sentences; only the words become configurable (item word of the level, Team-level word).
```

#### K4

```text
D2/D4 (maintainer 2026-12-20): an item active only through Teams the reader may not see shows active; the tooltip lists only readable Teams and, when none, reads 'This {item word} is actively being worked on.'
```

#### K5

```text
D3 (maintainer 2026-12-20): the Team always decides; an item on any level is active when some Team has a work item in progress anywhere below it; no unit in between decides on its own.
```

#### K6

```text
D5 (maintainer 2026-12-20): no usage-data event; no platform risk.
```

### Reuse

BelowThe

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/UpperItemOutlooks\.cs\:115

Reuse

```text
The only any-depth, cycle-safe, per-depth batched walk below an item; LeafUnitsWorkingOnTheItemsOf and OutlookOfEach already call it. The new reader method calls it and ItemsBelow.RightAboveTheTeamsUnder.
```

IUpperItemOutlookReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/IUpperItemOutlookReader\.cs\:22

Extend

```text
Already the published port for Teams working below items. LeafUnitsWorkingOnEach returns Team ids only, not the items whose reference ids a Team has in progress, so it cannot decide in-progress. One added method beside it.
```

FeatureListActiveWork

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/FeatureListActiveWork\.cs\:16

Extend

```text
Existing owner of which Team is at work under which listed item and of the readability filter; a second class would decide the same fact twice.
```

ActiveWorkIndicator

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/ActiveWorkIndicator\.tsx\:27

Extend

```text
Owns the indicator and its tooltip sentences; gains terminology words and the active-without-names sentence.
```

LeafUnitAtWork

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/LeafUnitAtWork\.cs\:4

Reuse

```text
The wire carrier {Team, reference ids} fits the new rule unchanged; no second carrier.
```

IsAboveTheItemsOfLeafUnits

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs\:123

Reuse

```text
The structural test for an item above the Teams (no level-number branch).
```

### Impact

interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/IUpperItemOutlookReader\.cs\:22

Changed

```text
One method added; the only implementer is UpperItemOutlooks, test doubles of the interface get the method (compile-time).
```

### Agreement

None.

### Not applicable

None.

### Boundaries

```text
Application-service port IFeatureListService.ForUpperUnitAsync(user, upperUnitId) (read; the HTTP list endpoint is its driving adapter); frontend: UpperUnitFeatureList reading the list answer
```

#### Driven ports

```text
IUpperItemOutlookReader.ItemsRightAboveTheTeamsBelowEach (Forecasting Contracts, driven by UpperItemOutlooks over IFeatureWorkReader.ChildrenOf)
```

```text
ITeamMetricsService.GetInProgressFeatureReferences (Flow metrics Contracts, unchanged)
```

```text
IRbacAdministrationService.GetReadableTeamIdsAsync (unchanged)
```

```text
IUnitReader.AllTeams (unchanged)
```

```text
Work Items list read (FeatureListActiveWork) -> Forecasting Contracts and Flow metrics Contracts and Access; Forecasting.Application -> Work Items Contracts (IFeatureWorkReader); frontend column -> list answer. Nothing points back.
```

#### Failures

##### B1

```text
The walk or the metrics read fails for the list read
```

Refusal

```text
The list request fails as a whole; the unit page shows its existing could-not-load look and retry, never an idle hourglass
```

### Observations

```text
Per listed item: whether it is active, which readable Teams are named for it (ActiveWork entries whose featureReferenceIds contain its reference id), and whether it is active through a Team the reader may not read (its reference id in activeThroughUnreadableTeams)
```

FeatureListDto \{ActiveWork\: \[\{teamId\, featureReferenceIds\}\]\, ActiveThroughUnreadableTeams\: \[referenceId\]\}

```text
Which Team in progress below it, how deep it is, how many Teams are hidden, and a hidden Team's id or name; two items with the same reference id.
```

```text
The tooltip text and aria label of an Active Work cell, and the idle/active icon, for a given team list, hidden flag and terminology
```

rendered text in ActiveWorkIndicator

```text
Which links order the Teams come in beyond the list order; hidden Teams.
```

### Equality

the two observations above

```text
Two list answers are equal when, for every listed reference id, the set of readable Team ids naming it and its membership in activeThroughUnreadableTeams agree; array order and the Teams' extra reference ids for other rows are not observed.
```

### Constructors

ItemsRightAboveTheTeamsBelowEach

Task\<IReadOnlyDictionary\<int\, IReadOnlyList\<Feature\>\>\>\(IReadOnlyList\<Feature\> itemsAsLoaded\)

FeatureListActiveWork\.Of

Task\<ActiveWorkRead\>\(ClaimsPrincipal user\, IReadOnlyCollection\<Feature\> features\, CancellationToken ct\)\; ActiveWorkRead \= nested record \(IReadOnlyList\<LeafUnitAtWork\> Teams\, IReadOnlyList\<string\> ActiveThroughUnreadableTeams\)

### Laws

#### L1

```text
Walk: for any parent links over items on any levels (cycles, a reference id stored twice, a child held by another unit, items without reference id, fanout 0 to 4, depth 0 to 6), ItemsRightAboveTheTeamsBelowEach ends, lists each item right above the Teams below an item exactly once, and equals the independent reachable set from the item's children (Quint: noRevisit, seenIsReachable, endedIsComplete).
```

Invariant

Application

UpperItemOutlooks

##### Treatment

Broad

###### Generator

```text
Seeded random item forests over 2 to 5 levels from the existing generated-tree pattern, plus links forced into cycles, duplicate reference ids, cross-unit children and empty reference ids
```

at most 8 trees of at most 40 items\, fixed seed\, case count that keeps the class under the default per\-test budget

fixed seed constant printed in every failure message\; failing tree printed

###### Must include

```text
a cycle
```

```text
a duplicate reference id
```

```text
a child held by another unit
```

```text
an item without reference id
```

6

```text
No library: on failure the test re-runs the failing tree, dropping one item at a time until the assertion stops failing, and prints the smallest tree
```

```text
A plain fixpoint over the generated parent map written in the test, not the walk
```

```text
Drop the seen-set (loops or double counts) or stop the walk at depth one (misses deep items)
```

##### Evidence

docs\/feature\/story\-6922\-active\-work\-on\-any\-level\/model\/active\_walk\.qnt

#### L2

```text
Verdict: an item is shown active iff some Team that holds work on an item right above the Teams in its subtree (itself at level 2) has that item's reference id in progress today; the Teams named for it are exactly the readable such Teams, each once; an item active only through hidden Teams is active, named by no Team and appears in activeThroughUnreadableTeams; no hidden Team id appears anywhere in the answer.
```

Invariant

Application

FeatureListActiveWork

##### Treatment

Broad

###### Generator

```text
Same forests, plus a random in-progress reference set per Team and a random hidden-Team set
```

same as the walk property\; one in\-progress set per Team\, at most 6 Teams

fixed seed constant printed in every failure message

###### Must include

```text
an item active only through a hidden Team
```

```text
an item active through a readable and a hidden Team
```

```text
an item with nothing in progress below it
```

6

```text
Same drop-one-item re-run as the walk property
```

```text
The expected set computed in the test from the generated forest and the generated in-progress and hidden sets by brute-force reachability
```

```text
Name a hidden Team, keep today's one-level check, or let an item active only through hidden Teams show idle
```

##### Evidence

docs\/feature\/story\-6922\-active\-work\-on\-any\-level\/model\/active\_walk\.qnt

#### L3

```text
Level-2 unchanged: for an item right above the Teams, ActiveWork entries are today's (involved Teams, in-progress references intersected with the listed reference ids), except an unreadable Team now marks the reference id in activeThroughUnreadableTeams instead of vanishing.
```

Invariant

Application

FeatureListActiveWork

##### Treatment

Finite

###### Cases

```text
Existing FeatureListServiceTest rows (readable Team in progress; no Team in progress gives an empty reference list) keep passing unchanged
```

```text
A level-2 item whose only in-progress Team is unreadable is active without names
```

```text
A finite set of named cases; the broad law over generated forests covers the rest
```

##### Evidence

None.

#### L4

```text
Words: the indicator renders today's three sentences with the item word and the Team plural from the terminology in scope, and the idle/active icon follows teams non-empty or the unreadable-Teams flag.
```

Invariant

Adapter

ActiveWorkIndicator

##### Treatment

Finite

###### Cases

```text
teams [Atlas, Borealis], item word 'Epic': 'This epic is actively being worked on by: Atlas, Borealis' with links
```

```text
no teams, not flagged, Team plural 'Squads', item word 'Epic': 'No squads are currently working on this epic' and the hourglass
```

```text
no readable teams, flagged: 'This epic is actively being worked on.', no list, the active icon
```

```text
A finite set of named cases; the broad law over generated forests covers the rest
```

##### Evidence

None.

### Refuted

None.

### Claims

#### C1

```text
A hidden Team is never named or identified in the list answer; an item active through hidden Teams alone still shows active
```

```text
Disclosing a Team the reader may not read, or showing an item idle that is being worked on
```

FeatureListActiveWork

```text
ClaimsPrincipal and the listed items as loaded; Team ids from FeatureWork
```

FeatureListActiveWork\.Of

UpperUnitFeatureList\.getActiveWorkTeams

```text
FeatureListDto.activeWork has only readable teamIds; activeThroughUnreadableTeams has reference ids only
```

```text
Another endpoint returning FeatureListRead.ActiveWork unfiltered: none found (FeatureListRows.Of is the only mapper); the unit page's involvedTeams has its own readable filter (UpperUnitEndpoints.Get), unchanged
```

### States

Excluded

```text
ActiveThroughUnreadableTeams holding a Team id or name: the member type is a list of reference-id strings
```

FeatureListActiveWork

Excluded

```text
A level-number branch deciding which items are checked at one level versus walked: the structure decides
```

UpperItemOutlooks

Admitted

```text
Parent links with cycles, repeated links, an item held by several units, a child held by another unit, items with empty reference id
```

UpperItemOutlooks

Unknown

```text
A reference id stored on two items of one Team's work, so an in-progress reference is attributed to both (today's level-2 behaviour); a Team's in-progress reference matching an item the Team holds no work on is excluded by the rule
```

maintainer \(known edge\, accepted by keeping today\'s rule\)

### Models

Quint

docs\/feature\/story\-6922\-active\-work\-on\-any\-level\/model\/active\_walk\.qnt

##### Properties

noRevisit

Invariant

```text
the frontier is always inside the seen set
```

UpperItemOutlooks\.BelowThe

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/UpperItemOutlooks\.cs\:115

seenIsReachable

Invariant

```text
every seen item is reachable from the root
```

UpperItemOutlooks\.BelowThe

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/UpperItemOutlooks\.cs\:115

endedIsComplete

Invariant

```text
when the walk has ended the seen set equals the reachable set and the activity verdict equals the reference fixpoint
```

ItemsRightAboveTheTeamsBelowEach

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/UpperItemOutlooks\.cs\:115

##### Atoms

State

seen

seen \(HashSet\<int\> in BelowThe\)

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/UpperItemOutlooks\.cs\:119

None.

State

frontier

frontier \(List\<int\> in BelowThe\)

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/UpperItemOutlooks\.cs\:118

None.

Action

walk

one pass of the while loop in BelowThe

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/UpperItemOutlooks\.cs\:121

None.

State

atWork

Feature\.FeatureWork team ids with reference ids in progress \(FeatureListActiveWork\)

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/FeatureListActiveWork\.cs\:27

None.

State

links

IFeatureWorkReader\.ChildrenOf \(parent links\)

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/IFeatureWorkReader\.cs\:13

None.

##### Assumptions

```text
Five items, any parent relation, one root, one right-above-Teams set; the breadth-first step reads the children of the frontier and keeps the unseen ones
```

```text
Team readability, in-progress states and ChildrenOf batching are not modelled
```

##### Mutants

###### N1

```text
step never records the fresh items in seen: endedIsComplete fails (killed by quint run --invariant, counterexample found)
```

###### Kills

None.

### Closure

```text
walk below an item
```

Safety

Pass

DesignedNotBuilt

```text
Quint noRevisit, seenIsReachable and endedIsComplete: quint run found no violation and quint verify (apalache, 7 steps) found none; the mutant dropping the seen update violates endedIsComplete
```

##### Evidence

docs\/feature\/story\-6922\-active\-work\-on\-any\-level\/model\/active\_walk\.qnt

```text
active item on any level
```

Inhabitation

Pass

DesignedNotBuilt

```text
Input: items on any level with a Team in progress on an item right above the Teams below them. Constructor: FeatureListActiveWork.Of from ItemsRightAboveTheTeamsBelowEach. Consumer: FeatureListRows.Of -> FeatureListDto -> UpperUnitFeatureList -> ActiveWorkIndicator. The walk reaches a level-3 item with an in-progress level-2 item in the scenario of slice S1.
```

##### Evidence

None.

```text
list answer to the unit page cell
```

PublicReachability

Pass

DesignedNotBuilt

```text
IFeatureListService.ForUpperUnitAsync -> FeatureListRows.Of -> GET unit list endpoint -> useFeatureList -> getActiveWorkTeams and isActiveThroughUnreadableTeams -> createActiveWorkColumn; every hop exists today except the added members; no cycle.
```

##### Evidence

None.

```text
walk and verdict
```

Liveness

Pass

DesignedNotBuilt

```text
No liveness claim: the walk is a synchronous finite read; each pass either adds an unseen item from a finite set or ends. Safety, not progress under fairness, is the claim; no fairness assumption is used.
```

##### Evidence

None.

### Risks

#### Y1

Stressor

```text
Assumption: parent links form a forest
```

```text
The list answers and the walk ends
```

```text
A cycle's items are each visited once
```

```text
A loop, a double-counted Team, an exception
```

```text
Items on a cycle are active by any in-progress item on it; no check names the cycle to the reader
```

UpperItemOutlooks

#### Y2

Stressor

```text
Assumption: the reader may read every Team
```

```text
Items active through hidden Teams show active
```

```text
No names
```

```text
A hidden Team id or name in the answer; an idle hourglass for active work
```

```text
The reader can infer some hidden Team works there (maintainer D2/D4 accepted)
```

FeatureListActiveWork

#### Y3

Stressor

```text
Assumption: trees are small enough to load full rows per depth
```

```text
The unit page answers
```

```text
Slower list read on large trees above level 2
```

```text
Per-item queries (N+1)
```

```text
Full rows loaded per depth, a second walk per list read; improve by sharing the outlook walk if the list read measures slow
```

UpperItemOutlooks

#### Y4

Bypass

```text
A caller reading FeatureListRead.ActiveWork without the new list
```

```text
Level-2 and Team-list answers
```

```text
None
```

```text
A second endpoint exposing Team ids of hidden Teams
```

```text
FeatureListRows.Of is the only mapper; the Team's own list keeps passing no flag
```

FeatureListRows

#### Y5

SinglePointOfFailure

```text
Second stressor set walked over the finished design: the structure read (StructureRead) is unavailable, a Team's metrics read throws, the walk's ChildrenOf read times out
```

```text
The unit page's other columns
```

```text
The list read fails as it does today (the list's could-not-load look)
```

```text
A partial list shown as complete, an item shown idle because the read failed
```

```text
Walkthrough only, not executed; failure is the whole list's failure, the owner is the list read
```

FeatureListService

### Architectural tests

None.

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/IUpperItemOutlookReader\.cs

Extend

```text
ItemsRightAboveTheTeamsBelowEach
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/UpperItemOutlooks\.cs

Extend

```text
implements it over BelowThe and RightAboveTheTeamsUnder
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/FeatureListActiveWork\.cs

Extend

```text
walk-aware active work, readable and unreadable Teams, nested ActiveWorkRead
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/FeatureListService\.cs

Extend

```text
passes both parts on
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/FeatureListRead\.cs

Extend

```text
ActiveThroughUnreadableTeams
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListDto\.cs

Extend

```text
ActiveThroughUnreadableTeams
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeatureListRows\.cs

Extend

```text
maps it
```

Lighthouse\.Frontend\/src\/models\/FeatureList\.ts

Extend

```text
schema and interface
```

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/ActiveWorkIndicator\.tsx

Extend

```text
terminology words and active-without-names sentence
```

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/columns\.tsx

Extend

```text
predicate in the Active Work column
```

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/types\.ts

Extend

```text
optional predicate prop
```

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/FeatureListDataGrid\.tsx

Extend

```text
threads the predicate
```

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.tsx

Extend

```text
feeds the predicate from the list answer
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/ActiveWorkOnAnyLevelTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~ActiveWorkOnAnyLevelTest --logger trx;LogFileName=active-work-any-level.trx
pnpm --dir Lighthouse.Frontend exec vitest run src/components/Common/FeatureListDataGrid/ActiveWorkIndicator.test.tsx src/pages/Units/Detail/UpperUnitFeatureList.activeWork.test.tsx
```

#### Supports

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/ActiveWorkIndicator\.test\.tsx

Lighthouse\.Frontend\/src\/tests\/FeatureListTestKit\.tsx

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.activeWork\.test\.tsx

None.

None.

#### Public oracle

```text
Backend: with Teams Atlas (readable) and Hidden (not readable), a level-3 unit whose items I1..I5 sit over level-2 items with Atlas or Hidden in progress on some level-2 item (I1: Atlas in progress two levels down; I2: only Hidden in progress; I3: Atlas and Hidden; I4: Teams hold the work but nothing in progress; I5: a level-2 child held by another unit that Atlas works on), plus a parent cycle, a reference id stored twice and an item without reference id, read through IFeatureListService.ForUpperUnitAsync mapped by FeatureListRows.Of (the application-service port of the unit page). Frontend: render UpperUnitFeatureList with that answer, item word 'Epic' and Team plural 'Squads', and hover each cell.
```

```text
I1 names Atlas only, once; I2 is in activeThroughUnreadableTeams with no Team naming it; I3 names Atlas and is in the unreadable list too; I4 and the item without reference id are in neither list; I5 names Atlas; the walk ends on the cycle; no Team id of Hidden appears in the answer; the level-2 items answer as before. Tooltips: 'This epic is actively being worked on by: Atlas' (a link), 'This epic is actively being worked on.' for I2 with no list, 'No squads are currently working on this epic' with the hourglass for I4; the Active Work column sorts active items first.
```

```text
Keep the one-level check (I1, I3 and I5 show idle); name the Hidden Team (I2 shows a name); drop the seen-set (the cycle loops or Atlas is named twice); read the item without a reference id as active; hard-code 'feature' and 'teams' in the sentences.
```

##### Promises

P1

P2

P3

P4

#### Prefactoring

None.

#### Records

##### Decisions

```text
Expensive host tests (decided now, no timings needed): FastWithManyFeatures Slice04OneListPerOwnerScenarios (on HostUsersStillToMove) asserts the Teams working on level-2 items through TheTeamsWorkingOn; this slice changes the subject it asserts. The crafter moves its active-work rows to the new port-level oracle ActiveWorkOnAnyLevelTest (level-2 rows kept as a case there, in their own test commit) and takes the line off HostUsersStillToMove only if no other row of the class needs the host; otherwise leaves the class and says which rows keep it. FeatureListServiceTest and FeatureListRowsTest stay unit-level and keep their rows; the six acceptance classes that construct FeatureListActiveWork by hand compile unchanged.
```

```text
The slice is judged in one short review: one walk method, one list-read change, one column change; no split (the words are the same promise P2 on the same cell).
```

##### Constraints

None.

##### Reuse

FeatureListService

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/FeatureListService\.cs\:44

Extend

```text
The one caller of FeatureListActiveWork.Of; passes the new part on. No other service owns the list read.
```

FeatureListRead

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/FeatureListRead\.cs\:19

Extend

```text
The record one list read hands to FeatureListRows; a trailing optional member beside ActiveWork.
```

FeatureListDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListDto\.cs\:15

Extend

```text
The one list answer; the new array sits beside ActiveWork.
```

FeatureListRows

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeatureListRows\.cs\:28

Extend

```text
The only mapper of ActiveWork.
```

FeatureListSchema

Lighthouse\.Frontend\/src\/models\/FeatureList\.ts\:10

Extend

```text
The one zod schema of the list answer.
```

createActiveWorkColumn

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/columns\.tsx\:197

Extend

```text
Owns the column's value and cell.
```

getActiveWorkTeams

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/types\.ts\:53

Extend

```text
The grid's prop type; the optional predicate sits beside it.
```

getActiveWorkTeams

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/FeatureListDataGrid\.tsx\:118

Extend

```text
Builds the column from the prop; threads the predicate.
```

getActiveWorkTeams

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.tsx\:110

Extend

```text
Feeds the grid from the list answer; its Team names already come from upperUnit.involvedTeams at any depth.
```

##### Impact

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/FeatureListActiveWork\.cs\:16

Changed

```text
Gains optional IUpperItemOutlookReader? (null keeps today's one-level answer so the seven test constructions with four arguments compile and keep their meaning) and returns a nested ActiveWorkRead; FeatureListService is its only caller. Program.cs AddScoped<FeatureListActiveWork> resolves the registered reader.
```

interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/IUpperItemOutlookReader\.cs\:22

Changed

```text
One method added; UpperItemOutlooks is the only implementer; Mock<IUpperItemOutlookReader> users compile unchanged.
```

record

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/FeatureListRead\.cs\:19

Changed

```text
Trailing optional member ActiveThroughUnreadableTeams; positional constructions in FeatureListRowsTest and others stay valid.
```

dto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListDto\.cs\:15

Changed

```text
Additive ActiveThroughUnreadableTeams list of reference ids, mapped in FeatureListRows.Of.
```

mapper

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeatureListRows\.cs\:28

Changed

```text
Maps the new list; the only mapper of ActiveWork.
```

service

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/FeatureListService\.cs\:44

Changed

```text
Takes ActiveWorkRead from activeWork.Of and passes both parts into FeatureListRead.
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/UpperItemOutlooks\.cs\:52

Changed

```text
Implements the added method over BelowThe; the existing methods and their callers are untouched.
```

consumer

Lighthouse\.Frontend\/src\/models\/FeatureList\.ts\:10

Migrated

```text
Zod schema gains activeThroughUnreadableTeams with default [] so an older answer still parses; IFeatureList gains the optional field.
```

consumer

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.tsx\:110

Changed

```text
Passes isActiveThroughUnreadableTeams to the grid.
```

consumer

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/columns\.tsx\:197

Changed

```text
createActiveWorkColumn takes the optional predicate; value and cell follow it.
```

consumer

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/FeatureListDataGrid\.tsx\:118

Changed

```text
Threads the optional predicate (and its type in types.ts) to the column.
```

consumer

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/ActiveWorkIndicator\.tsx\:27

Changed

```text
Terminology words and the active-without-names sentence; the only caller is the column.
```

consumer

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/LeafUnitFeatureList\.tsx\:110

UnchangedCompatible

```text
Passes no predicate; ActiveWork for items right above the Teams is today's answer; the words come from the terminology in scope.
```

type

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/types\.ts\:53

Changed

```text
Optional prop isActiveThroughUnreadableTeams; other users of the grid pass nothing.
```

##### Agreement

FeatureListDto JSON list answer \(GET unit item list\)

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeatureListRows\.cs\:28

Producer

Migrated

```text
Adds activeThroughUnreadableTeams and puts an upper item's reference id into a Team's featureReferenceIds.
```

FeatureListDto JSON list answer \(GET unit item list\)

Lighthouse\.Frontend\/src\/models\/FeatureList\.ts\:10

Consumer

Migrated

```text
Reads the new array with a default; same deployable, same commit.
```

FeatureListDto JSON list answer \(GET unit item list\)

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/LeafUnitFeatureList\.tsx\:110

Consumer

UnchangedCompatible

```text
Ignores the new array; entries for items right above the Teams are as today.
```

IUpperItemOutlookReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/UpperItemOutlooks\.cs\:13

Producer

Migrated

```text
Implements the new method.
```

IUpperItemOutlookReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/FeatureListActiveWork\.cs\:16

Consumer

Migrated

```text
New consumer of the added method.
```

IUpperItemOutlookReader

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeatureListRows\.cs\:20

Consumer

UnchangedCompatible

```text
Uses OutlookOfEach only.
```

IUpperItemOutlookReader

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UpperUnitEndpoints\.cs\:55

Consumer

UnchangedCompatible

```text
Uses LeafUnitsWorkingOnTheItemsOf only.
```

##### Not applicable

contract_tests

```text
Producer (FeatureListRows) and consumer (FeatureListSchema in the frontend) ship in one deployable and change in the same commit; no persisted or released wire outlives the producer. The primary oracle and the frontend rows over the same answer shape cover it.
```

prefactoring

```text
Per touched file: FeatureListActiveWork.cs, FeatureListService.cs, FeatureListRead.cs, FeatureListDto.cs, FeatureListRows.cs, IUpperItemOutlookReader.cs, UpperItemOutlooks.cs each hold one top-level type (UpperItemOutlooks's ItemsBelow is its private nested helper): no move, nothing to split. ActiveWorkIndicator.tsx holds the indicator and its private TeamLinksList helper in one file, one concept: no move. columns.tsx, types.ts, FeatureList.ts, FeatureListDataGrid.tsx and UpperUnitFeatureList.tsx hold factories, one component or type groups of one schema, not several types; nothing moves. No preserving move eases the change.
```

##### Boundaries

None.

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

None.

##### Refuted

None.

##### Claims

None.

##### States

None.

##### Models

None.

##### Closure

None.

##### Risks

None.

##### Architectural tests

###### T1

```text
Work Items' list read reaches Forecasting only through its Contracts, Forecasting.Application gains no outward edge, and the Flow metrics inbound list and the Work Items stray-type lists stay as they are (no new top-level type is added: the carrier is a nested record).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsModuleBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~ModuleBoundariesArchUnitTest|FullyQualifiedName~FlowMetricsInboundApplicationArchUnitTest|FullyQualifiedName~AccessModuleBoundariesArchUnitTest
```

##### Contract tests

None.

## ADRs

None.
