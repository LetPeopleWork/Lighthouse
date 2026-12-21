# Product brief: story\-6750\-wizard\-types\-per\-level

## Request

```text
Story #6750 (Epic 6349 S5): a new connection starts with its tracker's own default types. The create-connection wizard proposes a fixed list of item types per level and saves the chosen types; the Levels table marks a level mapped on no connection as 'not set up yet'. Authority: docs/feature/epic-6349-shared-settings/feature-delta.md (M17, M24, M30, M33, M42) and design/design.md section 6.
```

## Work

M

```text
A new connection is usable at once: the first Team can be created right after the connection, and an admin sees which levels no connection maps.
```

### Rework

None.

## Promises

### P1

Outcome

```text
The create-connection wizard proposes a fixed list of item types per level for the chosen tracker (level 1: ServiceNow Incident, Jira Story and Bug, Azure DevOps User Story and Bug; the level right above: Jira Epic, Azure DevOps Feature, ServiceNow none; higher levels none), shows one row for every level the organisation has, and saves the types the admin keeps or changes so that Connection mapping shows them after Save. Linear and CSV skip the step. While the levels load the step shows a lone spinner; when they cannot be read it shows 'Could not read the levels. Try again.' with Try again and Next disabled.
```

#### Amendment

None.

### P2

Outcome

```text
The Levels table in Organization marks a level that no connection maps as 'not set up yet', with a link 'Set up in Connection mapping' to Connection mapping; it shows no marker while the mapping is loading, and 'Could not read' with Try again when it cannot be read, never 'not set up yet' by mistake; a level mapped on a connection has no marker.
```

#### Amendment

None.

## Scope

```text
Wizard step proposing fixed item types per level, saved with the connection; the ServiceNow end-to-end test uses it; the Levels table marker for a level mapped on no connection
```

```text
Reading types from the tracker; per-level write-back; the shared level defaults and the connection page changes (other Stories of Epic 6349); a proposed ServiceNow type on level 2 (M30); usage-data event (DV14)
```

## Decisions

None.

## Journey

None.

## Slices

### S1

```text
The wizard proposes the tracker's fixed types per level, saves the chosen types, and the ServiceNow end-to-end test no longer works around the missing types through the API
```

#### Promises

P1

#### Depends on

None.

#### Slice work

S

```text
A new ServiceNow or Jira or Azure DevOps connection is usable at once
```

##### Rework

None.

### S2

```text
The Levels table marks a level that no connection maps as not set up yet and links to Connection mapping
```

#### Promises

P2

#### Depends on

None.

#### Slice work

S

```text
An admin sees which level needs setting up
```

##### Rework

None.
