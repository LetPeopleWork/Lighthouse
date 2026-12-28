# ADR-308: The REST API takes no token of the identity provider

- **Status**: Proposed (2026-12-28)
- **Feature**: Epic #6749
- **Supersedes**: ADR-079, when it ships
- **Amends**: ADR-085 (its `oauth` mode ends)

## Context

ADR-079 let REST accept a token of the instance's identity provider, for the separate MCP package. Its audience is checked only when one is configured.
Without one, a token made for another application of the same company opens Lighthouse. The built-in MCP endpoint takes API keys (ADR-306) and does not need this.

## Decision

```text
1. The bearer sign-in goes: its scheme, its settings, its branch in the scheme choice and its package.
2. Two ways in remain: the browser with its cookie, scripts and assistants with X-Api-Key.
3. A request with a bearer and nothing else is treated as not signed in: 401. A bearer beside a valid API key is ignored.
4. In the chart, mcp.auth.mode: oauth is refused with a sentence that names the built-in endpoint. The apikey mode keeps working.
```

## Alternatives

- **Keep it, but demand an audience.** Closes the gap, but keeps a second sign-in with a single user, a deprecated package. **Rejected** by the maintainer.
- **Remove it only together with the old packages.** The gap would stay open for that long. **Rejected.**

## Consequences

- **Good**: no credential that was issued for something else opens Lighthouse.
- **Bad**: whoever runs the old MCP package with OAuth, or a script with such a token, has to change before the update. The release notes say so.
