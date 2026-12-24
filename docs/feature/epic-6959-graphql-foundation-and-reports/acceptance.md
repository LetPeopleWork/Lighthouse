# Acceptance brief: epic\-6959\-graphql\-foundation\-and\-reports

## Slices

### S1

##### Covers

P1

```text
A reader asks for the reports of three units that share one number on levels 1, 2 and 3.
```

```text
Each unit answers exactly its own stored reports, with names, days and cap facts.
```

```text
A reader sees the right list for a unit on any level.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/UnitReportsOverGraphQlTest\.cs

A\_reader\_of\_units\_on\_three\_levels\_sees\_the\_own\_reports\_of\_each

None.

###### Obligations

None.

##### Covers

P1

```text
Someone who may read a unit of the same number on another level asks for a stored unit and for a number no unit has, on levels 1, 2 and 3.
```

```text
No unit and the reason not allowed; both whole answers are the same text apart from the number sent.
```

```text
A right on one unit opens no other unit, and nobody learns from a refusal whether a unit exists.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/UnitReportsOverGraphQlTest\.cs

Someone\_who\_may\_not\_read\_a\_unit\_is\_told\_the\_same\_whether\_or\_not\_it\_exists

```text
The two answers take a different time.
```

###### Obligations





##### Covers

P2

```text
A reader asks for a number that only another level has, and for levels 0 and -1.
```

```text
No unit and the reason not found.
```

```text
A reader is told that there is no such unit on this level.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/UnitReportsOverGraphQlTest\.cs

A\_number\_that\_names\_no\_unit\_on\_the\_level\_asked\_is\_not\_found

None.

###### Obligations





##### Covers

P1

```text
With access rules off and nobody signed in, a stored and a missing unit are asked for.
```

```text
The stored unit is answered with its cap facts; the missing one is not found.
```

```text
An instance without access rules works as it does today.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/UnitReportsOverGraphQlTest\.cs

With\_access\_rules\_off\_and\_nobody\_signed\_in\_every\_stored\_unit\_is\_read\_and\_a\_missing\_one\_is\_not\_found

None.

###### Obligations

None.

##### Covers

P1

```text
The list and one refusal are asked for with the data of the two committed sample answers.
```

```text
Both answers equal the samples byte for byte.
```

```text
The screens are tested with answers the server really gives.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/UnitReportsOverGraphQlTest\.cs

The\_list\_and\_the\_refusal\_are\_the\_sample\_answers\_the\_frontend\_is\_tested\_with

None.

###### Obligations


##### Covers

P1

```text
Another field of the schema leads to a unit without checking the right itself; the caller may read only the unit of that number on another level.
```

```text
The reports field refuses there too, and answers whoever has the right.
```

```text
A later way to a unit cannot open its reports by accident.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/UnitReportsOverGraphQlTest\.cs

The\_reports\_of\_a\_unit\_stay\_closed\_when\_another\_way\_leads\_to\_the\_unit

None.

###### Obligations

None.

##### Covers

P2

```text
A unit is deleted after it was found and before its list is read.
```

```text
No unit and the reason not found, not an empty list.
```

```text
A deleted unit never looks like a unit without reports.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/UnitReportsOverGraphQlTest\.cs

A\_unit\_deleted\_while\_its\_list\_is\_read\_is\_not\_found

None.

###### Obligations

None.

##### Covers

P9

```text
Reading the list fails unexpectedly.
```

```text
An error with no internal text; the cause stands in the log.
```

```text
The reader sees no internals and the operator finds the cause.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/UnitReportsOverGraphQlTest\.cs

An\_unexpected\_failure\_shows\_no\_internals\_and\_leaves\_its\_cause\_in\_the\_log

None.

###### Obligations

None.

##### Covers

P10

```text
One request asks for the lists of forty units, another for fifty.
```

```text
Forty are answered; fifty are refused before any list is read.
```

```text
One request cannot overload the server.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/UnitReportsOverGraphQlTest\.cs

The\_lists\_of\_forty\_units\_are\_answered\_in\_one\_request\_and\_of\_fifty\_are\_refused\_before\_anything\_is\_read

None.

###### Obligations

None.

##### Covers

P10

```text
A caller asks the schema to describe itself.
```

```text
An error and no description.
```

```text
A running instance does not hand out its schema.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/UnitReportsOverGraphQlTest\.cs

The\_schema\_does\_not\_describe\_itself\_to\_a\_caller

None.

###### Obligations

None.

##### Covers

P11

```text
The schema the code builds is compared with the committed schema file.
```

```text
They are equal; a difference is shown with the way to renew the file.
```

```text
A schema change nobody committed stops the fast tests.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/CommittedGraphQlSchemaTest\.cs

The\_committed\_schema\_is\_the\_schema\_the\_code\_builds

None.

###### Obligations


##### Covers

P11

```text
All names of the built schema are read.
```

```text
It offers a unit with its reports, and no name says team or portfolio.
```

```text
One question works for units on every level.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/CommittedGraphQlSchemaTest\.cs

The\_schema\_names\_units\_on\_levels\_and\_never\_the\_two\_kinds\_of\_unit\_from\_before

None.

###### Obligations


##### Covers

P11

```text
Every field that reads or writes in the production schema is scanned.
```

```text
Each declares its access check, and the fields of a unit are among them.
```

```text
A field nobody protected cannot ship.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/EveryActionDeclaresItsAccessArchitectureTest\.cs

EveryFieldOfTheProductionSchemaDeclaresItsAccess

None.

###### Obligations


##### Covers

P11

```text
Made-up fields with no declaration, an empty or too short reason, or both declarations are scanned.
```

```text
Each one is named with what is wrong.
```

```text
The developer is told which field to protect.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/EveryActionDeclaresItsAccessArchitectureTest\.cs

ASchemaFieldWithoutARealDeclarationIsReported

None.

###### Obligations


##### Covers

P11

```text
Made-up fields claim a unit read but take no unit, only a level or only a number.
```

```text
The schema is not built and the field is named.
```

```text
A check that cannot know its unit cannot ship.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/EveryActionDeclaresItsAccessArchitectureTest\.cs

AUnitReadThatCannotTellWhichUnitStopsTheSchemaBuild

None.

###### Obligations


##### Covers

P1

```text
Every kind of access requirement is translated for levels 0, 1, 2 and 3.
```

```text
Each gives the right that the REST addresses use.
```

```text
The same people may read a unit as before.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Contracts\/RightOnLevelTest\.cs

RightOnLevelTest

None.

###### Obligations






##### Covers

P10

```text
The address is asked with a valid key, with no key and with a wrong key.
```

```text
The key of a reader gets the list; the others get 401.
```

```text
Scripts with a key keep working and strangers stay out.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Reports\/GraphQlAddressWireContractTest\.cs

A\_key\_reads\_what\_its\_owner\_may\_read\_and\_a\_caller\_with\_no\_key\_or\_a\_wrong\_one\_is\_not\_signed\_in

None.

###### Obligations


##### Covers

P10

```text
Sign-in is on and no premium license covers it.
```

```text
403 with the same text as another address of the server.
```

```text
Blocked mode closes the new address too.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Reports\/GraphQlAddressWireContractTest\.cs

In\_blocked\_mode\_the\_address\_refuses\_as\_the\_other\_addresses\_do

None.

###### Obligations


##### Covers

P10

```text
The address gets a GET, a plain text body, a list of requests and a body one byte too large.
```

```text
405, 415, 400 and 413, the refused bodies with an error in GraphQL shape.
```

```text
Only a proper request reaches the data.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Reports\/GraphQlAddressWireContractTest\.cs

Only\_a\_JSON\_body\_that\_is\_posted\_reaches\_the\_schema

None.

###### Obligations


##### Covers

P10

```text
Bodies with a query alone, with a name and variables, with both null, and with an unknown property are read.
```

```text
Query, name and variables are taken as sent.
```

```text
Every usual client is understood.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/Host\/GraphQlRequestBodyTest\.cs

A\_body\_with\_query\_text\_is\_a\_request

None.

###### Obligations



##### Covers

P10

```text
Broken JSON, an empty body, a list, a plain value, properties of the wrong kind, half a character in the query, the operation name or the name of a property, and text that is not sent as UTF-8 are read.
```

```text
Each is refused with 400.
```

```text
A caller learns that the request is wrong, not that the server failed.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/Host\/GraphQlRequestBodyTest\.cs

Any\_other\_body\_is\_a\_bad\_request\; A\_body\_in\_another\_encoding\_than\_UTF\_8\_is\_a\_bad\_request

None.

###### Obligations





##### Covers

P10

```text
A body of exactly 102400 bytes, one byte more, and an endless one are read without a stated length.
```

```text
The first is taken, the second is refused with 413, and reading stops at the limit.
```

```text
Nobody fills the memory of the server.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/Host\/GraphQlRequestBodyTest\.cs

A\_body\_of\_exactly\_the\_limit\_is\_taken\_and\_one\_byte\_more\_is\_too\_large\; Reading\_stops\_once\_the\_body\_is\_above\_the\_limit

None.

###### Obligations



##### Covers

P10

```text
Operation names that are plain, start with an underscore or have 100 characters, and nine texts that are no such name.
```

```text
The three names are kept; the nine become unnamed.
```

```text
Nobody can forge a log entry.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/Host\/GraphQlRequestBodyTest\.cs

An\_operation\_name\_stands\_in\_the\_log\_as\_sent\; Any\_other\_operation\_name\_is\_unnamed\_in\_the\_log

None.

###### Obligations






##### Covers

P1

```text
The frontend posts a question to the server and, in the desktop app, before and after the server has started.
```

```text
It waits for the start, then always uses the one address, sends the query, its name and the variables, and hands on the data.
```

```text
Reports load on a server and in the desktop app.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/services\/Api\/askGraphQl\.test\.ts

reaches the one address of the server with every question\, early or late\; waits until the server has started\, then reaches it where it listens\, early or late\; posts the query\, its name for the server\'s log and its variables\, and hands on the data

None.

###### Obligations

None.

##### Covers

P9

```text
The answer is a named refusal, a blocked-mode refusal, an unexpected error with status 200, or a web page.
```

```text
Only the two named refusals carry their reason; every other failure is one the screens already know.
```

```text
Each failure gets the look it has today.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/services\/Api\/askGraphQl\.test\.ts

fails with the reason \%s when the answer names it\; does not take blocked mode for a unit that may not be read\; fails for no named reason on an unexpected error \%s\, though the status is 200\; says that the page is outdated when it is answered with a web page

None.

###### Obligations

None.

##### Covers

P1

```text
The frontend reads the two committed sample answers.
```

```text
The list as the screens know it, with level and number filled and nothing made up for an unknown value; the refusal with its reason.
```

```text
The list shows the same facts as before.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/ReportsApi\.test\.ts

reads the server\'s list as the screens know it\, with the unit each report is on\; fails with the reason not\-allowed on the server\'s refusal

None.

###### Obligations


##### Covers

P1

```text
A shown list is read again after the right was taken away.
```

```text
You don't have access to these reports. in place of the list, no Retry, and no second question.
```

```text
The reader learns at once why the list is gone.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportsTab\.access\.test\.tsx

replaces the list by the no\-access text once access is gone\, and does not ask again

```text
The text stands in another style or place than the message about a missing report.
```

###### Obligations

None.

##### Covers

P9

```text
Blocked mode refuses the list with status 403.
```

```text
The could-not-load text with Retry, not the no-access text.
```

```text
Blocked mode looks as it does today.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportsTab\.access\.test\.tsx

says that the reports could not be loaded\, with Retry\, when blocked mode refuses with the same status

None.

###### Obligations

None.

##### Covers

P11

```text
A query of the frontend asks for a field the committed schema does not have.
```

```text
The frontend build stops and names the query and the field.
```

```text
A wrong question never reaches a user.
```

##### Disposition

Tested

Lighthouse\.Frontend\/codegen\.ts

The step of the frontend build that generates the types of the queries

```text
Nothing has observed this yet: the craft creates this step, and must show once that a query with an unknown field stops the build and is named.
```

###### Obligations


##### Covers

P11

```text
The compiled modules are read for uses of another module outside its published types.
```

```text
Every such use is on the known list, so a new one is named.
```

```text
No module can quietly depend on the inside of another.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsArchUnitTest\.cs

EveryEdgeFromOneContextIntoAnotherOutsideItsContracts\_IsListed\_AndEveryListedEdgeIsStillMade

None.

###### Obligations


##### Covers

P1

```text
The compiled reports module is read for any use of the signed-in caller.
```

```text
There is none.
```

```text
Who may read is decided in one place for every unit.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleArchUnitTest\.cs

The\_Reports\_module\_never\_sees\_who\_is\_asking

None.

###### Obligations


##### Covers

P10

```text
The address runs a named request and one whose name holds a line break and more text.
```

```text
The log names the first; for the second it says unnamed and repeats nothing of the text.
```

```text
An operator finds a failing screen in the log, and nobody can forge an entry.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Reports\/GraphQlAddressWireContractTest\.cs

The\_log\_names\_the\_operation\_but\_never\_repeats\_a\_text\_that\_is\_no\_name

```text
The name is logged at a level that a normal installation does not show.
```

###### Obligations


## Expectations

### Rows

#### E1

##### Promises

P1

```text
A person who may read a unit opens its Reports tab, on the lowest level and on a higher level, and sees exactly that unit's reports with the same names, types and created dates the REST address gives for that unit; a unit with no reports shows the empty message as before. A caller of the GraphQL address with the same right gets the same list.
```

```text
Tests with prepared data do not see a running Lighthouse with several levels and real sign-in: a report of another unit in the list, a level beyond the first ones working differently, or the tab and the GraphQL address disagreeing with the REST address.
```

None.

None.

None.

#### E2

##### Promises

P1

```text
A signed-in API caller without the right to read a unit who asks the GraphQL address for its reports gets 'not allowed' and no report data, and gets the same answer for a unit number that does not exist, so the answer does not reveal whether the unit exists.
```

```text
Tests of the refusal do not compare the two full responses as a caller sees them: a difference in message, code, path or extra data can still reveal that the unit exists.
```

None.

None.

None.

#### E3

##### Promises

P1

```text
When a person's right to read a unit is removed while its page is open, the next load of the report list shows 'You don't have access to these reports.' and no longer shows the reports loaded before. Opening the unit page without the right still stops with the page's existing message, as today.
```

```text
Tests of the list alone do not see a real right being removed during an open session: old rows that stay on screen, a generic failure message instead of this text, or a changed message on the unit page.
```

None.

yes

None.

#### E4

##### Promises

P2

```text
A caller who may read gets 'not found' for a unit number that does not exist on the named level, also when a unit with that number exists on another level, and receives none of that other unit's reports.
```

```text
Tests with chosen numbers may not see the collision in a running Lighthouse where numbers overlap between levels, or that each level combination behaves the same.
```

None.

None.

None.

#### E5

##### Promises

P9

```text
While the report list is slow to arrive, the Reports tab shows the same waiting look as before this change; when the request fails, it shows the same failure look as before, not an empty list, the no-access text or old rows.
```

```text
Component tests with a replaced data source do not see the real browser with a slow or failing GraphQL request, for example an error returned inside a successful response that looks like an empty list, or extra delay from retries.
```

None.

None.

None.

#### E6

##### Promises

P10

```text
With sign-in switched on, a caller who is not signed in, or who sends a wrong API key, is refused by the GraphQL address as by the REST address and receives no report data.
```

```text
Tests with a replaced sign-in do not see the running server's real sign-in setup, including other ways to reach the address such as a GET request or a browser tool served at the same address.
```

None.

None.

None.

#### E7

##### Promises

P10

```text
A caller with a valid API key gets the report list from the GraphQL address, and a key with limited access gets the same permit or refusal for each unit as it gets from the REST address.
```

```text
Tests with a simulated key do not see a real key created in the product, in particular a limited key whose owner has wider rights.
```

None.

None.

None.

#### E8

##### Promises

P10

```text
In blocked mode (sign-in on, no valid Premium licence) the GraphQL address refuses a request for a unit's reports, as the REST address does, and returns no report data.
```

```text
Tests that set the mode artificially do not see a running Lighthouse that is really without a licence.
```

None.

yes

None.

#### E9

##### Promises

P10

```text
When the server fails unexpectedly while it answers a request for reports, for example because its own database cannot be read, the GraphQL response reports a general error and shows no stack trace, exception text, database wording or file path; a malformed query shows no such internals either.
```

```text
Tests that inject one chosen fault do not see what a real failure in a released, running server puts into the response.
```

None.

yes

None.

#### E10

##### Promises

P11

```text
In a disposable copy of the delivered candidate, when a field that the report list asks for is removed or renamed in the published GraphQL schema, the frontend build or the fast tests fail and the message names that field.
```

```text
A passing build on the matching schema does not show that a mismatch is caught at all, or that the message names the field.
```

None.

None.

None.

### Waivers

None.

## Charter

None.

## Examination

### E1

met

#### Observations

```text
graphql-reports-show list (real throwaway server, real browser): for units on levels 1, 2, 3, incl. level 2 no. 1 and level 3 no. 2 sharing numbers with level 1 units, REST, GraphQL and the Reports tab show the same reports, names, types, created dates (level 1 no. 1: ids 1-4, 2026-12-13/12-02/11-22/11-10; level 3 no. 2: ids 19-22 incl. one 'Not supported in this version' in the tab). Level 2 no. 4: REST [], GraphQL [], tab 'No reports yet.'; reader Sam: 'No reports yet. A Portfolio Admin can create one.'
```

### E2

met

#### Observations

```text
graphql-reports-show refusals: Sam without the right, stored unit vs number 987654 on levels 1, 2, 3: both 'You are not allowed to read this unit.' code not-allowed, data unit null; 'difference in status: none; in body: none, the same text; in headers: none'. Alex: every number on every level where none is stored gives 'No such unit.' code not-found, also when the number exists on another level (number 3 on levels 1 and 3, number 2 on level 2), with no reports of the other unit; stored ones give only their own reports.
```

### E3

met

#### Observations

```text
graphql-reports-show right-removed (real right removed, tab open), levels 1, 2, 3: next load ends in state error with text 'You don't have access to these reports.' and no rows (after 0.1 s; levels 1 and 2 show old rows dimmed under a spinner only while loading). Opening the page again: no list; 'This team is unavailable or you no longer have access. Contact a System Admin if you need access restored.' (portfolio wording on levels 2, 3).
```

### E4

met

#### Observations

```text
graphql-reports-show refusals: Sam without the right, stored unit vs number 987654 on levels 1, 2, 3: both 'You are not allowed to read this unit.' code not-allowed, data unit null; 'difference in status: none; in body: none, the same text; in headers: none'. Alex: every number on every level where none is stored gives 'No such unit.' code not-found, also when the number exists on another level (number 3 on levels 1 and 3, number 2 on level 2), with no reports of the other unit; stored ones give only their own reports.
```

### E5

met

#### Observations

```text
graphql-reports-show slow-and-failing: pages before this change (REST) and pages now (GraphQL) look the same for a 5 s delay (spinner; dimmed 0.4 rows on return), a 500 and a broken connection (3 requests, 'Reports couldn't be loaded. Reload to try again. Retry', no rows). Now, 200 with an error and no data, and 200 with an error beside an empty list, also show that failure text, not an empty list or no-access text.
```

### E6

met

#### Observations

```text
graphql-reports-show sign-in: no key, empty key, made-up key, unknown key in right form, real key with last char changed, made-up cookie, made-up bearer: GraphQL 401 empty body, same as REST. GET/HEAD/OPTIONS/PUT /api/graphql, /ui, /schema, ?sdl and a browser address bar unsigned: 401, no data. With a valid key: GET 405, text/plain 415, introspection refused. POST /graphql (no /api): unsigned 302, valid key 500 empty body.
```

### E7

met

#### Observations

```text
graphql-reports-show keys: Alex full key, two limited keys of Alex (owner may read all), Sam full key and limited key: for every unit on levels 1-3 and number 987654, GraphQL permits exactly where REST returns 200 with the same report ids and refuses (not-allowed or not-found) where REST returns 404. Alex's key limited to level 1 no. 1 is refused level 2 no. 1. Deleted key: REST 401, GraphQL 401.
```

### E8

met

#### Observations

```text
graphql-reports-show no-licence: licence removed, server restarted, mode 'Blocked'. GraphQL with valid key: 403 'Access denied: Premium license required for authentication feature.' (text/plain); no key 401. REST unit reports with valid key: 404 problem+json; REST teams and reports: 403 same text. No report data.
```

### E9

met

#### Observations

```text
graphql-reports-show server-failure: Reports table removed under a running server: GraphQL 200, errors 'Unexpected Execution Error' path unit.reports, data unit null, while the server log held SqliteException 'no such table: Reports'. Database file overwritten: GraphQL 500 empty body. Malformed queries and bodies: parser/validation messages or 400/413 text; no stack trace, exception text, database wording or file path in any response. A wrong operationName still ran the query and returned data.
```

### E10

met

#### Observations

```text
probe graphql-schema-break-show (disposable copy, pnpm build). Unchanged schema: exit 0. Field 'name' of a report removed: exit 1, 'Cannot query field "name" on type "ReportSummary"'. 'createdOn' renamed to 'createdDay': exit 1, 'Cannot query field "createdOn" on type "ReportSummary". Did you mean "createdDay"?'. 'communityCap' removed: exit 1, 'Cannot query field "communityCap" on type "UnitReports"'. 'reports' of a unit renamed 'reportList': exit 1, 'Cannot query field "reports" on type "Unit"'. Each names unitReportsQuery.ts and line.
```
