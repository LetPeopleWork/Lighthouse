# Mutation testing — 6995 (one migrated database, copied per test; 240 minutes everywhere)

Run 2026-12-28 on 8efdd71ec. The gate is an 80 % kill rate.

| Stack | Score | Tested | Killed | Survived | No coverage |
| --- | --- | --- | --- | --- | --- |
| Backend (Stryker.NET) | **100 %** | 12 | 12 | 0 | 0 |
| Frontend | N/A: the Story changes no frontend file | | | | |

Config: `stryker.6995.backend.json`. Each run took about four minutes, most of it building.

## Backend

Mutated: `Modules/OrganisationSetup/Domain/DataFreshness.cs`, the only production file the Story changes. The change is one number, the default of
240 instead of 300. Stryker has no mutation for it; `OneFreshnessValueTest` pins it for new installations and for added levels.

A first run scored 58 % (7 of 12). Its filter left out `Acceptance.OneStructure.OneFreshnessValueTest`, which holds the rules for when data is
due and for values below one minute. That class is an acceptance class, but it starts no web host and no container, so the second run includes it. No
test was added.

Three more mutations of line 34 do not compile, so they were never tested.
