---
title: API Versioning
layout: home
nav_order: 2
parent: Concepts
---

This page defines the REST API versioning contract used by external Lighthouse clients.

- TOC
{:toc}

# REST Will Be Retired

{: .important}
Lighthouse is moving from REST to [GraphQL](#graphql-may-still-change), one part at a time. When all parts have moved, the REST API is removed, `/api/v1` included. No address has been removed because of this move yet.

- **What happens first**: once a part of Lighthouse has moved, its REST addresses are marked as deprecated in the API description. They keep answering, but get nothing new. The addresses for [reports](../reports/reports.html) were the first ones, and the addresses for metrics followed.
- **What it means for your scripts**: a script that uses REST has to move to GraphQL before REST is removed. The [release notes](../releasenotes/releasenotes.html) will say when. The GraphQL schema can still change, so you don't have to move today.
- **The CLI and the MCP packages (stdio and HTTP)** use REST too. An MCP server over HTTP that is built into Lighthouse will replace them, see [AI and Automation](../aiintegration.html).

{: .note}
Versions after v26.12.23.1 no longer have `POST /api/v1/teams/update-all` and `POST /api/v1/portfolios/refresh-all`. Use `POST /api/v1/levels/refresh` instead: it updates every unit on every level, from the lowest level up.

# Stable External Contract
Until then, external clients must use `/api/v1`.

Examples:
- `/api/v1/version/updateSupported`
- `/api/v1/teams`
- `/api/v1/portfolios`
- `/api/v1/levels/{level}/units/{unit}` (any unit on any level: read, settings, save, refresh, delete)

`/api/v1` is the compatibility boundary for reusable client packages, CLI workflows, and hosted MCP integrations.

# Transition Contract
`/api/latest` exists for first-party and transition scenarios.

Examples:
- `/api/latest/version/updateSupported`
- `/api/latest/teams`

The unit routes under `/api/v1/levels/{level}/units` and the `/teams` and `/portfolios` routes answer alike for a unit of their level. The `/teams` and `/portfolios` routes are deprecated and stay until the Lighthouse clients move to the unit routes.

The routes for reports are marked deprecated as well, on every level, because the web app now uses [GraphQL](#graphql-may-still-change) for them. So are all routes below `/metrics`, on the `/teams` and the `/portfolios` routes, and all routes below `/forecast`. They all keep answering as before.

`/api/latest` can change as Lighthouse evolves and is not the stable contract for external integrations.

# GraphQL (May Still Change)

Lighthouse also answers GraphQL at `/api/graphql`. The web app reads and changes [reports](../reports/reports.html) and their notes through it, and also reads the charts and tiles of the Metrics tab with it. The forecasts, backtests and reality checks of the Forecasts tab run through it as well. More of the app follows step by step.

{: .important}
The GraphQL schema is not a stable contract yet: fields can change or go away with any release. Until it is, use `/api/v1` for scripts that must not break with an update, and plan to move them [before REST is retired](#rest-will-be-retired).

You can already try it with an [API key](../settings/apikeys.html), sent in the `X-Api-Key` header. Send one `POST` request with the content type `application/json`:

```bash
curl https://your-lighthouse/api/graphql \
  -H "X-Api-Key: $LIGHTHOUSE_API_KEY" \
  -H "Content-Type: application/json" \
  -d '{"query": "{ unit(level: 1, number: 7) { reports { reports { id name createdOn } } } }"}'
```

- `level` is the level of the unit, counted from 1 for the lowest one, and `number` is the unit's ID on it.
- A key sees the same units as over REST.
- A refusal for one unit comes back with the status `200`. Read `errors` in the answer: the code `not-allowed` means that you may not read this unit, whether or not it exists, and `not-found` means that there is no such unit.
- Other statuses mean that the request as a whole was not taken: `401` without a valid key, `403` when the instance has no valid license, `400`, `413` or `415` when the body is no GraphQL request, too large or not JSON.
- One request can be at most 100 KB large, and a request that asks for too much at once is refused.

The schema is not offered for download at this address. You find it as `Lighthouse.Frontend/schema.graphql` in the source code of your version.

# Legacy Unversioned Routes

Unversioned `/api/*` routes are not part of the supported API contract.

All API consumers should call `/api/v1/*` or `/api/latest/*`. The one exception is [GraphQL](#graphql-may-still-change).

# State Lists on Teams and Portfolios

The `toDoStates`, `doingStates` and `doneStates` lists on a Team's or Portfolio's settings hold the states your work tracking system reports, never the name of a [state mapping](../teams/edit.html#state-mappings). Earlier versions folded a mapping's states into its name; they no longer do.

- To show the lists the way the settings page and the charts do, read `toDoDisplayStates`, `doingDisplayStates` and `doneDisplayStates`. They are read-only: a save ignores them, so sending back the settings you fetched is safe.
- A save is refused with `400 Bad Request` when a mapping is named like a state that is listed next to the mapping's own states, when a mapping's states sit in more than one category, or when a wait state names only one of a mapping's states. The response names the clash and how to fix it.
- Lighthouse rewrites lists stored the old way once, on start-up, so a client reads raw states on every owner.

# Dates in the API

This part of the contract is easy to get wrong, so it is stated explicitly.

**A bare `YYYY-MM-DD` names a calendar day in the instance time zone.** Every metrics and forecast endpoint that takes or returns a date without a time component — `startDate` and `endDate` on the metrics endpoints, `date` on the drill-through endpoints, a delivery's target date, a forecast's projected date — means *that day as the Lighthouse instance reckons days*. It does not mean "midnight UTC", and it does not mean "midnight wherever the client happens to be".

Which zone that is, is an instance setting: see [Instance Time Zone](../Installation/configuration.html#instance-time-zone). Unless the operator configures one, it is the host zone of the instance — UTC for the official Docker image.

Two consequences for client authors:

- **Build a `YYYY-MM-DD` from local year/month/day parts, not from `toISOString()`.** `new Date(...).toISOString().split("T")[0]` converts to UTC first, so for any client east or west of the instance zone it silently sends the neighbouring day for part of every day. Ask the user for a day, send that day.
- **Read a `YYYY-MM-DD` back as a plain day, not as an instant.** Parsing it into a timestamp and re-rendering it in the viewer's zone can shift it by one day in either direction.

Fields that carry a **time component** are a different thing entirely and follow the opposite rule: they are **instants in UTC** (ISO-8601 with a `Z`) — creation and update stamps, sync bookkeeping, token expiry, blocked-transition timestamps. An instant has no time zone of its own and can safely be rendered in the viewer's local zone. A calendar day is *defined* by a time zone and must not be.
