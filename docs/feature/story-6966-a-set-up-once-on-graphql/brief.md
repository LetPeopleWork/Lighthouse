# Product brief: story\-6966\-a\-set\-up\-once\-on\-graphql

## Request

```text
Organisation setup moves to GraphQL. Levels, units and their settings. Also: terminology, blackout periods and their recurring rules, app settings (data freshness, Feature ordering), optional features, connection mappings, and the suggestions for item types and states. The module's frontend code lives in its own folder and uses the generated types; its hand-written API models and REST service go away. The frontend module is used only through its index.ts from the start. Its queries and mutations, with its own schema types and real enums, live in the backend module. Its non-HTTP logic leaves the controllers and DTOs first. Its REST endpoints are marked deprecated. This feature is part A of the Story: what is set up once (words, switches, data freshness, calendar, levels, item types and defaults per connection).
```

## Work

L

```text
What an organisation sets up once is read and changed over GraphQL by the app, with the rules, rights and sentences of today
```

### Rework

None.

## Promises

### P1

Outcome

```text
Every page shows the organisation's own words, and the built-in ones when they cannot be read
```

#### Amendment

None.

### P2

Outcome

```text
Changing words, the calendar and level names needs a System Admin and Premium, as today. A refusal says which of the two is missing
```

#### Amendment

None.

### P3

Outcome

```text
Blackout days and recurring rules can be read by everyone signed in, and changed under today's rules. Forecasts and charts react as before
```

#### Amendment

None.

### P4

Outcome

```text
Data freshness is set per level, and switches in Settings keep their Premium rule
```

#### Amendment

None.

### P5

Outcome

```text
A level can be added, renamed and removed under today's rules: only the top one, only when empty, a third one needs Premium
```

#### Amendment

None.

### P6

Outcome

```text
Item types can be added to and removed from a level of a connection. The admin sees who stops reading, and a change by someone else in between is refused. When the units that read a type cannot be loaded, the dialog says so with Retry, and the type cannot be removed until they are shown
```

#### Amendment

None.

### P7

Outcome

```text
Defaults of a level are saved as a whole or not at all, and every reason against it is named
```

#### Amendment

None.

### P8

Outcome

```text
A mapping can be previewed and copied from another connection of the same kind
```

#### Amendment

None.

### P9

Outcome

```text
The REST addresses answer as before; those with a replacement are marked deprecated
```

#### Amendment

None.

## Scope

None.

## Decisions

None.

## Journey

None.

## Slices

### S1

```text
Words, switches and data freshness are read and changed over GraphQL in every page that shows or sets them, and every unit can be refreshed from there
```

#### Promises

P1

P2

P4

P9

#### Depends on

None.

#### Slice work

None.

### S2

```text
Blackout days and recurring rules are read and changed over GraphQL in Settings, and the charts and forecasts that show them follow
```

#### Promises

P2

P3

P9

#### Depends on

S1

#### Slice work

None.

### S3

```text
Levels and the notes after an upgrade are read and changed over GraphQL, and every page names its levels from there
```

#### Promises

P2

P5

P9

#### Depends on

S1

#### Slice work

None.

### S4

```text
The item types and the defaults of a connection's levels are read and changed over GraphQL, in Settings and when a connection is created
```

#### Promises

P6

P7

P9

#### Depends on

S1

#### Slice work

None.

### S5

```text
A connection's mapping is previewed and copied over GraphQL, and the app no longer calls the REST addresses of this part
```

#### Promises

P8

P9

#### Depends on

S4

#### Slice work

None.
