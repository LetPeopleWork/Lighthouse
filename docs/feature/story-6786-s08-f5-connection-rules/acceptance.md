# Acceptance brief: story\-6786\-s08\-f5\-connection\-rules

## Slices

### S1

##### Covers

P1

P3

```text
An administrator creates a connection whose write-back mappings hold one broken kind at a time: an unknown new target, no target, formatted text without a date format, a date format that cannot be rendered, two mappings on one field, two mappings on one new field; and one request with several broken kinds at once
```

```text
The request is refused as a bad request whose body is the ordered list of the exact old texts (each mapping's texts in list order, then the duplicate text); nothing is saved and the licence is not asked
```

```text
The administrator sees the same refusal texts in the same order as before, and nothing is created
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WriteBack\/ConnectionWriteBackRefusalsTest\.cs

Refuse\_with\_the\_exact\_texts\_before\_any\_licence\_check\_when\_creating\_a\_connection\_with\_broken\_mappings

```text
A wrong behaviour on a broken kind that no row here builds would still pass; the pure cases are moved by the crafter
```

###### Obligations










##### Covers

P1

P3

```text
An administrator updates a connection with the same broken write-back mapping sets
```

```text
The update is refused as a bad request with the same ordered list of exact texts; the update is not committed and the licence is not asked
```

```text
The administrator sees the same refusal texts in the same order as before, and the connection stays as stored
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WriteBack\/ConnectionWriteBackRefusalsTest\.cs

Refuse\_with\_the\_exact\_texts\_before\_any\_licence\_check\_when\_updating\_a\_connection\_with\_broken\_mappings

```text
A wrong behaviour on a broken kind that no row here builds would still pass; the pure cases are moved by the crafter
```

###### Obligations










##### Covers

P1

```text
A connection holds the mappings of an update that was refused
```

```text
The connection itself answers with the same ordered refusal list the update gave
```

```text
The rule lives on the connection, so every save path that asks it gets the one answer
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WriteBack\/ConnectionWriteBackRefusalsTest\.cs

Hand\_the\_updated\_connection\_the\_same\_refusals\_the\_update\_gives

```text
A controller that keeps its own copy of the rule and a connection method that happens to return the same list would pass
```

###### Obligations


##### Covers

P1

```text
A connection with no mapping, one broken mapping, and broken plus duplicate mappings is asked for its refusals twice
```

```text
It answers the ordered texts, the same both times, equal to the mapping collection's list, and leaves its mappings unchanged
```

```text
The connection reports its own mapping problems without altering them
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WriteBack\/ConnectionWriteBackRefusalsTest\.cs

Give\_the\_same\_refusals\_as\_the\_mapping\_list\_and\_leave\_the\_mappings\_alone\_when\_a\_connection\_is\_asked\_twice

```text
A connection that recomputes the list with its own copy of the rule gives equal answers and would pass
```

###### Obligations




##### Covers

P1

```text
The compiled backend is asked for the old mapping helper and its result type
```

```text
Neither type exists, so the connection is the one owner of the rule
```

```text
Maintainers and the build find the rule only on the connection
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WriteBack\/ConnectionWriteBackRefusalsTest\.cs

Keep\_the\_rule\_on\_the\_connection\_and\_not\_in\_a\_second\_helper

```text
A copy of the rule under another name remains; that is judged by review
```

###### Obligations


##### Covers

P3

```text
An administrator creates or updates a connection whose mappings are complete and unique, including one field used for two owners and two fields for one owner
```

```text
The save goes ahead and the answer is Ok
```

```text
A valid connection still saves as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WriteBack\/ConnectionWriteBackRefusalsTest\.cs

Save\_a\_connection\_whose\_mappings\_are\_complete\_and\_unique\_when\_creating

```text
A rule that refuses a valid set for another reason than the five kinds would be caught only for this one valid set
```

###### Obligations





##### Covers

P3

```text
An administrator updates a connection whose mappings are complete and unique
```

```text
The update is committed and the answer is Ok
```

```text
A valid connection still saves as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WriteBack\/ConnectionWriteBackRefusalsTest\.cs

Save\_a\_connection\_whose\_mappings\_are\_complete\_and\_unique\_when\_updating

```text
An update path that refuses valid sets only when a licence is missing is not covered; the licence is premium here
```

###### Obligations


##### Covers

P1

```text
The catalogue of Models types is checked against the compiled code
```

```text
Every Models type has exactly one catalogue row with its measured blockers, so the new collection type needs its row and no deleted type stays listed
```

```text
The build tells maintainers when the catalogue and the code drift
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogueArchUnitTest\.cs

EveryModelsType\_HasExactlyOneCatalogueRow\_AndEveryRowNamesAModelsType

```text
A catalogue row for the new type with a false owner would pass this row but fail the blocker row of the same class
```

###### Obligations


### S2

##### Covers

P3

```text
A system administrator deletes a connection that does not exist, while the units double would claim every connection is in use
```

```text
Not found is answered; nobody is asked who uses the connection; nothing is removed or saved
```

```text
Deleting an unknown connection still says not found, in the same order as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionInUseRefusalTest\.cs

Answer\_not\_found\_without\_asking\_who\_uses\_it\_when\_the\_connection\_does\_not\_exist

```text
The in-use rule moves into the policy and is still asked after the existence check
```

###### Obligations


##### Covers

P3

```text
A system administrator deletes a connection a team or portfolio uses
```

```text
A conflict whose body is exactly the in-use text is answered, and nothing is removed or saved
```

```text
The settings screen and the clients show the same refusal text and the connection stays
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionInUseRefusalTest\.cs

Refuse\_with\_the\_in\_use\_text\_and\_remove\_nothing\_when\_a\_team\_or\_portfolio\_uses\_the\_connection

```text
The refusal is produced by the controller rather than by the policy
```

###### Obligations


##### Covers

P3

```text
A system administrator deletes a connection no team or portfolio uses
```

```text
Ok is answered, the connection is removed once and saved once
```

```text
An unused connection is deleted
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionInUseRefusalTest\.cs

Remove\_the\_connection\_once\_and\_save\_once\_when\_no\_team\_or\_portfolio\_uses\_it

```text
The delete asks a different reader than the one the policy owns
```

###### Obligations


##### Covers

P2

```text
The in-use policy is asked about a connection while units use it (team or portfolio, the reader answers one flag for both), and while none do
```

```text
It returns the in-use text when units use it and nothing otherwise, reading usage exactly once
```

```text
One named policy answers whether a connection in use may be deleted
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionInUseRefusalTest\.cs

Give\_the\_in\_use\_text\_only\_when\_units\_use\_the\_connection

```text
A policy that ignores the units reader but is never wired into delete
```

###### Obligations




##### Covers

P2

```text
The parameter types of the delete controller constructor are listed
```

```text
The policy is among them and the units reader is not
```

```text
The delete rule has one owner that maintainers and CI can find by name
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionInUseRefusalTest\.cs

Hold\_the\_policy\_and\_not\_the\_unit\_reader\_in\_the\_delete\_controller

```text
The policy exists and is injected but the controller also keeps its own unit reader and asks it
```

###### Obligations


##### Covers

P2

```text
The policy lives in Tracker integration Application and reaches set-up only through its Contracts, and the API calls it
```

```text
The module boundary rules hold in both directions with the policy present
```

```text
Maintainers and CI see the delete rule inside Tracker integration, with no new edge into another context
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationModuleBoundariesArchUnitTest\.cs

TrackerIntegration\_ReachesNoOtherContext

```text
The policy reads set-up internals instead of its Contracts and the rule list is edited to match
```

###### Obligations


## Expectations

### Rows

#### E1

##### Promises

P1

```text
A connection refuses to be created or updated when its write-back mapping is incomplete or not unique, and both create and update give the same refusal.
```

```text
Covers only the create and update routes the probes reach; does not show that no other path or helper still checks the mapping.
```

None.

None.

None.

#### E2

##### Promises

P1

```text
Creating a connection with a complete and unique write-back mapping still succeeds with the same response as before.
```

```text
Only the mapping shapes exercised by the named test classes are observed; other valid mappings are not.
```

None.

None.

None.

#### E3

##### Promises

P2

```text
Deleting a connection that a Team or Portfolio still uses is refused, and the connection remains in place afterwards.
```

```text
Observed only for Team and Portfolio uses the probes create; other kinds of use are not observed.
```

None.

None.

None.

#### E4

##### Promises

P2

```text
Deleting a connection that no Team or Portfolio uses still succeeds.
```

```text
Observed only on the probed unused-connection case; does not cover connections with other relations.
```

None.

None.

None.

#### E5

##### Promises

P3

```text
Creating, updating or deleting a connection gives the same status, text and refusal order as before for every refusal the probes reach.
```

```text
Compares only refusals the named test classes trigger; refusals without a test are not compared against the earlier behaviour.
```

None.

None.

None.

#### E6

##### Promises

P3

```text
No route, request or response shape and no database model changes for connection create, update or delete.
```

```text
Shows the database model and the probed routes only; a changed field on an unprobed route is not seen.
```

None.

None.

None.

### Waivers

#### E2

```text
host, under the maintainer's permission for observation gaps
```

```text
2026-12-11T07:39:47Z
```

```text
The probe prints test names, not response bodies, so the examiner sees the save succeed but not its body.
```

```text
The host read the diff since 32a5791f1: in both connection controllers only the refusal branch changed; the success path is untouched. The oracle asserts an Ok answer for create and update.
```

#### E5

```text
host, under the maintainer's permission for observation gaps
```

```text
2026-12-11T07:39:48Z
```

```text
The probe prints test names, not status codes, and cannot run the code from before the Story.
```

```text
The two oracle classes assert the status (400, 404, 409), the exact text and the order of refusals, and both passed in the probes; the host read the diff and each check keeps its place and status.
```

#### E6

```text
host, under the maintainer's permission for observation gaps
```

```text
2026-12-11T07:39:48Z
```

```text
No examiner probe shows routes, response shapes or a comparison with the code from before the Story.
```

```text
The host read the diff since 32a5791f1: it touches no route attribute, DTO, migration or entity property; ef-model-unchanged found the model equal to the last migration.
```

## Charter

None.

## Examination

### E1

met

#### Observations

```text
Probe 1 backend-tests ConnectionWriteBackRefusalsTest: 26 of 26 passed, exit run successful. Named lines: create refusals (7 mapping kinds plus several-at-once) each pass 'before any licence check'; update refusals (same 7 kinds) each pass; 'Give the same refusals as the mapping list ... asked twice' passes; 'Save a connection whose mappings are complete and unique' passes for create and update; 'Keep the rule on the connection and not in a second helper' passes for names Lighthouse.Backend.API.Helpers.WriteBackMappingValidator and ...WriteBackMappingValidationResult. Line text does not show exact message strings, the status codes, the licence order result body, or whether public method WriteBackMappingRefusals exists on the connection type; those are not visible in this output.
```

### E2

unmet

#### Observations

```text
Probe 1 backend-tests ConnectionWriteBackRefusalsTest: 26 of 26 passed, exit run successful. Named lines: create refusals (7 mapping kinds plus several-at-once) each pass 'before any licence check'; update refusals (same 7 kinds) each pass; 'Give the same refusals as the mapping list ... asked twice' passes; 'Save a connection whose mappings are complete and unique' passes for create and update; 'Keep the rule on the connection and not in a second helper' passes for names Lighthouse.Backend.API.Helpers.WriteBackMappingValidator and ...WriteBackMappingValidationResult. Line text does not show exact message strings, the status codes, the licence order result body, or whether public method WriteBackMappingRefusals exists on the connection type; those are not visible in this output.
```

observation_gap

#### Waiver

```text
host, under the maintainer's permission for observation gaps
```

```text
2026-12-11T07:39:47Z
```

```text
The probe prints test names, not response bodies, so the examiner sees the save succeed but not its body.
```

```text
The host read the diff since 32a5791f1: in both connection controllers only the refusal branch changed; the success path is untouched. The oracle asserts an Ok answer for create and update.
```

### E3

met

#### Observations

```text
Probe 2 backend-tests ConnectionInUseRefusalTest: 6 of 6 passed, run successful. Named lines: unknown id answers not found without asking who uses it; in-use text given only when units use it, with exact text 'Cannot delete this connection because it is currently used by one or more teams or portfolios.' (True) and null (False); delete controller holds the policy and not the unit reader; in-use refusal removes nothing; not-in-use removes once and saves once. Line names do not show HTTP status bodies, the exact Remove/Save call counts beyond the name, or whether the policy type is found by name in the compiled assembly.
```

### E4

met

#### Observations

```text
Probe 2 backend-tests ConnectionInUseRefusalTest: 6 of 6 passed, run successful. Named lines: unknown id answers not found without asking who uses it; in-use text given only when units use it, with exact text 'Cannot delete this connection because it is currently used by one or more teams or portfolios.' (True) and null (False); delete controller holds the policy and not the unit reader; in-use refusal removes nothing; not-in-use removes once and saves once. Line names do not show HTTP status bodies, the exact Remove/Save call counts beyond the name, or whether the policy type is found by name in the compiled assembly.
```

### E5

unmet

#### Observations

```text
Probe 1 backend-tests ConnectionWriteBackRefusalsTest: 26 of 26 passed, exit run successful. Named lines: create refusals (7 mapping kinds plus several-at-once) each pass 'before any licence check'; update refusals (same 7 kinds) each pass; 'Give the same refusals as the mapping list ... asked twice' passes; 'Save a connection whose mappings are complete and unique' passes for create and update; 'Keep the rule on the connection and not in a second helper' passes for names Lighthouse.Backend.API.Helpers.WriteBackMappingValidator and ...WriteBackMappingValidationResult. Line text does not show exact message strings, the status codes, the licence order result body, or whether public method WriteBackMappingRefusals exists on the connection type; those are not visible in this output.
```

```text
Probe 2 backend-tests ConnectionInUseRefusalTest: 6 of 6 passed, run successful. Named lines: unknown id answers not found without asking who uses it; in-use text given only when units use it, with exact text 'Cannot delete this connection because it is currently used by one or more teams or portfolios.' (True) and null (False); delete controller holds the policy and not the unit reader; in-use refusal removes nothing; not-in-use removes once and saves once. Line names do not show HTTP status bodies, the exact Remove/Save call counts beyond the name, or whether the policy type is found by name in the compiled assembly.
```

observation_gap

#### Waiver

```text
host, under the maintainer's permission for observation gaps
```

```text
2026-12-11T07:39:48Z
```

```text
The probe prints test names, not status codes, and cannot run the code from before the Story.
```

```text
The two oracle classes assert the status (400, 404, 409), the exact text and the order of refusals, and both passed in the probes; the host read the diff and each check keeps its place and status.
```

### E6

unmet

#### Observations

```text
Probe 3 ef-model-unchanged: Sqlite and Postgres both print 'No changes have been made to the model since the last migration.' Shows the model has no pending change against the migrations on both providers. Does NOT show the model equals the pre-feature model (a migration added by this feature would also read unchanged). Does not show routes, request or response shapes; no route or DTO probe was run.
```

observation_gap

#### Waiver

```text
host, under the maintainer's permission for observation gaps
```

```text
2026-12-11T07:39:48Z
```

```text
No examiner probe shows routes, response shapes or a comparison with the code from before the Story.
```

```text
The host read the diff since 32a5791f1: it touches no route attribute, DTO, migration or entity property; ef-model-unchanged found the model equal to the last migration.
```
