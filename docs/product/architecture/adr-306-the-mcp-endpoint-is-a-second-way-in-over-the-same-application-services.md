# ADR-306: The MCP endpoint is a second way in, over the same application services

- **Status**: Proposed (2026-12-28)
- **Feature**: Epic #6749
- **Relies on**: ADR-270 (contexts and layout), ADR-301 (GraphQL, module by module), ADR-302 (one metrics service for every unit)
- **Will replace**: ADR-085 (the separate MCP workload in the chart), once the old packages are removed

## Context

An assistant such as Claude Code asks Lighthouse questions over MCP. Today a separate package translates MCP into REST calls. The maintainer
decided that the Lighthouse server answers MCP itself, that an admin can switch it on and off, and that nine tools follow the questions
people ask, not the shape of the API. REST is being replaced by GraphQL at the same time.

`ModelContextProtocol.AspNetCore` 2.5.0 is the .NET library for it (Apache-2.0, built for .NET 11). Its default mode keeps nothing between two
requests, so any server process can answer any request. Protocol version 2026-07-28 knows no other mode.

## Decision

```text
1. The server answers MCP at POST /mcp, with the official library, in its mode without sessions. No Redis, no sticky routing.
2. A tool is a driving adapter. It lives in Adapters/Mcp of the module whose question it answers. A tool that needs two modules lives in
   the one that may already depend on the other. Platform/Host holds the shared set-up, as it does for GraphQL.
3. A tool and a GraphQL field call the same application service. Neither calls the other, and neither calls a controller.
4. A tool calculates nothing. What is missing today (days blocked, how long a signal has been firing) is added to the module that owns it,
   where the web app and GraphQL can use it as well.
5. A tool takes names. One lookup turns a name into a unit, among the units the caller may read, on any level. A tool never gets a unit in
   another way, so an unreadable unit cannot be reached.
6. Every list has a limit and says how many there are in total. No tool returns a value per day for a long range.
7. What a tool refuses, it says as a sentence in the tool's answer.
8. Where sign-in is on, /mcp takes the existing X-Api-Key, with the key's scopes and its owner's rights, and nothing else. Where sign-in is off,
   it takes no key, like the web app there.
9. An admin switches MCP on and off with an optional feature, off by default. While it is off, /mcp answers 404, checked before the sign-in. Switch, key and rights are
   read on every request; nothing is kept between two requests.
10. Every request with an Origin header is refused. Only a browser sends one, and comparing it with Lighthouse's own address would not stop a forged host name.
11. Every answer that names another unit leaves out the ones the caller may not read. Items and Deliveries are searched in readable units only.
```

## Alternatives

- **Keep the separate package and only host it for people.** Two versions to keep in step, and it breaks when REST goes. **Rejected.**
- **One tool per API call.** Many tools fill the assistant's memory and leave the calculation to it. **Rejected** by the maintainer.
- **MCP tools that run GraphQL queries.** One layer less to write, but every tool would depend on a schema that still changes, and names,
  limits and refusal sentences would have to be added on top. **Rejected.**
- **All tools in one folder next to the controllers.** That folder is being emptied, module by module. **Rejected.**
- **Browser sign-in with tokens of its own.** Needs an authorization server inside Lighthouse. **Postponed** to Epic #7008, where Microsoft Copilot needs it.
- **Sessions in memory.** Needs every request of an assistant to reach the same process, and the newest protocol version has none. **Rejected.**

## Consequences

- **Good**: the assistant and the web app cannot disagree, because one service answers both.
- **Good**: runs with one process or several, with no extra set-up.
- **Bad**: an API key is typed in once by the person and lies in the assistant's settings. It has no expiry; deleting it ends the access.
- **Bad**: the server cannot prove that the person agreed to a vote. It relies on the assistant asking first. The newest protocol version lets a tool
  have the assistant ask in the middle of a call, but only some assistants support it, so nothing here depends on it.
- **Bad**: in the Helm chart the old workload takes the address `/mcp`. Whoever runs it has to turn it
  off (`mcp.enabled: false`) to use the built-in one.
- **Watch**: the library is young. Only `Adapters/Mcp` and `Platform/Host` may name its types.
