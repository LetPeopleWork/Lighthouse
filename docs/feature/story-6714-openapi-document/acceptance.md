# Acceptance brief: story\-6714\-openapi\-document

## Slices

### S1

##### Covers

P1

```text
Build the served document and read the feature answer schema
```

```text
Every property the feature answer always writes is listed required
```

```text
A generated client treats always-present values as present
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/OpenApiExactDocumentTest\.cs

Document\_lists\_every\_property\_a\_feature\_answer\_always\_writes\_as\_required

```text
Only some properties are marked required, or a conditionally written one is
```

###### Obligations


##### Covers

P1

```text
Read the feature name property
```

```text
The name is not marked nullable
```

```text
A client can rely on the name
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/OpenApiExactDocumentTest\.cs

Document\_does\_not\_let\_a\_feature\_name\_be\_null

```text
Every string property is marked nullable
```

###### Obligations


##### Covers

P2

```text
Read the feature estimate and the delivery source reason properties
```

```text
Each is a reference extended by allOf and marked nullable
```

```text
A client knows these may be null
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/OpenApiExactDocumentTest\.cs

Document\_lets\_a\_feature\_estimate\_and\_a\_delivery\_source\_reason\_be\_null

```text
A bare reference or nullable without the reference
```

###### Obligations


##### Covers

P3

```text
Read every answer and the API key request body media types
```

```text
No answer lists text/plain or text/json; answers list JSON; the request keeps text/json
```

```text
A client sees JSON as the only answer type
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/OpenApiExactDocumentTest\.cs

Document\_lists\_only\_json\_for\_answers\_and\_keeps\_the\_text\_types\_a\_request\_accepts

```text
Request media types are also trimmed, or no answers are listed
```

###### Obligations


##### Covers

P3

```text
Select the output formatter for the update check and a delivery answer with Accept */* and text/plain, and list the formatters
```

```text
Formatter list equals framework default; */* gives JSON; text/plain gives the value recorded before the change
```

```text
What the server sends is unchanged
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/OpenApiExactDocumentTest\.cs

Server\_answers\_json\_when\_any\_type\_is\_accepted\_and\_keeps\_its\_reply\_to\_a\_plain\_text\_request

```text
Only one of the two answers or one Accept value is guarded
```

###### Obligations


##### Covers

P3

```text
List the formatters, the actions that fix their answer media type and the application JSON converters against the framework default
```

```text
Same formatter types, no action declares a produced media type, enum and UTC date converters present
```

```text
What the server sends is unchanged
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/OpenApiExactDocumentTest\.cs

Server\_keeps\_the\_formatters\_it\_had\_so\_what\_it\_sends\_does\_not\_change

```text
A Produces attribute is removed from a text formatter list only
```

###### Obligations


##### Covers

P4

```text
Read the update check operation
```

```text
A 200 JSON answer with a boolean schema
```

```text
A generated client gets a typed answer
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/OpenApiExactDocumentTest\.cs

Document\_gives\_the\_update\_check\_a\_boolean\_body

```text
A string schema or an empty body schema
```

###### Obligations


##### Covers

P1

```text
Read the request-only API key body schema
```

```text
No required entry
```

```text
Client may omit optional request fields
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/OpenApiExactDocumentTest\.cs

Document\_keeps\_the\_properties\_of\_a\_request\_only\_body\_optional

```text
A type used in both directions is mistaken for request-only
```

###### Obligations


### S2

##### Covers

P5

```text
Build the document for version 1 and read the start and end date query parameters of the leaf unit throughput operation
```

```text
Both are described as dates (format date)
```

```text
A client sees a day-only parameter and sends a day, not a full time
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/OpenApiDateParameterTest\.cs

Leaf\_unit\_throughput\_start\_and\_end\_date\_are\_described\_as\_dates

```text
Only some other operation, or only one of the two parameters, is changed
```

###### Obligations





##### Covers

P5

```text
Build the document and list every day-only query parameter of date-time type: names ending in Date and the parameter named date, including optional ones
```

```text
startDate, endDate, asOfDate and date are all described as dates on every operation
```

```text
Every date-only query parameter in the document is described as a date
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/OpenApiDateParameterTest\.cs

Every\_day\_only\_date\_time\_query\_parameter\_is\_described\_as\_a\_date

```text
Optional date parameters, asOfDate or the date parameter stay date-time
```

###### Obligations





##### Covers

P5

```text
Build the document and read the date query parameter of the blocked items at a date operation of a leaf unit and of an upper unit
```

```text
Both are described as dates (format date)
```

```text
A client sends a day when asking which items were blocked on a day
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/OpenApiDateParameterTest\.cs

Blocked\_items\_at\_a\_date\_describes\_its\_date\_parameter\_as\_a\_date\_for\_a\_leaf\_unit\_and\_an\_upper\_unit

```text
Only one of the two operations is changed
```

###### Obligations





### S3

##### Covers

P6

```text
Build the API document twice from independent set-ups and write both as text
```

```text
Both texts are identical, are OpenAPI 3.0, use LF only and end in exactly one newline
```

```text
A client or CI rebuilding the document gets the same bytes every time
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/OpenApiCommittedDocumentTest\.cs

Document\_built\_twice\_gives\_identical\_text\_in\_the\_committed\_form

```text
Builds are identical only because one process happens to enumerate in the same order; ordering is pinned by the next row
```

###### Obligations


##### Covers

P6

```text
Build the document and read its paths, each operation's tags and parameters, its component schemas, and the property names and required lists of every schema, including inline request schemas
```

```text
Paths, tags, component schemas, each operation's tags and parameter list, every schema's property names and every required list anywhere in the document are in ordinal order
```

```text
The committed document does not change when code order changes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/OpenApiCommittedDocumentTest\.cs

Document\_lists\_paths\_operation\_tags\_parameters\_schemas\_schema\_properties\_and\_required\_lists\_in\_ordinal\_order

```text
Parameters sorted by name alone or by location then name are both accepted
```

###### Obligations


##### Covers

P6

```text
Compare the committed document file with the built document text
```

```text
The file exists and equals the built text byte for byte; a failure names what differs, why, and the regenerate command
```

```text
A developer who changes an answer type without regenerating the document is told the exact command
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/OpenApiCommittedDocumentTest\.cs

Committed\_document\_equals\_the\_document\_the\_code\_builds

```text
A differently ordered but equal-length file is not accepted; only an exact byte match passes
```

###### Obligations


##### Covers

P6

```text
Ask whether a run may rewrite the committed document for each combination of write switch and CI value
```

```text
Rewrite only when the switch is 1 and CI is not true in any letter case
```

```text
A build server never changes the committed document; a developer can regenerate it
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/OpenApiCommittedDocumentTest\.cs

Committed\_document\_is\_rewritten\_only\_when\_asked\_and\_not\_on\_the\_build\_server

```text
Switch values other than the listed ones are not exercised
```

###### Obligations


### S4

##### Covers

P8

```text
A push removes a response property from the committed API document and no pushed commit carries the break trailer
```

```text
The check exits 1 and names the break, why it is red and the trailer to add
```

```text
The maintainer sees the push refused with the break named and the way out
```

##### Disposition

Tested

\.github\/scripts\/openapi\-contract\.test\.mjs

is refused with the break\, the reason and the way out when it removes a response property and carries no trailer

```text
A script that exits 1 and prints only oasdiff's lines and the trailer name is excluded: at least one output line must be neither an oasdiff line nor the trailer line
```

###### Obligations


##### Covers

P7

```text
The committed document differs from the rebuilt one
```

```text
The backend test run fails
```

```text
A stale committed document is refused in CI
```

##### Disposition

NotTested

```text
Observed by the document staleness test of the backend suite recorded in the earlier slice; the contract script has no stale check
```

crafter

##### Covers

P8

```text
A push whose pushed commit carries the break trailer with a reason, followed by a later commit without it
```

```text
The check exits 0, prints the break and prints the reason
```

```text
A deliberate break goes through and stays visible in the log
```

##### Disposition

Tested

\.github\/scripts\/openapi\-contract\.test\.mjs

is let through with the break printed when one pushed commit carries the trailer with a reason

```text
A script that only reads the trailer of the head commit is excluded since the trailer sits on an earlier pushed commit; one that never prints the reason is excluded
```

###### Obligations


##### Covers

P8

```text
A break is pushed while the only trailer sits on the commit already on main
```

```text
The check exits 1
```

```text
An old accepted break does not excuse a new one
```

##### Disposition

Tested

\.github\/scripts\/openapi\-contract\.test\.mjs

is refused when the trailer sits on the commit already on main before the push

```text
A script reading the range including the before commit would accept; excluded
```

###### Obligations


##### Covers

P8

```text
A break is pushed with the trailer key present and an empty value
```

```text
The check exits 1 and still names the break
```

```text
A bare trailer does not silence the check
```

##### Disposition

Tested

\.github\/scripts\/openapi\-contract\.test\.mjs

is refused when the trailer is present with an empty value

```text
A script that accepts any trailer line regardless of value is excluded
```

###### Obligations


##### Covers

P8

```text
An additive change is pushed
```

```text
The check exits 0 without a reported break
```

```text
Harmless changes are not blocked
```

##### Disposition

Tested

\.github\/scripts\/openapi\-contract\.test\.mjs

passes without a break when it only adds a property

```text
A script that flags every change is excluded since the stub reports ERR only for a removal
```

###### Obligations


##### Covers

P8

```text
The previous and pushed documents are passed to oasdiff
```

```text
oasdiff is called once with breaking, the document at the before commit, the document at the head commit, fail-on ERR
```

```text
The verdict is oasdiff's verdict on the right two documents
```

##### Disposition

Tested

\.github\/scripts\/openapi\-contract\.test\.mjs

compares the previous copy of the document with the pushed copy using oasdiff breaking with fail\-on ERR

```text
A script that passes the wrong side or the wrong level is excluded by the argument and content checks
```

###### Obligations


##### Covers

P8

```text
The first push of the document, the before commit has none
```

```text
The check exits 0, states the skip and runs no comparison
```

```text
The first baseline push is not blocked and the log says why
```

##### Disposition

Tested

\.github\/scripts\/openapi\-contract\.test\.mjs

is not compared when the before commit has no document yet and the skip is stated

```text
A script that fails on a missing before file, or compares silently, is excluded
```

###### Obligations


##### Covers

P8

```text
A push with an all-zero before commit, and a push with a before commit that cannot be fetched
```

```text
The check compares with origin/main, says so, exits 1 naming the break
```

```text
A new branch is still checked against main
```

##### Disposition

Tested

\.github\/scripts\/openapi\-contract\.test\.mjs

is compared with main and says so when the push has an all\-zero before commit of a new branch

```text
A script that skips on a zero before commit is excluded; the unfetchable variant is the sibling test of the same name pattern
```

###### Obligations


##### Covers

P8

```text
The check runs in CI with oasdiff missing, for an additive change
```

```text
The check exits 1 naming oasdiff
```

```text
CI never silently skips the contract check
```

##### Disposition

Tested

\.github\/scripts\/openapi\-contract\.test\.mjs

is refused in CI when oasdiff is not installed\, even for an additive change

```text
A script that skips when oasdiff is missing exits 0 on the additive change and is excluded
```

###### Obligations


##### Covers

P8

```text
A push is made; the checks workflow is called from the main workflow
```

```text
The checks job needs only the change detection
```

```text
The contract check starts in parallel and does not wait behind Sonar
```

##### Disposition

Tested

\.github\/scripts\/openapi\-contract\.test\.mjs

start in parallel with the builds\, needing only the change detection

```text
A checks job that also needs the Sonar gates or the builds is excluded by the exact needs comparison
```

###### Obligations

None.

##### Covers

P8

```text
The checks workflow is read
```

```text
It runs the contract script, the frontend audit and the backend audit
```

```text
The contract check and both audits still run on a push
```

##### Disposition

Tested

\.github\/scripts\/openapi\-contract\.test\.mjs

hold the contract script and both dependency audits

```text
A workflow that runs only some of the three is excluded; a missing file fails
```

###### Obligations

None.

##### Covers

P8

```text
The backend build workflow is read
```

```text
It no longer runs the contract script
```

```text
The check runs once, in the parallel workflow
```

##### Disposition

Tested

\.github\/scripts\/openapi\-contract\.test\.mjs

are no longer run by the backend build

```text
Leaving the step in both workflows is excluded
```

###### Obligations

None.

##### Covers

P8

```text
The Sonar gates workflow is read
```

```text
It runs neither audit
```

```text
The audits run once, in the parallel workflow
```

##### Disposition

Tested

\.github\/scripts\/openapi\-contract\.test\.mjs

are no longer run by the Sonar gates

```text
Keeping either audit in the Sonar gates is excluded
```

###### Obligations

None.

##### Covers

P8

```text
The main workflow is read for jobs that wait for the Sonar gates
```

```text
Each of them also needs the checks job
```

```text
A refused contract or audit stops packaging and the release
```

##### Disposition

Tested

\.github\/scripts\/openapi\-contract\.test\.mjs

hold back every packaging job that waits for the Sonar gates

```text
Dropping the checks job from the needs of any one packaging job is excluded; shown by removing it from one job
```

###### Obligations

None.

### S5

##### Covers

P9

```text
Read the release workflow and the repository file tree
```

```text
A step copies the committed API document to openapi.json, and that document exists in the repository
```

```text
The release has a file to attach, taken from the document CI checks
```

##### Disposition

Tested

\.github\/scripts\/release\-assets\.test\.mjs

a release copies the committed API document into the release folder as openapi\.json

```text
The copy takes another file, or the release lists the name without any step producing it
```

###### Obligations

None.

##### Covers

P9

```text
Read the release workflow
```

```text
The release action's attached files include openapi.json
```

```text
The release page carries openapi.json
```

##### Disposition

Tested

\.github\/scripts\/release\-assets\.test\.mjs

a release lists openapi\.json among the files attached to the release page

```text
A copy step exists but the name is left out of the attached files
```

###### Obligations

None.

##### Covers

P9

```text
Read the release workflow
```

```text
The copy of openapi.json runs before the step that publishes the release
```

```text
The published release does not miss the file for being copied too late
```

##### Disposition

Tested

\.github\/scripts\/release\-assets\.test\.mjs

a release puts openapi\.json in place before the release page is published

```text
The copy and the listing both exist but the copy runs after publishing
```

###### Obligations

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
The served OpenAPI document lists every property the answer always writes as required, and marks a property nullable only where the C# type allows null.
```

```text
Checks the served document only; does not show a consumer rejecting an answer whose required fields are missing at runtime.
```

yes

no

None.

#### E2

##### Promises

P2

```text
A nullable reference to another type or enum is described in the document so that the value may be null.
```

```text
Does not show that a real answer with null for that field is accepted by a client generated from the document.
```

yes

no

None.

#### E3

##### Promises

P3

```text
Each answer's content type in the served document is application/json only, with no text/plain or text/json entries, and the bytes the server sends are unchanged.
```

```text
Shows the declared media types, not the actual response headers and bytes for every endpoint.
```

yes

no

None.

#### E4

##### Promises

P4

```text
GET Version/hasupdate has a declared response type and a body schema in the served document.
```

```text
Checks the declaration only; does not show that the live endpoint returns a body matching that schema.
```

yes

no

None.

#### E5

##### Promises

P5

```text
Date-only query parameters are described in the document with format date, not date-time.
```

```text
Does not show that the server parses a date-only value correctly when called.
```

yes

no

None.

#### E6

##### Promises

P6

```text
The document is committed at Lighthouse.Backend/openapi/v1.json and its content equals a freshly built document.
```

```text
Compares one build on one machine; does not show the equality holds across other build environments or after later unrelated edits.
```

yes

no

None.

#### E7

##### Promises

P7

```text
The CI run fails when the committed openapi file differs from the one rebuilt in CI.
```

```text
Needs a CI run with a deliberately stale file to show the failure; the examiner cannot trigger CI.
```

yes

yes

None.

#### E8

##### Promises

P8

```text
The CI run fails when the rebuilt document breaks the previous main copy under oasdiff breaking with fail-on ERR, unless a pushed commit carries the trailer API-Breaking-Change.
```

```text
Needs a CI run with a deliberately breaking change and with and without the trailer; the examiner cannot trigger CI or push commits.
```

yes

yes

None.

#### E9

##### Promises

P9

```text
Every published release carries openapi.json as a release asset.
```

```text
Needs a real release to inspect its assets; a release is not produced by the examiner.
```

yes

yes

None.

### Waivers

#### E1

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-13T10:24:48Z
```

```text
Observation gap: no admitted probe shows which C# properties are always written or their nullability.
```

```text
S1 oracle OpenApiExactDocumentTest: literal 35-name FeatureDto required list and nullable checks by an independent schema walk, green at HEAD.
```

#### E3

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-13T10:24:48Z
```

```text
Observation gap: no admitted probe serves the document or shows live headers.
```

```text
Host live check 2026-12-13: served /swagger/v1/swagger.json equals committed v1.json as JSON and is served as application/json; wire unchanged by design D4(c).
```

#### E6

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-13T10:24:48Z
```

```text
Observation gap: no admitted probe builds the document fresh.
```

```text
OpenApiCommittedDocumentTest compares a fresh in-process build with v1.json byte for byte in every dotnet test; host live check found the served document equal.
```

#### E7

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-13T10:24:48Z
```

```text
Observation gap: the refusal of a stale push needs a CI run.
```

```text
Node tests of openapi-contract.mjs (injected oasdiff); the staleness test in dotnet test; the first CI run after the push.
```

#### E8

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-13T10:24:48Z
```

```text
Observation gap: the refusal of a breaking push needs a CI run with oasdiff.
```

```text
Host run of real oasdiff 1.43.0 (pin sha256 checked): removing FeatureDto.blockedSince exits 1, identical documents exit 0; trailer cases in the node tests; the first CI run.
```

#### E9

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-13T10:24:49Z
```

```text
Observation gap: the release page shows the asset only at the next release.
```

```text
release-assets.test.mjs pins the copy step and the artifacts entry in ci_release.yml.
```

## Charter

None.

## Examination

### E1

unmet

#### Observations

```text
Probe nwdes --help refused ProbeRefused: admitted console scripts are architecture-rules, ef-model-unchanged, metrics/forecast/refresh/deliveries/access/platform-answers-compare, workitems-edge-show, backend-tests, connector-throws-count, frontend-tests, feature-proof, linux-appimage, ci-live-suites-show, ci-auth-suites-show, test-selection-show and selftests. None serves or prints the OpenAPI document, so no admitted probe captures the served document or its bytes.
```

```text
Committed document at HEAD path Lighthouse.Backend/openapi/v1.json read with git show HEAD: 509950 bytes, openapi 3.0.4, 235 paths, 307 component schemas. Provenance: committed copy, not a live served response and not a fresh build.
```

```text
Component FeatureDto required list has 34 names. Not required: isStale (optional, nullable) and staleReasons (optional, nullable). Whether those two are always written by the answer is not visible from public documents.
```

```text
FeatureDto.name is required and not nullable. FeatureDto.estimate is required and nullable via allOf-ref plus nullable true. FeatureDto.blockedSince, closedDate, startedDate, canMove are required and nullable.
```

```text
DeliverySourcePreviewDto.emptyBecause is an allOf-ref to an enum with no nullable flag. Whether the C# type allows null is not visible from public documents.
```

observation_gap

#### Waiver

None.

### E2

met

#### Observations

```text
FeatureDto.name is required and not nullable. FeatureDto.estimate is required and nullable via allOf-ref plus nullable true. FeatureDto.blockedSince, closedDate, startedDate, canMove are required and nullable.
```

```text
DeliveryWithLikelihoodDto.sourceUnavailableReason is required, nullable, via allOf-ref plus nullable true.
```

### E3

unmet

#### Observations

```text
Probe nwdes --help refused ProbeRefused: admitted console scripts are architecture-rules, ef-model-unchanged, metrics/forecast/refresh/deliveries/access/platform-answers-compare, workitems-edge-show, backend-tests, connector-throws-count, frontend-tests, feature-proof, linux-appimage, ci-live-suites-show, ci-auth-suites-show, test-selection-show and selftests. None serves or prints the OpenAPI document, so no admitted probe captures the served document or its bytes.
```

```text
Across 268 response content entries the only media type is application/json. No text/plain or text/json appears. 71 2xx responses declare no content. Served bytes and actual response headers were not observed.
```

```text
Not observed: fresh build equality with the committed file, live served bytes, a live server response, and any behaviour of a real CI run or real release. No host was started and no build run.
```

observation_gap

#### Waiver

None.

### E4

met

#### Observations

```text
Committed document at HEAD path Lighthouse.Backend/openapi/v1.json read with git show HEAD: 509950 bytes, openapi 3.0.4, 235 paths, 307 component schemas. Provenance: committed copy, not a live served response and not a fresh build.
```

```text
GET /api/v1/Version/hasupdate 200 response: content application/json with schema type boolean, description OK.
```

### E5

met

#### Observations

```text
Query parameters with format date: startDate and endDate on throughput, throughputInfo, throughput/pbc, cycleTime, cumulativeStateTime and other portfolio and team metrics; blockedItemsAtDate date parameter is format date on portfolio and on team operations. No query parameter in the document carries format date-time, so the keeps-date-time rows cannot be checked from the document.
```

### E6

unmet

#### Observations

```text
Probe nwdes --help refused ProbeRefused: admitted console scripts are architecture-rules, ef-model-unchanged, metrics/forecast/refresh/deliveries/access/platform-answers-compare, workitems-edge-show, backend-tests, connector-throws-count, frontend-tests, feature-proof, linux-appimage, ci-live-suites-show, ci-auth-suites-show, test-selection-show and selftests. None serves or prints the OpenAPI document, so no admitted probe captures the served document or its bytes.
```

```text
Committed document at HEAD path Lighthouse.Backend/openapi/v1.json read with git show HEAD: 509950 bytes, openapi 3.0.4, 235 paths, 307 component schemas. Provenance: committed copy, not a live served response and not a fresh build.
```

```text
Not observed: fresh build equality with the committed file, live served bytes, a live server response, and any behaviour of a real CI run or real release. No host was started and no build run.
```

observation_gap

#### Waiver

None.

### E7

unmet

#### Observations

```text
Not observed: fresh build equality with the committed file, live served bytes, a live server response, and any behaviour of a real CI run or real release. No host was started and no build run.
```

```text
CI wiring text at HEAD: ci.yml checks job uses ci_checks.yml, and release, package and verify jobs need checks. ci_checks.yml line 44 runs node .github/scripts/openapi-contract.mjs. Files openapi-contract.mjs and openapi-contract.test.mjs present. Text only: no CI run observed, so failure behaviour on a stale or breaking file is not observed.
```

observation_gap

#### Waiver

None.

### E8

unmet

#### Observations

```text
Not observed: fresh build equality with the committed file, live served bytes, a live server response, and any behaviour of a real CI run or real release. No host was started and no build run.
```

```text
CI wiring text at HEAD: ci.yml checks job uses ci_checks.yml, and release, package and verify jobs need checks. ci_checks.yml line 44 runs node .github/scripts/openapi-contract.mjs. Files openapi-contract.mjs and openapi-contract.test.mjs present. Text only: no CI run observed, so failure behaviour on a stale or breaking file is not observed.
```

observation_gap

#### Waiver

None.

### E9

unmet

#### Observations

```text
Not observed: fresh build equality with the committed file, live served bytes, a live server response, and any behaviour of a real CI run or real release. No host was started and no build run.
```

```text
CI release workflow ci_release.yml: step Prepare API document release file runs cp Lighthouse.Backend/openapi/v1.json openapi.json, and the release-action artifacts list ends with openapi.json. Source file Lighthouse.Backend/openapi/v1.json present at HEAD. Release page not observed.
```

observation_gap

#### Waiver

None.
