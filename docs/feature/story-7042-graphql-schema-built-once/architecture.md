# Architecture brief: story\-7042\-graphql\-schema\-built\-once

## Paradigm

object_oriented

## Shared records

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/TheSchemaLighthouseBuilds\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/GraphQlAtThePortTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/CasesShareOneGraphQlSchemaTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter (FullyQualifiedName~CasesShareOneGraphQlSchemaTest|FullyQualifiedName~TheSchemaIsHandedOnlyTheLogTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/TheSchemaIsHandedOnlyTheLogTest\.cs

None.

None.

#### Public oracle

```text
Run the tests that ask the GraphQL schema in process, and have two cases that are alive at the same time ask in turn
```

```text
Both are answered by the same schema; each answers from its own database and stand-ins, a field one of them added is unknown to the other, and an unexpected error is in the log of the case it happened in only
```

```text
A case builds the schema again, or a case sees data, a stand-in, an added field or a log line of another case
```

##### Promises

P1

P2

P3

P4

P5

P6

#### Prefactoring

None.

#### Records

##### Decisions

```text
One schema per run, not per class: nothing in it belongs to a class.
```

```text
TheSchemaLighthouseBuilds owns the shared schema in a file of its own. Without an addition it hands out the shared one, with an addition a new one; the tests that only read the schema use it the same way.
```

```text
The shared schema gets a logger factory that passes each line on to the case that is asking. WhenAsked names that case in an AsyncLocal before it runs the query, because classes run in parallel.
```

```text
A case builds a schema of its own exactly when it passes moreSchema. Stand-ins for services never need one: each request brings the services of its case.
```

```text
The container of a case keeps its GraphQL registrations: it needs the data loaders, and some tests build a container from the same registrations.
```

```text
A rule fails when the product hands the schema any service other than ILoggerFactory, because such a service would come from the shared container unnoticed.
```

##### Constraints

```text
No production code changes, and the methods a test class calls on GraphQlAtThePortTest keep their names and arguments (maintainer decisions M1 and M2).
```

##### Reuse

TheSchemaLighthouseBuilds

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/GraphQlAtThePortTest\.cs\:386

Extend

```text
It already builds the schema from complete registrations, and CommittedGraphQlSchemaTest proves that its schema is the committed one.
```

##### Impact

test\-base\-class

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/GraphQlAtThePortTest\.cs

Changed

```text
WhenAsked asks the shared schema; the class that builds schemas moves to its own file.
```

test\-classes

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance

UnchangedCompatible

```text
52 classes use the base class and call the same methods; a prototype passed all 674 cases unchanged.
```

##### Agreement

None.

##### Not applicable

agreement

```text
No schema, wire format or stored data changes; only test code does.
```

contract_tests

```text
Everything runs inside one test assembly.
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

None.

##### Contract tests

None.

## ADRs

None.
