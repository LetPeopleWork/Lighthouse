# Acceptance brief: epic\-6474\-c\-levels\-in\-organization

## Slices

### S1

##### Covers

P1

```text
The application has started and level 1 was renamed Squad, Squads, Task, Tasks; the levels are read as GET levels answers them.
```

```text
Two levels in ordinal order: level 1 Squad, Squads, Task, Tasks; level 2 Portfolio, Portfolios, Feature, Features.
```

```text
Any signed-in user gets the levels in the organization's own words.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LevelsShownTest\.cs

The\_levels\_read\_in\_their\_order\_with\_the\_words\_the\_organisation\_gave\_them

```text
The levels controller is missing or not open to every signed-in user; this read sits below the route.
```

###### Obligations

None.

##### Covers

P1

```text
The levels are read before the start-up step has built them.
```

```text
The read says the levels are not built, not an empty list of levels.
```

```text
The Levels box can show its failure look instead of an organization with no levels.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LevelsShownTest\.cs

Before\_the\_levels\_are\_built\_the\_read\_says\_they\_are\_not\_built\_rather\_than\_answering\_no\_levels

```text
The controller maps not built to 200 with no levels instead of 503 levels-not-built.
```

###### Obligations

None.

##### Covers

P1

```text
100 seeded cases: both levels renamed with generated names of letters, digits, spaces and accented letters, and each of the eight Terminology rows left empty or holding another word; the first case leaves all rows empty.
```

```text
Terminology answers every one of the eight structure words exactly as the levels name it, and the levels hold the given names.
```

```text
Every screen shows the words the levels hold, also where the Terminology row is empty.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LevelsShownTest\.cs

Terminology\_answers\_each\_structure\_word\_as\_the\_levels\_name\_it

```text
Terminology answers from the level only for rows that hold a value outside the generated domain, such as names longer than 40 characters.
```

###### Obligations



##### Covers

P1

```text
Look up the Organization tab at the address terminology and at its earlier address configuration.
```

```text
The tab is labelled Structure & terms, keeps its address and its test id, and the earlier address still opens it.
```

```text
The person finds levels and terms on one tab named Structure & terms, with every old link still working.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.test\.tsx

Structure \& terms tab is the Organization tab that was called Terminology\, at the same address

```text
A second tab named Structure & terms is added while the old Terminology tab stays; the lookup by address would then still find the old one and fail, so it is caught.
```

###### Obligations

None.

##### Covers

P1

```text
Open Structure & terms while the levels answer level 1 Squad, Squads, Task, Tasks and level 2 Portfolio, Portfolios, Feature, Features, and Terminology holds its default words.
```

```text
Your organization has two levels. One row per level: 1, Squad · Squads, Task · Tasks, Where the work is done; 2, Portfolio · Portfolios, Feature · Features, Groups the level below. No Team · Teams, no Edit, no types column; the box sits above the Terminology list.
```

```text
The person sees the structure Lighthouse holds in their own words, read-only.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.test\.tsx

Structure \& terms tab shows the two levels in the words the levels hold\, read\-only\, above the Terminology list

```text
Rows listed with level 2 first; the order of rows is not promised, so it is accepted.
```

###### Obligations

None.

##### Covers

P1

```text
Open Structure & terms while the levels never answer.
```

```text
A spinner shows, the box is dimmed, no unit or item names and no failure message show.
```

```text
On a slow connection the person sees the box loading, never seeded or stale names as if loaded.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.test\.tsx

Structure \& terms tab dims the Levels box under a spinner and shows no names while the levels are on their way

```text
The dimmed element is another element on the tab rather than the Levels box; the check finds any element at the loading opacity.
```

###### Obligations

None.

##### Covers

P1

```text
Open Structure & terms while the levels fail once, then press Try again, after which they answer the two levels.
```

```text
Could not load the levels. with a Try again button and no names or two-levels sentence; after Try again the two levels show and the failure message is gone, the levels having been asked twice.
```

```text
A failed load never looks like an organization without levels, and Try again recovers.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.test\.tsx

Structure \& terms tab says the levels could not be loaded\, never no levels\, and Try again loads them

```text
Try again reloads the whole page instead of asking the levels again; the second ask is still counted.
```

###### Obligations

None.

##### Covers

P1

```text
The existing architecture rule runs over every type of the backend after the slice.
```

```text
New types of the slice stay in their Organisation set-up layers.
```

```text
The structure stays owned by Organisation set-up, so later level changes land in one place.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs

OrganisationSetupModuleBoundariesArchUnitTest

```text
A type placed in a namespace the rule does not scan.
```

###### Obligations


##### Covers

P1

```text
The existing architecture rule runs over every type of the backend after the slice.
```

```text
Any domain event lives in the contracts of the context that publishes it.
```

```text
The structure stays owned by Organisation set-up, so later level changes land in one place.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DomainEventsLiveWithTheirPublisherArchUnitTest\.cs

DomainEventsLiveWithTheirPublisherArchUnitTest

```text
An event declared outside any module namespace the rule scans.
```

###### Obligations


##### Covers

P1

```text
The existing architecture rule runs over every type of the backend after the slice.
```

```text
No repository or database context is reached outside the module adapters.
```

```text
The structure stays owned by Organisation set-up, so later level changes land in one place.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs

RepositoryLeakRatchetArchUnitTest

```text
A database context reached through a type the ratchet already allows.
```

###### Obligations


##### Covers

P1

```text
The existing architecture rule runs over every type of the backend after the slice.
```

```text
Usage events stay name-only and go through the usage-data seam.
```

```text
The structure stays owned by Organisation set-up, so later level changes land in one place.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/UsageDataPayloadPurityTest\.cs

UsageDataPayloadPurityTest

```text
A usage event sent by a path the purity test does not scan.
```

###### Obligations


##### Covers

P1

```text
After the application has started, a signed-in viewer who is no admin asks GET levels under the latest and the v1 API.
```

```text
200 with a JSON list of two levels in ordinal order, keys Team and Portfolio, each carrying level, ordinal, unitSingular, unitPlural, itemSingular and itemPlural, named Team · Teams / Work Item · Work Items and Portfolio · Portfolios / Feature · Features.
```

```text
Any signed-in user, not only an admin, can read the levels the box shows.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/LevelsWireContractTest\.cs

A\_signed\_in\_user\_who\_is\_no\_admin\_reads\_the\_two\_levels\_in\_their\_order

```text
The route answers the seeded words while a renamed level holds others; the renamed words are pinned one layer below, at the read the route translates.
```

###### Obligations

None.

##### Covers

P1

```text
A signed-out caller asks GET levels.
```

```text
401 or 403; the levels are not given out.
```

```text
Only signed-in users read the organization's structure.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/LevelsWireContractTest\.cs

A\_signed\_out\_caller\_is\_turned\_away

```text
The route answers 403 instead of 401; either is accepted as a refusal.
```

###### Obligations

None.

##### Covers

P1

```text
A signed-in viewer asks GET levels before the start-up step has built the levels.
```

```text
503 with the problem code levels-not-built, never 200 with an empty list.
```

```text
Before the upgrade has built the levels, the Levels box shows its failure look instead of an organization without levels.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/LevelsWireContractTest\.cs

Before\_the\_levels\_are\_built\_the\_read\_is\_answered\_503\_levels\_not\_built

```text
The problem message does not say that the start-up step builds the levels; only the status and code are pinned.
```

###### Obligations

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
As a signed-in user I open Organization and see the tab named 'Structure & terms' (no longer 'Terminology'), with a Levels box above the Terminology list saying 'Your organization has two levels.'
```

```text
An oracle on the box text does not see tab naming, order of box versus list, or what a non-admin user sees.
```

None.

None.

None.

#### E2

##### Promises

P1

```text
Each level row shows its number, unit (singular · plural), item (singular · plural) in my configured words, and 'Where the work is done' for level 1 or 'Groups the level below' for level 2; there is no types column and, for a read-only viewer, no Edit.
```

```text
Does not see custom terminology renders, or that words stay the configured ones rather than defaults.
```

None.

None.

None.

#### E3

##### Promises

P1

```text
While levels load the box is dimmed under a small spinner and shows no level names; if loading fails it reads 'Could not load the levels.' with a Try again that works.
```

```text
Does not see a slow connection showing stale or empty-looking names, or that Try again actually recovers.
```

None.

None.

None.

#### E4

##### Promises

P1

```text
Any signed-in user, not only admins, can read the levels from GET /api/latest/levels.
```

```text
Does not see access for a non-admin, non-premium user or an unauthenticated refusal.
```

None.

None.

None.

#### E5

##### Promises

P2

```text
A System Admin sees an 'After the upgrade' box on Structure & terms above Levels; a unit reading no item types gives a line naming unit and connection with a button to that unit's settings, which disappears by itself once a type is ticked and has no dismiss.
```

```text
Does not see the line leaving after ticking a type in the real settings, or lack of a Dismiss control.
```

None.

None.

None.

#### E6

##### Promises

P2

```text
A type that sits on both levels of a connection gives the line 'On {connection}, {type} is a {work item} type and a {feature} type...' in configured words; Dismiss hides it for all admins, not just me.
```

```text
Does not see a second admin's view after dismiss, or exact wording with renamed terms.
```

None.

None.

None.

#### E7

##### Promises

P2

```text
With no lines, or while loading, there is no box; if the notes fail to load a single line reads 'Could not load the upgrade notes.' with Try again; non-admin users never see the box.
```

```text
Does not see a non-admin session, or the loading look versus an empty box.
```

None.

None.

None.

#### E8

##### Promises

P3

```text
A Premium System Admin clicks Edit on a level row, gets a 'Rename level N' dialog with unit and item singular and plural; one save publishes one LevelRenamed and every screen then shows the new words.
```

```text
Does not see screens beyond the Levels box adopting the words, or exactly one event per save.
```

None.

None.

None.

#### E9

##### Promises

P3

```text
In the rename dialog an empty field disables Save with 'Needs a name'; a failed save keeps the dialog open showing 'Could not save. Try again.'
```

```text
Does not see whether typed input survives the failed save.
```

None.

None.

None.

#### E10

##### Promises

P3

```text
On the free tier Edit is disabled with the same Premium explanation the Terminology list shows; users who are not System Admins see no Edit at all.
```

```text
Does not see explanation text parity with the Terminology list or role-based hiding for a Premium non-admin.
```

None.

None.

None.

#### E11

##### Promises

P3

```text
The Terminology list no longer lists Team(s), Work Item(s), Portfolio(s), Feature(s); PUT /terminology refuses those eight terms; level names are written via PUT /levels/{id}/names, requiring Premium and System Admin.
```

```text
Does not see direct API refusal for each of the eight terms, or refusal for non-admin and free-tier callers on the levels endpoint.
```

None.

None.

None.

#### E12

##### Promises

P4

```text
A System Admin on any licence sees Remove for level 2; while it holds Portfolios Remove is disabled with 'Delete the {n} {Portfolios} first to remove this level.' using the right count and configured word.
```

```text
Does not see free-tier admins, or count updating after deleting Portfolios.
```

None.

None.

None.

#### E13

##### Promises

P4

```text
With level 2 empty, Remove asks 'Remove the {Portfolio} level? Lighthouse then shows {Teams} only.'; cancelling changes nothing; confirming leaves the Levels box showing level 1 only.
```

```text
Does not see that cancel leaves state unchanged after reload.
```

None.

None.

None.

#### E14

##### Promises

P4

```text
After removal the box offers '+ Add a level above {Teams}', free on every licence, and using it brings back level 2 with Portfolio, Portfolios, Feature, Features.
```

```text
Does not see a free-tier add, or seeded names versus previously renamed words.
```

None.

None.

None.

#### E15

##### Promises

P4

```text
While level 2 is removed no screen offers Portfolios, Features or Deliveries, creating a Portfolio is refused, and Teams keep throughput, flow metrics and forecasts unchanged.
```

```text
Does not see every screen and navigation entry, nor numeric equality of Team metrics before and after.
```

None.

None.

None.

### Waivers

None.

## Charter

None.

## Examination

None.
