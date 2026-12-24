# Acceptance brief: epic\-6959\-graphql\-foundation\-and\-reports

## Slices

None.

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

None.
