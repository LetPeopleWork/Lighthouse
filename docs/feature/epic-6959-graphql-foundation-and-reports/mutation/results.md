# Mutation testing: 6960 (GraphQL foundation, list of a unit's reports)

First runs on 2026-12-24, on commit `abc1b1b57`. The gate is 80 % on both stacks. **Triage is not finished**: the lists below are raw.

| Stack | Score |
|---|---|
| Backend (Stryker.NET) | 89.09 % |
| Frontend (StrykerJS) | 73.0 % |

`AFieldWithTheReadRightNamesItsUnitTest`, written after the backend run, covers the survivors in `UnitAccessCheck.cs` lines 47 to 57.
Breaking line 47 on purpose made two of its three cases fail.

`GraphQlAddressWireContractTest` starts a host and is in the filter on purpose: nothing below the host sees the endpoint.

## Backend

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

## Frontend

```
ReportsApi.ts {'NoCoverage': 1, 'Killed': 15, 'Survived': 1}
    NoCoverage 35 StringLiteral | if (unit === null) throw new ApiError(404, "No such unit."); => ""
    Survived 35 ConditionalExpression | if (unit === null) throw new ApiError(404, "No such unit."); => false
askGraphQl.ts {'NoCoverage': 3, 'Survived': 7, 'Killed': 25}
    NoCoverage 54 BlockStatement | if (!data) { => {}
    NoCoverage 56 StringLiteral | "INVALID_RESPONSE", => ""
    NoCoverage 57 StringLiteral | "Received an unexpected response from the server.", => ""
    Survived 30 OptionalChaining | /^\s*(?:query|mutation)\s+(\w+)/.exec(query)?.[1]; => /^\s*(?:query|mutation)\s+(\w+)/.exec(query)[1]
    Survived 30 Regex | /^\s*(?:query|mutation)\s+(\w+)/.exec(query)?.[1]; => /\s*(?:query|mutation)\s+(\w+)/
    Survived 30 Regex | /^\s*(?:query|mutation)\s+(\w+)/.exec(query)?.[1]; => /^\S*(?:query|mutation)\s+(\w+)/
    Survived 30 Regex | /^\s*(?:query|mutation)\s+(\w+)/.exec(query)?.[1]; => /^\s*(?:query|mutation)\s(\w+)/
    Survived 37 StringLiteral | : new ApiError("GRAPHQL_ERROR", message, reason); => ""
    Survived 33 OptionalChaining | const reason = extensions?.code; => extensions.code
    Survived 54 ConditionalExpression | if (!data) { => false
DataGridToolbar.tsx {'Killed': 6, 'Survived': 1}
    Survived 65 ConditionalExpression | if (lastCopy === null) return; => false
ReportsTab.tsx {'Killed': 5, 'Survived': 1}
    Survived 122 ConditionalExpression | hasContentToDim={data !== undefined} => true
reportReadFailures.ts {'Killed': 16, 'Survived': 12, 'Timeout': 3}
    Survived 12 ConditionalExpression | isAReadNotAllowed(error) || => true
    Survived 13 ConditionalExpression | (error instanceof ApiError && REFUSALS_THAT_DO_NOT_CHANGE.has(error.code)); => false
    Survived 13 LogicalOperator | (error instanceof ApiError && REFUSALS_THAT_DO_NOT_CHANGE.has(error.code)); => error instanceof ApiError || REFUSALS_THAT_DO_NOT_CHANGE.has(error.code)
    Survived 18 BlockStatement | (failureCount: number, error: Error): boolean => { => {}
    Survived 19 ConditionalExpression | if (isAFinalReadRefusal(error)) return false; => true
    Survived 20 ConditionalExpression | return typeof usualRetry === "number" => true
    Survived 20 ConditionalExpression | return typeof usualRetry === "number" => false
    Survived 20 EqualityOperator | return typeof usualRetry === "number" => typeof usualRetry !== "number"
    Survived 20 StringLiteral | return typeof usualRetry === "number" => ""
    Survived 21 ConditionalExpression | ? failureCount < usualRetry => false
    Survived 22 ConditionalExpression | : usualRetry === true; => false
    Survived 4 ArrayDeclaration | const REFUSALS_THAT_DO_NOT_CHANGE = new Set<string | number>([404, 422]); => []
useOwnerReports.ts {'Killed': 3, 'Survived': 1}
    Survived 10 OptionalChaining | const usualRetry = useQueryClient().getDefaultOptions().queries?.retry; => useQueryClient().getDefaultOptions().queries.retry
{'NoCoverage': 4, 'Killed': 70, 'Survived': 23, 'Timeout': 3} score 73.0
```
