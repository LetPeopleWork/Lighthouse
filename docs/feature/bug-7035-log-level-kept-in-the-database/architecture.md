# Architecture brief: bug\-7035\-log\-level\-kept\-in\-the\-database

## Paradigm

object_oriented

## Shared records

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Logging\/ILogLevelStore\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Logging\/LogLevelStore\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Logging\/LogLevelSetting\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Logging\/ILogLevelSetting\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Logging\/LogLevelRegistration\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Logging\/SerilogLogConfiguration\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/appsettings\.json

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/appsettings\.Development\.json

Extend

None.

docs\/settings\/logs\.md

Extend

None.

docs\/Installation\/configuration\.md

Extend

None.

Lighthouse\.EndToEndTests\/perf\/helpers\/collect\.ts

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Logging\/LogLevelIsKeptInTheDatabaseTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~Acceptance.Logging.LogLevelIsKeptInTheDatabaseTest
```

#### Supports

None.

None.

None.

#### Public oracle

```text
POST /api/latest/logs/level with Warning on an instance that cannot write its settings files, then a restart of the instance on the same database
```

```text
No error is logged; the level is Warning at once and after the restart. With no saved level the configured level is taken over once, and with none configured either the level is Warning
```

```text
An error entry about the settings file, a level that falls back after the restart, a configured level that wins over the saved one, or a start whose log no longer shows the address of Lighthouse
```

##### Promises

P1

P2

P3

P4

P5

#### Prefactoring

None.

#### Records

None.

## ADRs

None.
