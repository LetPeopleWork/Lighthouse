# Architecture brief: story\-6784\-s08\-f3\-delivery\-rules

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
Three immutable Models values sit beside Delivery, each built only through a refusing factory: DeliveryNoteText.Of(raw), DeliveryRuleSet.Of(mode, conditions), DeliverySource.Named(key, reference). DeliveryNote, Delivery.SelectFeaturesByRule and Delivery.BindToSource accept only these values, so a note without text, a rule-based Delivery without a condition and a source-bound Delivery without a source cannot be made in code. A factory refusal throws the existing InvalidValueException carrying today's message; the registered InvalidValueExceptionFilter answers 400 with that plain string, exactly as the controller if did. Carriers: decision = the value (owner: its Models type); error = InvalidValueException (owner: Models, exists); HTTP answer = BadRequestObjectResult string (owner: InvalidValueExceptionFilter, exists); per-process state = none.
```
Governed slices: S1, S2, S3

#### D2

```text
Order of refusals is kept by building each value in the controller at the step where the removed check stood: note text after the archived check and before CurrentAuthorAsync on add, after MayModify on update; rule set right after the license check inside CheckRuleBasedDeliveryPrerequisites; source first inside VerifyClientSuppliedFields. Values are pure over request fields; a controller may build the same value twice (once to refuse, once to write) and no value captures state read before the save.
```
Governed slices: S1, S2, S3

#### D3

```text
Stored rows are never validated: columns RuleDefinitionJson, SourceKey, SourceReference and Text stay strings, the values are not mapped by EF, and reads keep the lenient WorkItemRuleSetJson.Deserialize and ToDto. A stored blank note, a stored zero-condition rule-based Delivery and a stored source-bound Delivery with a blank key still load, list and chart.
```
Governed slices: S1, S2, S3

#### D4

```text
Claim-to-checker map: Quint, TLA+/TLC and Agda are not applicable because each claim is a stateless total refusal over one string or list (no state machine, concurrency, fairness, temporal law, recovery); nothing is left INDETERMINATE for lack of a tool. Each claim is checked by finite NUnit boundary rows through the public controller action plus a public-surface shape test; no generated property test (finite rule, per the host). Liveness is non-applicable for the same reason. Type strength is that of C# with no checker for predicates: construction centralised in a private-constructor value, predicate not proved; named bypasses are EF materialisation, reflection and private setters EF fills.
```
Governed slices: S1, S2, S3

#### D5

```text
Rejected: refusing inside WorkItemRuleSet (shared with teams, whose empty sets are legal); a result type returned to the controller (leaves an if in the controller); a ProblemDetails body (changes the response shape); validating on load (breaks stored rows); one generic RuleSet type for Delivery and refinement (different rule, owned by another Story); keeping string overloads beside the values (leaves a path that builds the forbidden state). Chosen: smart-constructor values reusing the existing exception and filter.
```
Governed slices: S1, S2, S3

#### D6

```text
Cohesive owners (object_oriented, no catalogue of procedural smells applies): the text rule is owned by DeliveryNoteText and held by DeliveryNote; the condition rule and the mode normaliser are owned by DeliveryRuleSet and held by Delivery; the source rule is owned by DeliverySource and held by Delivery. No decision about one object's data sits in a controller or service. Parts that pay: all three (each removes a controller if and, for the rule set, the duplicate mode normaliser). Parts that do not pay: none dropped; the split of KernelCatalogue.cs in S1 is only the per-file layout step and moves no behaviour.
```
Governed slices: S1, S2, S3

### Constraints

#### K1

```text
Behaviour-free: every route, status, message text, body shape (plain string), order of refusals, stored row, column, DTO and screen stays; no migration; EF model unchanged (ef-model-unchanged probe).
```
Governed slices: S1, S2, S3

#### K2

```text
Input bounds carried from authority: note text has no maximum length and is trimmed before the blank test; source key and reference are refused only when null or empty, a whitespace-only value is accepted as today; rule conditions have no count limit and no value-length limit in create (MaxRules 20 and MaxValueLength 500 live only in the schema DTO and are deliberately not added); mode is any string, equal to or case-insensitively gives or, anything else gives and, version is the constant WorkItemRuleSet.SchemaVersion. No deviation from today's bounds.
```
Governed slices: S1, S2, S3

#### K3

```text
Unchanged and out of scope: name-required, future-date, license 403, 404, 503 and 409 checks; Delivery.Rename; the free-tier cap; the RBAC scope check stays first; Models values see no API DTO (the controller maps request fields to WorkItemRuleCondition and strings); InvalidValueException, InvalidValuesException and InvalidValueExceptionFilter are reused unchanged and the filter's own behaviour is already tested.
```
Governed slices: S1, S2, S3

#### K4

```text
No load changes: no read path, query or include changes, so the FastWithManyFeatures classes are not owed. Default test budgets apply; every oracle is a fast-lane test with no web host and no container; no derogation requested. Code facts were read with ctx_search and grep because code-fact is forbidden here.
```
Governed slices: S1, S2, S3

### Reuse

InvalidValueException

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/InvalidValueException\.cs\:4

Reuse

```text
Already the one exception for a value refused when built; message is the HTTP text. A second exception would duplicate the fact.
```

InvalidValueExceptionFilter

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Filters\/InvalidValueExceptionFilter\.cs\:11

Reuse

```text
Already registered at Program.cs:300 and already answers BadRequestObjectResult with the plain message; no new filter or registration.
```

WorkItemRuleSetJson

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkItemRules\/WorkItemRuleSetJson\.cs\:14

Reuse

```text
Serialises the rule set exactly as the controller does today; the stored JSON stays byte-identical.
```

### Impact

None.

### Agreement

None.

### Not applicable

contract_tests

```text
Producer and consumer of every touched contract change in one deployable and one commit (controller, Models, tests); the HTTP answer and the stored columns are covered by the slice oracles and the EF model probe, so a separate contract test adds nothing.
```

### Boundaries

```text
DeliveriesController.CreateDelivery and UpdateDelivery, DeliveryNotesController.AddNote and UpdateNote, called outside the web host with InvalidValueExceptionFilter applied as the host applies it
```

#### Driven ports

```text
LighthouseAppContext DeliveryNotes and Deliveries, IDeliveryRepository, IUserProfile lookup (CurrentAuthorAsync), IDeliverySourceResolver, ILicenseService: all unchanged
```

```text
API depends on Models; Models values depend on Models.WorkItemRules and on nothing in API; InvalidValueExceptionFilter in API depends on Models.InvalidValueException; no Models type sees a DTO
```

#### Failures

None.

### Observations

```text
A factory call returns the value or throws InvalidValueException whose Message is the exact HTTP text; a controller action returns BadRequestObjectResult(string) through the filter or the normal answer
```

value or InvalidValueException\; ActionResult

```text
which controller step threw (order is pinned by separate rows); the trimmed-away whitespace of an accepted note
```

### Equality

all three values

```text
Equal when the normalised content is equal: trimmed text; normalised mode plus the ordered condition list; key plus reference. Representation (record or class) is not observed.
```

### Constructors

None.

### Laws

None.

### Refuted

None.

### Claims

None.

### States

Admitted

```text
A note with non-blank trimmed text; a rule set with at least one condition; a source naming a non-empty key and non-empty reference
```

DeliveryNoteText\, DeliveryRuleSet\, DeliverySource

Excluded

```text
A note whose text is blank, a rule-based Delivery with zero conditions and a source-bound Delivery with a null or empty key or reference, when built by code through the value-taking members
```

DeliveryNoteText\, DeliveryRuleSet\, DeliverySource

Unknown

```text
Stored rows from before the rules (blank note, zero-condition rule-based Delivery, blank source key) that EF materialises without the values; they stay readable and are not repaired
```

Promises context \(stored data\)\, no migration

### Models

None.

### Closure

None.

### Risks

#### Y1

Stressor

```text
Assumption: stored data already satisfies the rules; negated: a stored blank note, empty rule JSON or blank source key exists
```

```text
The row loads, lists, charts and is read by ToDto and DeliveryRuleService unchanged
```

```text
A later edit of that row is refused when it is saved with the same blank
```

```text
Validation on load, a 500 on read, a repaired or deleted row
```

```text
Stored invalid rows persist until a user edits them
```

Promises context\; crafter keeps lenient reads\, oracle pins loading

#### Y2

Bypass

```text
EF materialisation, reflection and the private setters EF fills can build a DeliveryNote or Delivery the factories would refuse
```

```text
Every code path that writes goes through Write, Edit, SelectFeaturesByRule(DeliveryRuleSet) and BindToSource(DeliverySource)
```

```text
EF reads of stored rows
```

```text
Any public member that accepts a raw blank string for the three facts
```

```text
Reflection and EF remain open by design
```

Crafter keeps public surface value\-only\; slice shape tests pin it

#### Y3

Bypass

```text
A caller outside the MVC pipeline (DemoDataService, tests) sees a raw InvalidValueException instead of a 400
```

```text
Demo data builds fixed valid values and seeds as before
```

```text
Exception in a non-HTTP caller
```

```text
A silent success with a forbidden state
```

```text
Any new non-HTTP caller must build valid values
```

Crafter \(DemoDataService edit in S2\)

#### Y4

SinglePointOfFailure

```text
InvalidValueExceptionFilter is the only translation of the refusal into HTTP 400; if it were unregistered the answer would be 500
```

```text
400 with the plain message
```

```text
None
```

```text
A 500 for a blank note, empty rule set or blank source
```

```text
Registration at Program.cs:300 is relied on, exercised by the existing filter test and by each oracle applying the filter
```

Existing InvalidValueExceptionFilter tests

#### Y5

Stressor

```text
Second stressor set (walked over the finished design): request body null, Rules null, Mode null, SourceKey null; concurrent edit of the same note or Delivery; whitespace-only source; update that releases from a source with blank source fields
```

```text
Null body or field is refused like blank with the same text; a refused request writes nothing and moves no version token; releasing from a source never reads the source fields
```

```text
None
```

```text
A refusal after Unbind or after a profile write; a refused update that moves the concurrency token
```

```text
Concurrent saves are decided by the existing concurrency token, not by this change
```

Slice oracles S1 to S3

### Architectural tests

#### T1

```text
Every top-level Models type (the three new values included) has a catalogue row with its owner and blockers measured from the compiled code; the catalogue is an inline list compared both ways
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogueArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~KernelCatalogueArchUnitTest
```

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/DeliveryNoteText\.cs

Create

```text
The value
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/DeliveryNote\.cs

Extend

```text
Write, Edit, private setters
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveryNotesController\.cs

Extend

```text
Build the value; drop two ifs
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs

Extend

```text
New row; type split
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelStanding\.cs

Create

```text
Prefactoring split
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelBlocker\.cs

Create

```text
Prefactoring split
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/CatalogueRow\.cs

Create

```text
Prefactoring split
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryNotesControllerTest\.cs

Extend

```text
Delete the two refusal rows now proven by the oracle
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryNoteAuthorshipTest\.cs

Extend

```text
Build notes through DeliveryNote.Write
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryNoteTextRefusalTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~DeliveryNoteTextRefusalTest
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~DeliveryNotesControllerTest|FullyQualifiedName~DeliveryNoteAuthorshipTest|FullyQualifiedName~KernelCatalogueArchUnitTest|FullyQualifiedName~PromisesMembershipArchUnitTest|FullyQualifiedName~InvalidValueExceptionFilter
pwsh Lighthouse.Backend/Test-Fast.ps1
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Call DeliveryNotesController.AddNote and UpdateNote (author edits own note) with text null, empty, spaces and tab/CR/LF/NBSP, through InvalidValueExceptionFilter, on in-memory EF with no host; also: blank text on an archived Delivery, blank update by a non-author, blank update of a missing note, a stored note with blank text read through GetNotes, and a text of two-spaces-padded words
```

```text
Each blank case answers BadRequestObjectResult with value A note needs some text.; refused add leaves zero notes and zero profiles; refused edit leaves Text and LastEditedAt; archived gives 409, non-author 403, missing note 404 before the text check; the stored blank note is listed; the padded text is stored trimmed; DeliveryNote has no public Text setter
```

```text
A mutant without Trim accepts spaces; a mutant that looks up the author before the text creates a profile on a refused add; a mutant that checks text before MayModify answers 400 instead of 403; a public Text setter fails the shape row
```

##### Promises

P1

P4

#### Prefactoring

```text
L2 move in its own commit before the behaviour change, naming the follow-up (adding the DeliveryNoteText row): KernelCatalogue.cs holds KernelStanding, KernelBlocker, CatalogueRow and KernelCatalogue (not variants of one sum type), so split-now: each of KernelStanding, KernelBlocker and CatalogueRow goes to its own file of that name beside KernelCatalogue.cs, KernelCatalogue stays. Other touched files each hold one top-level type (DeliveryNote.cs, DeliveryNotesController.cs, DeliveryNotesControllerTest.cs, DeliveryNoteAuthorshipTest.cs), not-applicable: nothing to move.
```

```text
Every catalogue row, enum member and the record shape; KernelCatalogueArchUnitTest results identical before and after
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogueArchUnitTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~KernelCatalogueArchUnitTest
```

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

DeliveryNoteText

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/DeliveryNoteText\.cs\:1

CreateNew

```text
No type owns the note-text rule: it lives only as two controller ifs (DeliveryNotesController.cs:60 and :107). DeliveryNote cannot own it alone because the trim-then-refuse must happen before the author lookup, so the value is built first.
```

DeliveryNote

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/DeliveryNote\.cs\:3

Extend

```text
Owns the note: adds Write(deliveryId, text, createdAt, author) and Edit(text, at) taking DeliveryNoteText; setters become private (EF still fills them). The only creator is DeliveryNotesController.cs:68.
```

DeliveryNotesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveryNotesController\.cs\:60

Extend

```text
Drops the two Trim-and-BadRequest ifs; builds DeliveryNoteText.Of at the same steps.
```

KernelCatalogue

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs\:70

Extend

```text
The inline ratchet baseline owns every Models type row; the slice adds its new value row.
```

KernelStanding

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs\:4

Extend

```text
Moved unchanged to its own file by the prefactoring step; no second definition.
```

KernelBlocker

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs\:14

Extend

```text
Moved unchanged to its own file by the prefactoring step.
```

CatalogueRow

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs\:52

Extend

```text
Moved unchanged to its own file by the prefactoring step.
```

DeliveryNotesControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryNotesControllerTest\.cs\:22

Extend

```text
Existing controller test class: its two blank-text rows are deleted, the rest stays.
```

DeliveryNoteAuthorshipTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryNoteAuthorshipTest\.cs\:25

Extend

```text
Existing class: GivenNote builds through DeliveryNote.Write.
```

KernelStanding

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelStanding\.cs\:1

CreateNew

```text
Per-file layout move of the existing type, unchanged; the owner stays the catalogue, only its file changes.
```

KernelBlocker

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelBlocker\.cs\:1

CreateNew

```text
Per-file layout move of the existing type, unchanged; the owner stays the catalogue, only its file changes.
```

CatalogueRow

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/CatalogueRow\.cs\:1

CreateNew

```text
Per-file layout move of the existing type, unchanged; the owner stays the catalogue, only its file changes.
```

##### Impact

production\-model

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/DeliveryNote\.cs\:3

Changed

```text
Text and the other fields get private setters; Write and Edit added; column mapping untouched.
```

production\-controller

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveryNotesController\.cs\:60

Changed

```text
Two blank-text ifs replaced by the value; order kept (text before CurrentAuthorAsync on add, after MayModify on update).
```

production\-value

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/DeliveryNoteText\.cs\:1

Changed

```text
New file with the refusing factory; the only reader is DeliveryNote.Write and Edit.
```

test\-row

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryNotesControllerTest\.cs\:252

Changed

```text
AddNote_WithoutAnyText and UpdateNote_EmptyingTheText assert a returned BadRequestObjectResult; the action now throws and the filter answers, so the two rows move to the new oracle (value level plus filter) and are deleted here.
```

test\-support

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryNoteAuthorshipTest\.cs\:245

Migrated

```text
GivenNote builds new DeliveryNote with an initializer; it builds through DeliveryNote.Write with DeliveryNoteText.Of instead.
```

ratchet\-baseline

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs\:152

Changed

```text
Adds row DeliveryNoteText, Promises, Held, HeldBy (reached by the stored DeliveryNote). The InvalidValueException row (:238) may gain Shared once Promises types use it: the KernelCatalogueArchUnitTest failure names the measured blockers, apply exactly those.
```

ratchet\-membership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesMembershipArchUnitTest\.cs\:92

UnchangedCompatible

```text
DeliveryNoteText is reached by the stored DeliveryNote that stays in Models, so it is not admitted and ModelsTypesThatMove is unchanged; the optional TestCase rows are not needed.
```

ef\-model

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:656

UnchangedCompatible

```text
Convention mapping reads private setters; columns and both migration snapshots unchanged.
```

wire\-consumer

Lighthouse\.Frontend\/src\/services\/Api\/DeliveryService\.ts\:1

UnchangedCompatible

```text
Same route, status and 400 plain-string text.
```

host\-guard\-list

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs\:68

UnchangedCompatible

```text
DeliveryNotesControllerTest and DeliveryNoteAuthorshipTest are not on the list (they start no host); nothing comes off it.
```

test\-support\-split

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs\:4

Changed

```text
KernelStanding moves unchanged to Architecture/KernelStanding.cs.
```

test\-support\-split

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs\:14

Changed

```text
KernelBlocker moves unchanged to Architecture/KernelBlocker.cs.
```

test\-support\-split

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs\:52

Changed

```text
CatalogueRow moves unchanged to Architecture/CatalogueRow.cs; same namespace, so every user of the three types compiles unchanged.
```

test\-support\-split

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelStanding\.cs\:1

Changed

```text
New file holding the moved KernelStanding, same namespace.
```

test\-support\-split

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelBlocker\.cs\:1

Changed

```text
New file holding the moved KernelBlocker, same namespace.
```

test\-support\-split

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/CatalogueRow\.cs\:1

Changed

```text
New file holding the moved CatalogueRow, same namespace.
```

##### Agreement

Blank note text on add or edit answers 400 with the plain string\: A note needs some text\.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveryNotesController\.cs\:60

Producer

Migrated

```text
Now produced by DeliveryNoteText through the filter; same status and text.
```

Blank note text on add or edit answers 400 with the plain string\: A note needs some text\.

Lighthouse\.Frontend\/src\/services\/Api\/DeliveryService\.ts\:1

Consumer

UnchangedCompatible

```text
Displays the 400 text; nothing changes.
```

DeliveryNote table columns and EF mapping

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/DeliveryNote\.cs\:3

Producer

UnchangedCompatible

```text
Same properties and types; only setter accessibility changes.
```

DeliveryNote table columns and EF mapping

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:656

Consumer

UnchangedCompatible

```text
Reads and writes the same columns.
```

##### Not applicable

contract_tests

```text
Same deployable and commit for producer and consumer; the wire answer is pinned by this slice oracle.
```

##### Boundaries

```text
DeliveryNotesController.AddNote(deliveryId, DeliveryNoteRequest) and UpdateNote(deliveryId, noteId, DeliveryNoteRequest) through InvalidValueExceptionFilter, no host
```

###### Driven ports

```text
LighthouseAppContext.DeliveryNotes, current-user profile lookup (CurrentAuthorAsync), ILighthouseClock
```

```text
DeliveryNotesController -> DeliveryNote.Write/Edit -> DeliveryNoteText (Models); DeliveryNoteText depends on nothing
```

###### Failures

####### B3

```text
Note text null, empty or whitespace-only on add or edit
```

Refusal

```text
400 with the plain string A note needs some text.; nothing saved
```

##### Observations

```text
DeliveryNoteText.Text equals the trimmed input; DeliveryNote.Text after Write or Edit equals it
```

string

```text
inner whitespace is kept; leading and trailing whitespace of the input
```

##### Equality

None.

##### Constructors

DeliveryNoteText\.Of

Of\(string\? raw\) \-\> DeliveryNoteText\; trims raw\, refuses null or blank with InvalidValueException\(A note needs some text\.\)

##### Laws

###### L10

```text
DeliveryNoteText.Of refuses null and every whitespace-only string with the exact text A note needs some text. and accepts any other text, stored trimmed
```

Invariant

Domain

DeliveryNoteText

###### Treatment

Finite

###### Cases

```text
null -> refused
```

```text
empty string -> refused
```

```text
single space -> refused
```

```text
tab, CR, LF and NBSP mix -> refused
```

```text
a -> a
```

```text
  a b  -> a b
```

```text
Finite rule: a handful of boundary rows covers it; a generated property adds no distinct failure.
```

###### Evidence

None.

###### L11

```text
A refused add leaves nothing behind: no DeliveryNote row and no profile created by CurrentAuthorAsync; a refused edit leaves Text and LastEditedAt as they were
```

Invariant

Application

DeliveryNotesController

###### Treatment

Finite

###### Cases

```text
add with blank text -> 400, zero notes, zero profiles
```

```text
edit by the author with blank text -> 400, note unchanged
```

```text
Two stateful rows through the real action on in-memory EF.
```

###### Evidence

None.

###### L12

```text
Order of refusals is unchanged: archived Delivery 409 precedes the text 400 on add and update; a non-author gets 403 before the text 400 on update; a missing note 404 precedes the text 400
```

Invariant

Application

DeliveryNotesController

###### Treatment

Finite

###### Cases

```text
archived plus blank -> 409
```

```text
non-author plus blank update -> 403
```

```text
missing note plus blank update -> 404
```

```text
Three ordering rows.
```

###### Evidence

None.

###### L13

```text
A stored note with blank text still loads and is listed
```

Invariant

Adapter

DeliveryNote and ToDto

###### Treatment

Finite

###### Cases

```text
blank stored text listed by GetNotes
```

```text
One row pinning lenient read.
```

###### Evidence

None.

##### Refuted

None.

##### Claims

###### C3

```text
No DeliveryNote with blank text can be created or edited by code
```

```text
A blank note shown to users or stored by a caller that forgot the controller check
```

DeliveryNoteText

```text
any string or null from the request body
```

DeliveryNoteText\.Of

DeliveryNote\.Write\, DeliveryNote\.Edit\, DeliveryNotesController

```text
400 with A note needs some text. and no row written
```

```text
EF materialisation, reflection, private setters EF fills
```

##### States

None.

##### Models

None.

##### Closure

```text
Note text refusal
```

Safety

Pass

DesignedNotBuilt

```text
Excluded state is unbuildable through the only public members (value-only Write and Edit, private setters); finite oracle rows falsify it. Typed at C# strength: predicate not proved.
```

###### Evidence

None.

```text
Note text refusal
```

Inhabitation

Pass

DesignedNotBuilt

```text
a non-blank string -> DeliveryNoteText.Of -> DeliveryNote.Write or Edit -> AddNote or UpdateNote -> 200 with the trimmed text
```

###### Evidence

None.

```text
Note text refusal
```

PublicReachability

Pass

DesignedNotBuilt

```text
DeliveryNoteRequest.Text -> DeliveryNoteText.Of in DeliveryNotesController.AddNote and UpdateNote -> InvalidValueExceptionFilter -> 400 (Program.cs:300 registration exists)
```

###### Evidence

None.

```text
Note text refusal
```

Liveness

Pass

DesignedNotBuilt

```text
Non-applicable: synchronous total function, no progress or fairness claim.
```

###### Evidence

None.

##### Risks

None.

##### Architectural tests

###### T6

```text
Public surface only takes the value: DeliveryNote has no public setter for Text and DeliveryNoteText has no public constructor
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryNoteTextRefusalTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~DeliveryNoteTextRefusalTest
```

###### T7

```text
New Models type DeliveryNoteText has a catalogue row and ModelsTypesThatMove stays as is
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogueArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~KernelCatalogueArchUnitTest|FullyQualifiedName~PromisesMembershipArchUnitTest
```

##### Contract tests

None.

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/DeliveryRuleSet\.cs

Create

```text
The value
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Delivery\.cs

Extend

```text
SelectFeaturesByRule(DeliveryRuleSet)
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs

Extend

```text
Build the value; drop the rules if and the inline normalisation
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveryRulesController\.cs

Extend

```text
Use DeliveryRuleSet.ModeFor
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DemoData\/DemoDataService\.cs

Extend

```text
Seed through the value
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs

Extend

```text
New row
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs

Extend

```text
Migrate the call site
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryArchivedInvariantTest\.cs

Extend

```text
Migrate call sites
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliverySourceBindingInvariantTest\.cs

Extend

```text
Migrate call sites
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryMetricValuesProjectorTest\.cs

Extend

```text
Migrate the call site
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliverySourceSyncServiceTest\.cs

Extend

```text
Migrate the call site
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRuleSetRefusalTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~DeliveryRuleSetRefusalTest
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~DeliveriesControllerTest|FullyQualifiedName~DeliveryArchivedInvariantTest|FullyQualifiedName~DeliverySourceBindingInvariantTest|FullyQualifiedName~DeliveryMetricValuesProjectorTest|FullyQualifiedName~DeliverySourceSyncServiceTest|FullyQualifiedName~DeliveryRuleServiceApiPreservationTest|FullyQualifiedName~DemoData|FullyQualifiedName~KernelCatalogueArchUnitTest|FullyQualifiedName~PromisesMembershipArchUnitTest
pwsh Lighthouse.Backend/Test-Fast.ps1
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Call DeliveriesController.CreateDelivery and UpdateDelivery with SelectionMode RuleBased through InvalidValueExceptionFilter, no host: premium with Rules null and with an empty list; free license with no rules; empty rules with an unknown portfolio; blank name with no rules; a source-bound Delivery updated to rule-based with no rules; modes OR, or, and, null and xor with one rule; a stored rule-based Delivery with zero conditions read through its DTO
```

```text
Premium no rules answers 400 with At least one rule condition is required for rule-based selection; free license 403; unknown portfolio with empty rules 400; blank name answers Name is required; the bound Delivery stays bound with the same version token; stored RuleDefinitionJson equals the old hand-built serialisation with normalised mode; the stored zero-condition Delivery loads; Delivery has no string-taking SelectFeaturesByRule
```

```text
A mutant that checks rules before the license answers 400 on free; one that drops the null case answers 500 or accepts; one that normalises mode differently stores another JSON; a restored string overload fails the shape row
```

##### Promises

P2

P4

#### Prefactoring

None.

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

DeliveryRuleSet

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/DeliveryRuleSet\.cs\:1

CreateNew

```text
WorkItemRuleSet is shared by blocked rules, forecast filter and refinement Ready where an empty set is legal, so the refusal cannot live there; no Delivery type owns the one-condition rule or the mode normaliser, which exists twice (DeliveriesController.cs:661 and DeliveryRulesController.cs:97).
```

WorkItemRuleSet

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkItemRules\/WorkItemRuleSet\.cs\:3

Reuse

```text
Stays the carrier handed to IDeliveryRuleService (signature pinned by DeliveryRuleServiceApiPreservationTest) and to the JSON serialiser; DeliveryRuleSet.ToWorkItemRuleSet builds it.
```

SelectFeaturesByRule

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Delivery\.cs\:142

Extend

```text
Takes a DeliveryRuleSet instead of (json, version); serialises through WorkItemRuleSetJson with version WorkItemRuleSet.SchemaVersion, both of which every caller passes today.
```

DeliveriesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs\:743

Extend

```text
CheckRuleBasedDeliveryPrerequisites builds the rule set after the license check, replacing the Rules null-or-empty if; CreateRuleBasedDelivery builds it for the write.
```

NormaliseMode

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveryRulesController\.cs\:97

Replace

```text
Second copy of the mode normaliser; the validate endpoint calls DeliveryRuleSet.ModeFor so one type owns the fact. The endpoint still accepts empty rules.
```

DemoDataService

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DemoData\/DemoDataService\.cs\:251

Extend

```text
Seeds two rule-based Deliveries from fixed condition lists: builds DeliveryRuleSet.Of(and, conditions) in place of the serialised JSON string; data identical.
```

KernelCatalogue

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs\:70

Extend

```text
The inline ratchet baseline owns every Models type row; the slice adds its new value row.
```

DeliveriesControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs\:29

Extend

```text
Existing class: one call site migrated.
```

DeliveryArchivedInvariantTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryArchivedInvariantTest\.cs\:6

Extend

```text
Existing class: call sites migrated.
```

DeliverySourceBindingInvariantTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliverySourceBindingInvariantTest\.cs\:11

Extend

```text
Existing class: call sites migrated.
```

DeliveryMetricValuesProjectorTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryMetricValuesProjectorTest\.cs\:19

Extend

```text
Existing class: call site migrated.
```

DeliverySourceSyncServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliverySourceSyncServiceTest\.cs\:23

Extend

```text
Existing class: call site migrated.
```

##### Impact

production\-value

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/DeliveryRuleSet\.cs\:1

Changed

```text
New file: Of, ModeFor, ToWorkItemRuleSet; copies the condition list so a caller cannot alias it. ToDefinitionJson is not a public member: its only reader is Delivery, which calls WorkItemRuleSetJson.Serialize.
```

production\-model

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Delivery\.cs\:142

Changed

```text
Signature change; version constant replaces the parameter.
```

production\-controller

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs\:743

Changed

```text
Rules if replaced by the value (after the license 403, so free license with no rules stays 403); line 661 mode normalisation and rule-set construction replaced by the value.
```

production\-controller

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveryRulesController\.cs\:97

Changed

```text
NormaliseMode removed; ConvertToRuleSet keeps its output.
```

production\-seed

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DemoData\/DemoDataService\.cs\:187

Changed

```text
Two SelectFeaturesByRule calls and the two JSON builders (lines 212 to 259) use the value.
```

test\-call\-site

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs\:1978

Migrated

```text
SelectFeaturesByRule(ARuleThatMatchesNothing, SchemaVersion) gets a DeliveryRuleSet with one condition.
```

test\-call\-site

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryArchivedInvariantTest\.cs\:126

Migrated

```text
Four call sites (lines 126, 221, 327 and the case at 135) pass a one-condition DeliveryRuleSet; the refusals they pin are unchanged.
```

test\-call\-site

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliverySourceBindingInvariantTest\.cs\:359

Migrated

```text
Calls at 359 and 396 pass a one-condition DeliveryRuleSet.
```

test\-call\-site

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryMetricValuesProjectorTest\.cs\:148

Migrated

```text
One call site.
```

test\-call\-site

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliverySourceSyncServiceTest\.cs\:232

Migrated

```text
One call site.
```

ratchet\-baseline

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs\:152

Changed

```text
Adds row DeliveryRuleSet, Promises, Held, HeldBy.
```

consumer\-signature

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/IDeliveryRuleService\.cs\:7

UnchangedCompatible

```text
Still takes WorkItemRuleSet; DeliveryRuleServiceApiPreservationTest unaffected.
```

stored\-read

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryRuleService\.cs\:66

UnchangedCompatible

```text
Lenient read of RuleDefinitionJson (null or empty gives an empty set) is untouched; a stored zero-condition Delivery still loads.
```

##### Agreement

Rule\-based Delivery without a condition answers 400 with the plain string\: At least one rule condition is required for rule\-based selection

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs\:743

Producer

Migrated

```text
Now produced by DeliveryRuleSet through the filter; after the license 403, same text.
```

Rule\-based Delivery without a condition answers 400 with the plain string\: At least one rule condition is required for rule\-based selection

Lighthouse\.Frontend\/src\/services\/Api\/DeliveryService\.ts\:1

Consumer

UnchangedCompatible

```text
Displays the 400 text; unchanged.
```

Delivery\.RuleDefinitionJson content

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Delivery\.cs\:142

Producer

UnchangedCompatible

```text
Same serialiser, same Version, same normalised mode, same condition order: stored JSON byte-identical.
```

Delivery\.RuleDefinitionJson content

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryRuleService\.cs\:66

Consumer

UnchangedCompatible

```text
Reads the same JSON.
```

##### Not applicable

contract_tests

```text
Same deployable and commit for producer and consumer; wire answer and stored JSON pinned by this slice oracle.
```

prefactoring

```text
Per file: Delivery.cs, DeliveriesController.cs, DeliveryRulesController.cs, DemoDataService.cs and each migrated test file hold one top-level type, so nothing to move; KernelCatalogue.cs holds only KernelCatalogue after the S1 split.
```

##### Boundaries

```text
DeliveriesController.CreateDelivery(portfolioId, UpdateDeliveryRequest) and UpdateDelivery(deliveryId, UpdateDeliveryRequest) with SelectionMode RuleBased, through InvalidValueExceptionFilter, no host
```

###### Driven ports

```text
ILicenseService, IDeliveryRepository, IUnitReader, IDeliveryRuleService (signature unchanged), DemoDataService seeding
```

```text
DeliveriesController -> Delivery.SelectFeaturesByRule(DeliveryRuleSet) -> WorkItemRuleSetJson; DeliveryRuleSet (Models) depends on Models.WorkItemRules only; DeliveryRulesController -> DeliveryRuleSet.ModeFor
```

###### Failures

####### B1

```text
Rule-based create or update with null or zero conditions on a premium instance
```

Refusal

```text
400 plain string At least one rule condition is required for rule-based selection; nothing saved
```

##### Observations

```text
DeliveryRuleSet.ToWorkItemRuleSet gives Version SchemaVersion, the normalised Mode and the conditions in order; Delivery.RuleDefinitionJson equals WorkItemRuleSetJson.Serialize of it
```

WorkItemRuleSet\; string

```text
whether the caller mutated its own condition list afterwards
```

##### Equality

None.

##### Constructors

DeliveryRuleSet\.Of

Of\(string\? mode\, IEnumerable\<WorkItemRuleCondition\> conditions\) \-\> DeliveryRuleSet\; mode or \(case\-insensitive\) gives or\, anything else gives and\; zero conditions refused with InvalidValueException\(At least one rule condition is required for rule\-based selection\)

DeliveryRuleSet\.ModeFor

ModeFor\(string\? mode\) \-\> string \(and or or\)\; static\, the one mode normaliser

##### Laws

###### L1

```text
DeliveryRuleSet.Of refuses an empty or null condition list with the exact text and accepts one or more conditions
```

Invariant

Domain

DeliveryRuleSet

###### Treatment

Finite

###### Cases

```text
null conditions -> refused
```

```text
empty list -> refused
```

```text
one condition -> accepted
```

```text
two conditions keep their order
```

```text
Finite boundary.
```

###### Evidence

None.

###### L2

```text
Mode normalisation is as before: or in any letter case gives or; and, null, empty and any other text give and
```

Invariant

Domain

DeliveryRuleSet

###### Treatment

Finite

###### Cases

```text
OR, or, Or -> or
```

```text
and, AND, null, empty, xor -> and
```

```text
Finite boundary.
```

###### Evidence

None.

###### L3

```text
The stored JSON written by SelectFeaturesByRule(DeliveryRuleSet) equals WorkItemRuleSetJson.Serialize of the hand-built old rule set with Version SchemaVersion
```

RoundTrip

Domain

Delivery

###### Treatment

Finite

###### Cases

```text
one condition, mode and
```

```text
two conditions, mode or
```

```text
Independent oracle is the old construction written out in the test.
```

###### Evidence

None.

###### L4

```text
Order of refusals: free license with no rules is 403 (license first); premium with no rules is 400; empty rules with an unknown portfolio is 400 on create (portfolio 404 later); a name or date error on a rule-based request comes before the rules check; update releasing a source-bound Delivery to rule-based with no rules is 400 and leaves it bound and its version token unmoved
```

Invariant

Application

DeliveriesController

###### Treatment

Finite

###### Cases

```text
free plus no rules -> 403
```

```text
premium plus null rules -> 400
```

```text
premium plus empty rules plus unknown portfolio -> 400
```

```text
blank name plus no rules -> Name is required
```

```text
bound Delivery released to rules with none -> 400, still bound
```

```text
Five ordering rows.
```

###### Evidence

None.

###### L5

```text
A stored rule-based Delivery with zero conditions still loads and its DTO reads
```

Invariant

Adapter

DeliveryRuleService and the DTO projections

###### Treatment

Finite

###### Cases

```text
RuleDefinitionJson null or empty-set JSON
```

```text
One row pinning lenient read.
```

###### Evidence

None.

##### Refuted

None.

##### Claims

###### C1

```text
No rule-based Delivery with zero conditions can be made by code
```

```text
A Delivery that selects every Feature or none by accident
```

DeliveryRuleSet

```text
mode string and a condition list from the request or demo data
```

DeliveryRuleSet\.Of

Delivery\.SelectFeaturesByRule\, DeliveriesController\, DemoDataService

```text
400 with the exact text, Delivery unchanged
```

```text
EF materialisation, reflection, WorkItemRuleSet itself stays permissive for other contexts
```

##### States

None.

##### Models

None.

##### Closure

```text
Rule set refusal
```

Safety

Pass

DesignedNotBuilt

```text
SelectFeaturesByRule accepts only DeliveryRuleSet; no string overload remains; shape row and finite rows falsify it.
```

###### Evidence

None.

```text
Rule set refusal
```

Inhabitation

Pass

DesignedNotBuilt

```text
mode plus one or more conditions -> DeliveryRuleSet.Of -> SelectFeaturesByRule -> CreateDelivery or UpdateDelivery -> 200 with the same JSON; demo seeds build the same sets.
```

###### Evidence

None.

```text
Rule set refusal
```

PublicReachability

Pass

DesignedNotBuilt

```text
UpdateDeliveryRequest.Rules and Mode -> DeliveryRuleSet.Of in CheckRuleBasedDeliveryPrerequisites (create and update) -> filter -> 400
```

###### Evidence

None.

```text
Rule set refusal
```

Liveness

Pass

DesignedNotBuilt

```text
Non-applicable: synchronous total function, no progress or fairness claim.
```

###### Evidence

None.

##### Risks

None.

##### Architectural tests

###### T2

```text
Delivery exposes no member that accepts rule JSON as a string: SelectFeaturesByRule takes DeliveryRuleSet only; DeliveryRuleSet has no public constructor
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRuleSetRefusalTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~DeliveryRuleSetRefusalTest
```

###### T3

```text
New Models type DeliveryRuleSet has a catalogue row; ModelsTypesThatMove unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogueArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~KernelCatalogueArchUnitTest|FullyQualifiedName~PromisesMembershipArchUnitTest
```

##### Contract tests

None.

### S3

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/DeliverySource\.cs

Create

```text
The value
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Delivery\.cs

Extend

```text
BindToSource(DeliverySource)
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs

Extend

```text
Build the value; drop the source if
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs

Extend

```text
New row
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs

Extend

```text
Migrate BindToSource call sites
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryArchivedInvariantTest\.cs

Extend

```text
Migrate BindToSource call sites
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliverySourceBindingInvariantTest\.cs

Extend

```text
Migrate BindToSource call sites
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliverySourceSyncInvariantTest\.cs

Extend

```text
Migrate BindToSource call sites
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliverySourceUnavailableInvariantTest\.cs

Extend

```text
Migrate BindToSource call sites
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryForecastPublishingInvariantTest\.cs

Extend

```text
Migrate BindToSource call sites
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryPublishRefusalInvariantTest\.cs

Extend

```text
Migrate BindToSource call sites
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliverySourceBindingPersistenceTest\.cs

Extend

```text
Migrate BindToSource call sites
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryForecastPublishingServiceTest\.cs

Extend

```text
Migrate BindToSource call sites
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliverySourceSyncServiceTest\.cs

Extend

```text
Migrate BindToSource call sites
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourceRefusalTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~DeliverySourceRefusalTest
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~DeliveriesControllerTest|FullyQualifiedName~DeliveryArchivedInvariantTest|FullyQualifiedName~DeliverySourceBindingInvariantTest|FullyQualifiedName~DeliverySourceSyncInvariantTest|FullyQualifiedName~DeliverySourceUnavailableInvariantTest|FullyQualifiedName~DeliveryForecastPublishingInvariantTest|FullyQualifiedName~DeliveryPublishRefusalInvariantTest|FullyQualifiedName~DeliverySourceBindingPersistenceTest|FullyQualifiedName~DeliveryForecastPublishingServiceTest|FullyQualifiedName~DeliverySourceSyncServiceTest|FullyQualifiedName~KernelCatalogueArchUnitTest|FullyQualifiedName~PromisesMembershipArchUnitTest
pwsh Lighthouse.Backend/Test-Fast.ps1
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Call DeliveriesController.CreateDelivery and UpdateDelivery with SelectionMode SourceBound through InvalidValueExceptionFilter, no host, resolver mocked: null or empty key, null or empty reference, both; with a free license; with a blank name; an existing source-bound Delivery updated with a blank key; a source-bound Delivery released to manual with blank source fields; a rule-based request with blank name; a whitespace-only key and reference; a stored Delivery with a blank SourceKey read through its DTO
```

```text
Each blank case answers 400 with A source-bound delivery must name the source it follows, before the license 403 and with the resolver never called; the bound Delivery is unchanged with the same version token after a refused update; release to manual succeeds; blank name on rule-based answers Name is required; whitespace-only source passes the check as today; the stored blank-key Delivery loads; Delivery has no string-taking BindToSource
```

```text
A mutant moving the source check after the license check answers 403 on free; one running Unbind before the check leaves the Delivery released after a 400; one testing IsNullOrWhiteSpace refuses the whitespace row; a restored string overload fails the shape row
```

##### Promises

P3

P4

#### Prefactoring

None.

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

DeliverySource

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/DeliverySource\.cs\:1

CreateNew

```text
The rule lives twice, as a controller if (DeliveriesController.cs:609) and as ArgumentException guards in BindToSource (Delivery.cs:159) that would answer 500; no type owns the pair key plus reference. Not in the DeliverySources namespace: that holds tracker-side types, owned by another context.
```

BindToSource

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Delivery\.cs\:159

Extend

```text
Takes a DeliverySource; the two ThrowIfNullOrEmpty guards go because the value guarantees them; archived and already-bound refusals stay in place.
```

DeliveriesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs\:609

Extend

```text
VerifyClientSuppliedFields builds the value for the SourceBound branch and drops the IsNullOrEmpty if (name and date branch unchanged); BindDeliveryToSource builds it for the write.
```

KernelCatalogue

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs\:70

Extend

```text
The inline ratchet baseline owns every Models type row; the slice adds its new value row.
```

DeliveriesControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs\:29

Extend

```text
Existing class: call site migrated, source-message pin deleted (the oracle proves it).
```

DeliveryArchivedInvariantTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryArchivedInvariantTest\.cs\:6

Extend

```text
Existing class: call sites migrated.
```

DeliverySourceBindingInvariantTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliverySourceBindingInvariantTest\.cs\:11

Extend

```text
Existing class: call sites migrated.
```

DeliverySourceSyncInvariantTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliverySourceSyncInvariantTest\.cs\:12

Extend

```text
Existing class: call site migrated.
```

DeliverySourceUnavailableInvariantTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliverySourceUnavailableInvariantTest\.cs\:16

Extend

```text
Existing class: call site migrated.
```

DeliveryForecastPublishingInvariantTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryForecastPublishingInvariantTest\.cs\:16

Extend

```text
Existing class: call sites migrated.
```

DeliveryPublishRefusalInvariantTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryPublishRefusalInvariantTest\.cs\:17

Extend

```text
Existing class: call sites migrated.
```

DeliverySourceBindingPersistenceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliverySourceBindingPersistenceTest\.cs\:19

Extend

```text
Existing class: call sites migrated.
```

DeliveryForecastPublishingServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryForecastPublishingServiceTest\.cs\:32

Extend

```text
Existing class: call sites migrated.
```

DeliverySourceSyncServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliverySourceSyncServiceTest\.cs\:23

Extend

```text
Existing class: call site migrated.
```

##### Impact

production\-value

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/DeliverySource\.cs\:1

Changed

```text
New file with the refusing factory; the only reader is Delivery.BindToSource and the columns SourceKey and SourceReference stay strings.
```

production\-model

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Delivery\.cs\:159

Changed

```text
Signature change; remaining behaviour and exceptions unchanged.
```

production\-controller

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs\:609

Changed

```text
Source branch of VerifyClientSuppliedFields replaced by the value, still first, still skipped when releasing from a source; BindToSource call at 493 passes the value.
```

test\-call\-site

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs\:1989

Migrated

```text
One BindToSource call; the pin at 1453 (source message) is deleted from here and proven by the oracle.
```

test\-call\-site

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryArchivedInvariantTest\.cs\:151

Migrated

```text
Four call sites (151 and others) take DeliverySource.Named.
```

test\-call\-site

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliverySourceBindingInvariantTest\.cs\:35

Migrated

```text
Nine call sites; any row that pins ArgumentException on a blank key or reference is replaced by the oracle rows on the value.
```

test\-call\-site

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliverySourceSyncInvariantTest\.cs\:247

Migrated

```text
One call site.
```

test\-call\-site

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliverySourceUnavailableInvariantTest\.cs\:219

Migrated

```text
One call site.
```

test\-call\-site

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryForecastPublishingInvariantTest\.cs\:92

Migrated

```text
Two call sites.
```

test\-call\-site

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryPublishRefusalInvariantTest\.cs\:214

Migrated

```text
Two call sites.
```

test\-call\-site

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliverySourceBindingPersistenceTest\.cs\:151

Migrated

```text
Two call sites.
```

test\-call\-site

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryForecastPublishingServiceTest\.cs\:562

Migrated

```text
Two call sites.
```

test\-call\-site

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliverySourceSyncServiceTest\.cs\:588

Migrated

```text
One call site.
```

ratchet\-baseline

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs\:152

Changed

```text
Adds row DeliverySource, Promises, Held, HeldBy.
```

ef\-model

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:656

UnchangedCompatible

```text
Delivery columns SourceKey and SourceReference are untouched; the value is not mapped.
```

##### Agreement

Source\-bound Delivery naming no source answers 400 with the plain string\: A source\-bound delivery must name the source it follows

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs\:609

Producer

Migrated

```text
Now produced by DeliverySource through the filter; same step, same text.
```

Source\-bound Delivery naming no source answers 400 with the plain string\: A source\-bound delivery must name the source it follows

Lighthouse\.Frontend\/src\/services\/Api\/DeliveryService\.ts\:1

Consumer

UnchangedCompatible

```text
Displays the 400 text; unchanged.
```

Delivery\.SourceKey and SourceReference columns

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Delivery\.cs\:159

Producer

UnchangedCompatible

```text
Same strings written as before.
```

Delivery\.SourceKey and SourceReference columns

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:656

Consumer

UnchangedCompatible

```text
Same mapping.
```

##### Not applicable

contract_tests

```text
Same deployable and commit for producer and consumer; wire answer pinned by this slice oracle.
```

prefactoring

```text
Per file: Delivery.cs, DeliveriesController.cs and each migrated test file hold one top-level type, so nothing to move; KernelCatalogue.cs holds only KernelCatalogue after the S1 split.
```

##### Boundaries

```text
DeliveriesController.CreateDelivery and UpdateDelivery with SelectionMode SourceBound, through InvalidValueExceptionFilter, no host
```

###### Driven ports

```text
IDeliverySourceResolver (must not be called on a refusal), ILicenseService, IConnectionRepository, IDeliveryRepository
```

```text
DeliveriesController -> DeliverySource.Named -> Delivery.BindToSource(DeliverySource); DeliverySource depends on nothing
```

###### Failures

####### B2

```text
Source-bound create or update with a null or empty key or reference, other than a release from a source
```

Refusal

```text
400 plain string A source-bound delivery must name the source it follows; before any license or source lookup; nothing saved, Delivery as it was
```

##### Observations

```text
Delivery.SourceKey and SourceReference equal the value's key and reference after BindToSource
```

string\, string

```text
nothing: the value carries no extra state
```

##### Equality

None.

##### Constructors

DeliverySource\.Named

Named\(string\? key\, string\? reference\) \-\> DeliverySource\; refuses null or empty on either with InvalidValueException\(A source\-bound delivery must name the source it follows\)\; whitespace\-only is accepted as today

##### Laws

###### L6

```text
DeliverySource.Named refuses null and empty for the key and for the reference with the exact text and accepts any other pair, whitespace included
```

Invariant

Domain

DeliverySource

###### Treatment

Finite

###### Cases

```text
null key -> refused
```

```text
empty key -> refused
```

```text
null reference -> refused
```

```text
empty reference -> refused
```

```text
both blank -> refused
```

```text
space key and space reference -> accepted
```

```text
Finite boundary.
```

###### Evidence

None.

###### L7

```text
Order of refusals on create: source 400 precedes name and date 400, the license 403 and every resolver call; with a good source the license 403, offers-source 404, 503 and bad-source answers are unchanged; name check on non-bound modes is still Name is required
```

Invariant

Application

DeliveriesController

###### Treatment

Finite

###### Cases

```text
blank key plus free license -> 400 not 403
```

```text
blank reference plus blank name -> source text
```

```text
blank key -> resolver never called
```

```text
rule-based blank name -> Name is required
```

```text
Four ordering rows.
```

###### Evidence

None.

###### L8

```text
A refused update changes nothing: a source-bound Delivery updated with a blank source is unchanged and its version token unmoved (refusal happens before Unbind); releasing from a source with blank source fields still works
```

Invariant

Application

DeliveriesController

###### Treatment

Finite

###### Cases

```text
bound Delivery plus blank key update -> 400, still bound, same token
```

```text
bound Delivery released to manual with blank fields -> 200
```

```text
Two stateful rows.
```

###### Evidence

None.

###### L9

```text
A stored source-bound Delivery with a blank key still loads
```

Invariant

Adapter

Delivery and its DTO

###### Treatment

Finite

###### Cases

```text
blank SourceKey row read
```

```text
One row pinning lenient read.
```

###### Evidence

None.

##### Refuted

None.

##### Claims

###### C2

```text
No source-bound Delivery without a key and a reference can be made by code
```

```text
A refresh pass looking for a Release with no name and answering that it is gone; today a direct caller of BindToSource would get a 500
```

DeliverySource

```text
SourceKey and SourceReference strings from the request
```

DeliverySource\.Named

Delivery\.BindToSource\, DeliveriesController

```text
400 with the exact text, Delivery unchanged, no resolver call
```

```text
EF materialisation, reflection, Delivery init setters used by EF
```

##### States

None.

##### Models

None.

##### Closure

```text
Source refusal
```

Safety

Pass

DesignedNotBuilt

```text
BindToSource accepts only DeliverySource; no string overload remains.
```

###### Evidence

None.

```text
Source refusal
```

Inhabitation

Pass

DesignedNotBuilt

```text
key plus reference -> DeliverySource.Named -> BindToSource -> Create or UpdateDelivery -> 200 as before
```

###### Evidence

None.

```text
Source refusal
```

PublicReachability

Pass

DesignedNotBuilt

```text
UpdateDeliveryRequest.SourceKey and SourceReference -> DeliverySource.Named in VerifyClientSuppliedFields (create and update) -> filter -> 400
```

###### Evidence

None.

```text
Source refusal
```

Liveness

Pass

DesignedNotBuilt

```text
Non-applicable: synchronous total function, no progress or fairness claim.
```

###### Evidence

None.

##### Risks

None.

##### Architectural tests

###### T4

```text
Delivery exposes no BindToSource taking raw strings; DeliverySource has no public constructor
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourceRefusalTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~DeliverySourceRefusalTest
```

###### T5

```text
New Models type DeliverySource has a catalogue row; ModelsTypesThatMove unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogueArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~KernelCatalogueArchUnitTest|FullyQualifiedName~PromisesMembershipArchUnitTest
```

##### Contract tests

None.

## ADRs

None.
