# Mutation testing: 6960 (GraphQL foundation, list of a unit's reports)

The gate is 80 % on both stacks. Both are above it, and every survivor is sorted below.

| Stack | First run (2026-12-24) | Final |
|---|---|---|
| Backend (Stryker.NET) | 89.09 % | 89.09 %, not run again: the tests written after it were proven by breaking the code by hand |
| Frontend (StrykerJS) | 73.0 % | 95.0 % (2026-12-25) |

`GraphQlAddressWireContractTest` starts a host and is in the backend filter on purpose: nothing below the host sees the endpoint.

## Tests this led to

| Test | What nothing noticed before |
|---|---|
| `AFieldWithTheReadRightNamesItsUnitTest` | A guarded field that names only the level, only the number, or neither (`UnitAccessCheck` 47 to 57) |
| `CallersMistakeOverGraphQlTest`, a refused read | An ordinary refusal logged as a failure of Lighthouse (`UnexpectedGraphQlErrors` 17) |
| `reportReadFailures.test.ts` | When a failed report read is asked for again |
| `askGraphQl.unusualAnswers.test.ts` | An answer without data, without a reason, or for a question without a name; a unit answered with nothing |

## Survivors that stay

| Where | Why |
|---|---|
| `UnitAccessCheck` 38 (2) | Both members carry the same attribute on every field of the schema |
| `GraphQlRequestBody` 45, 48, 60 | Equivalent: the wrong kind of value throws on reading, and that is refused with 400 just the same |
| `GraphQlEndpoint` 65, `UnexpectedGraphQlErrors` 23 and 27 | Wording of a message or of a log entry, and one entry below the level of an error |
| `BlockedModeFilter` 34, 41 and `RbacGuardAttribute` 57 | REST code from before this Story; only the shared refusal and mapping moved |
| `DataGridToolbar` 65 | Equivalent: without the early return a timer sets an empty value to empty again |
| `ReportsTab` 122 | Equivalent on screen: with nothing loaded there is nothing to dim, and the spinner shows either way |
| `reportReadFailures` 4 | Not real: the runner does not reload a value that is set once per file. Emptied by hand, two tests fail |
| `useOwnerReports` 10 | The app always sets its defaults for queries |
| `askGraphQl` 30 | One or several spaces before the name; our queries have one |

## Backend, raw

```
GraphQlBlockedMode.cs {'Killed': 2}
UnitAccessCheck.cs {'Killed': 15, 'Survived': 4, 'NoCoverage': 2}
    Survived 38 Null coalescing mutation (left to right) | => (field.ResolverMember ?? field.Member)?.GetCustomAttribute<UnitReadAttribute>() is not null; => field.Member?? field.ResolverMember
    Survived 38 Null coalescing mutation (remove right) | => (field.ResolverMember ?? field.Member)?.GetCustomAttribute<UnitReadAttribute>() is not null; => field.ResolverMember
    Survived 47 Logical mutation | if (Takes(field, LevelArgument) && Takes(field, NumberArgument)) => Takes(field, LevelArgument) || Takes(field, NumberArgument)
    NoCoverage 52 Statement mutation | throw new SchemaException(SchemaErrorBuilder.New() => ;
    NoCoverage 53 String mutation | .SetMessage($"The field {type.Name}.{field.Name} asks for the read right on a unit, but nothing says which unit. Put it  => $""
    Survived 57 Equality mutation | private static bool Takes(ObjectFieldConfiguration field, string argument) => field.Arguments.Any(taken => taken.Name == => taken.Name != argument
BlockedModeFilter.cs {'Killed': 11, 'NoCoverage': 1, 'Survived': 2}
    NoCoverage 34 String mutation | var path = context.HttpContext.Request.Path.Value ?? string.Empty; => "Stryker was here!"
    Survived 41 Statement mutation | logger.LogDebug("Blocked-mode access denied for path: {Path}", path); => ;
    Survived 41 String mutation | logger.LogDebug("Blocked-mode access denied for path: {Path}", path); => ""
RbacGuardAttribute.cs {'Killed': 37, 'NoCoverage': 1}
    NoCoverage 57 Statement mutation | return; => ;
RightOnLevel.cs {'Killed': 9}
UnitQuery.cs {'Killed': 3}
UnitType.cs {'Killed': 6}
ReportSummaryType.cs {'Killed': 8}
UnitReportsField.cs {'Killed': 1}
GraphQlApi.cs {'Killed': 3}
GraphQlEndpoint.cs {'Killed': 12, 'Survived': 1}
    Survived 65 String mutation | StatusCodes.Status415UnsupportedMediaType => "The request body must be JSON. Send it with the content type application/j => ""
GraphQlRequestBody.cs {'Killed': 35, 'Timeout': 1, 'Survived': 3}
    Survived 45 Conditional (true) mutation | return document.RootElement.ValueKind == JsonValueKind.Object ? From(document.RootElement) : null; => (true?From(document.RootElement) :null)
    Survived 48 Block removal mutation | { => {}
    Survived 60 Logical mutation | if (query is not { ValueKind: JsonValueKind.String } => query is not { ValueKind: JsonValueKind.String }                 && operationName is not (
UnexpectedGraphQlErrors.cs {'Killed': 4, 'Survived': 4}
    Survived 17 Block removal mutation | { => {}
    Survived 23 Statement mutation | logger.LogInformation(error.Exception, "A GraphQL request sent a value that cannot be read"); => ;
    Survived 23 String mutation | logger.LogInformation(error.Exception, "A GraphQL request sent a value that cannot be read"); => ""
    Survived 27 String mutation | logger.LogError(error.Exception, "A GraphQL request failed unexpectedly at {Path}", error.Path); => ""
{'Killed': 146, 'Survived': 14, 'NoCoverage': 4, 'Timeout': 1} score 89.09
```

## Frontend, raw

```
DataGridToolbar.tsx {'Killed': 6, 'Survived': 1}
    Survived 65 ConditionalExpression | if (lastCopy === null) return; => false
ReportsApi.ts {'Killed': 17}
ReportsTab.tsx {'Survived': 1, 'Killed': 5}
    Survived 122 ConditionalExpression | hasContentToDim={data !== undefined} => true
reportReadFailures.ts {'Survived': 1, 'Killed': 30}
    Survived 4 ArrayDeclaration | const REFUSALS_THAT_DO_NOT_CHANGE = new Set<string | number>([404, 422]); => []
useOwnerReports.ts {'Killed': 3, 'Survived': 1}
    Survived 10 OptionalChaining | const usualRetry = useQueryClient().getDefaultOptions().queries?.retry; => useQueryClient().getDefaultOptions().queries.retry
askGraphQl.ts {'Killed': 34, 'Survived': 1}
    Survived 30 Regex | /^\s*(?:query|mutation)\s+(\w+)/.exec(query)?.[1]; => /^\s*(?:query|mutation)\s(\w+)/
{'Killed': 95, 'Survived': 5} score 95.0
```
