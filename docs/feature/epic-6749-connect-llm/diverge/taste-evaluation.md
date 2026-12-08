# Taste evaluation — epic-6749-connect-llm

Verdict (revision 1): the in-server MCP endpoint with per-user API keys leads at 4.30; the same endpoint with Lighthouse issuing its own tokens follows at 4.05; then the Microsoft 365 API-plugin app 3.25, today's Clients MCP plus a UI command page 3.10, the synced Graph connector 2.85, the LetPeopleWork-run relay 2.40. The first place holds under all three weight sets (margin 0.25-0.28) and flips (3.85 vs 4.05) if declarative agents are the required Copilot surface (section 5). Handles appear only in the tables below.

typesafe: not called (Jev refused in this environment). Scores are local judgments.

## 1. DVF filter (1-5 each; eliminate total < 6)

| # | Handle | D | F | V | Total | Reason |
|---|---|---|---|---|---|---|
| 1 | toggle it on/off on the server (user-words) | 5 | 3 | 4 | 12 | D: serves Copilot Studio (API key header) and all coding hosts with one command, no install (OUT-1/2/3). F: MCP C# SDK v2 exists; Skills extension has no first-party .NET support (own `skills/list`/`skills/get` or a preview package); tools re-implemented in C#. V: version-matched by construction, retires mcp-http hosting. |
| 2 | In-server MCP with Lighthouse as OAuth server (coined) | 5 | 2 | 4 | 11 | D: zero-key connect, M365 DCR + Copilot Studio discovery. F: everything in 1 plus an OAuth AS (PRM, CIMD/DCR, consent, token store, refresh) inside a product that also ships as Standalone. |
| 3 | Clients MCP kept, server writes the connect command (coined) | 2 | 5 | 3 | 10 | D: Copilot still needs a hosted container (fails OUT-2/3 for the key case). F: UI page only. |
| 4 | Hosted relay run by LetPeopleWork (coined) | 3 | 2 | 2 | 7 | D: Copilot works, but customer traffic passes through a third party. (Internet reachability of the instance is NOT the reason: Options 1, 2, 3 and 5 need it for Copilot too, because Copilot runs in Microsoft's cloud.) F/V: a multi-tenant service to run, secure and pay for. |
| 5 | Copilot app package over the public API (coined) | 3 | 4 | 3 | 10 | D: Copilot only; admin must upload an app before any user can start. |
| 6 | Lighthouse data pushed into Copilot's index (coined) | 2 | 2 | 2 | 6 | D: read-only, stale snapshot, no setup job. F: RBAC → Entra ACL mapping. Survives at the threshold. |

No option eliminated.

## 2. Weights (locked before scoring)
Default set: DVF 30%, T1 Subtraction 20%, T2 Concept Count 20%, T3 Progressive Disclosure 15%, T4 Speed-as-Trust 15%.
Rationale: the users the job names are stakeholders (non-engineers) in consumer-style assistants, and engineers in coding assistants; neither the developer-tool nor the consumer column fits alone, so the default split is used. The other two sets are run as sensitivity only (section 5).

## 3. Scoring matrix

| # | Handle | DVF avg | T1 Sub | T2 Concept | T3 Prog | T4 Speed | Weighted |
|---|---|---|---|---|---|---|---|
| 1 | toggle it on/off on the server | 4.00 | 4 | 4 | 5 | 5 | **4.30** |
| 2 | In-server MCP with Lighthouse as OAuth server | 3.67 | 3 | 5 | 5 | 4 | **4.05** |
| 5 | Copilot app package over the public API | 3.33 | 3 | 3 | 3 | 4 | 3.25 |
| 3 | Clients MCP kept, server writes the connect command | 3.33 | 3 | 3 | 3 | 3 | 3.10 |
| 6 | Lighthouse data pushed into Copilot's index | 2.00 | 2 | 4 | 5 | 2 | 2.85 |
| 4 | Hosted relay run by LetPeopleWork | 2.33 | 2 | 2 | 3 | 3 | 2.40 |

Arithmetic (Option 1): 0.30×4.00 + 0.20×4 + 0.20×4 + 0.15×5 + 0.15×5 = 1.20+0.80+0.80+0.75+0.75 = 4.30.
Option 2: 1.10+0.60+1.00+0.75+0.60 = 4.05. Option 5: 1.00+0.60+0.60+0.45+0.60 = 3.25. Option 3: 1.00+0.60+0.60+0.45+0.45 = 3.10. Option 6: 0.60+0.40+0.80+0.75+0.30 = 2.85. Option 4: 0.70+0.40+0.40+0.45+0.45 = 2.40.

## 4. Score reasons per criterion

Rubric anchors (from nw-taste-evaluation): T1 Subtraction 5 = nothing removable, 3 = several removable parts, 1 = feature accumulation. T2 Concept count (first-time user) 5 = zero new concepts, 3 = two concepts, 1 = a new mental model. T3 Progressive disclosure 5 = first interaction is one action, 3 = two or three things exposed first, 1 = everything at once. T4 Speed-as-trust 5 = instant, 3 = noticeable latency with clear payoff, 1 = blocking, user cannot tell.

Option 1 T1 = 4 counts the steady state. The transition (stdio package and MCPB bundle beside the C# tools) is a temporary second implementation; scored as 3 it gives Option 1 = 4.10, still first by 0.05. DISCUSS sets its sunset condition.

| # | T1 Subtraction | T2 Concept count (first-time user) | T3 Progressive disclosure | T4 Speed-as-trust |
|---|---|---|---|---|
| 1 | 4: one endpoint + toggle; two credential types remain (key, audience-bound bearer) | 4: "API key" — exists in Lighthouse today, one concept | 5: first action = paste one command or URL | 5: in-process, no package download, no extra hop |
| 2 | 3: adds an authorization server, consent page, token lifecycle | 5: paste URL, sign in as in the browser — no new concept | 5: paste URL | 4: browser round-trip at connect; re-sign-in when tokens expire (a 2026 Copilot Studio community thread reported in a search summary; no URL retained, unverified) |
| 3 | 3: three packages + container + new command page | 3: Node/npx, API key, container for Copilot | 3: coding hosts one command; Copilot path starts with "host a container" | 3: npx download at start; extra hop through mcp-http |
| 4 | 2: new hosted service, account, instance registration | 2: relay account, instance registration, key | 3: sign in, then register instance | 3: extra internet hop |
| 5 | 3: a second carrier (app package) next to Clients MCP | 3: app package, admin upload, API key | 3: admin step precedes the user's first action | 4: direct API calls |
| 6 | 2: sync job, schema, ACL mapping | 4: user learns nothing new (admin learns much) | 5: user does nothing | 2: answers as old as the last sync; no refresh control |

## 5. Sensitivity

| Weight set | Opt 1 | Opt 2 | Margin |
|---|---|---|---|
| Default (30/20/20/15/15) | 4.30 | 4.05 | 0.25 |
| Developer tool (25/15/20/15/25) | 4.40 | 4.12 | 0.28 |
| Consumer app (35/25/20/10/10) | 4.20 | 3.93 | 0.27 |

- If Option 2's feasibility is scored 3 like Option 1 (a .NET OAuth server library such as OpenIddict carries most of it): Option 2 = 4.15; Option 1 still first (margin 0.15).
- If M365 Copilot declarative agents become the required Copilot surface and customers will not register an Entra app: Option 1's D for Copilot falls (Copilot Studio still works), D 5→4, Option 1 = 4.20; Option 2 (DCR, no Entra app) stays 4.05; order holds but margin is 0.15.
- If declarative agents are required, Option 1 also needs a four-step Entra app registration per customer, which lowers T2 to 3 and T3 to 4 as well as D to 4: Option 1 = 1.10+0.80+0.60+0.60+0.75 = 3.85, Option 2 = 4.05. **Option 2 overtakes.** Recorded as the dissent.
- Both D and F changes above without the T2/T3 drop: 4.20 vs 4.15 (margin 0.05); ignoring T4 as well flips it.
- Options 3-6 never reach Option 2 under any tested set.

Gate G4 (taste part): all six scored on all criteria; weights locked and documented; recommendation follows the matrix (recommendation.md). PASS.
