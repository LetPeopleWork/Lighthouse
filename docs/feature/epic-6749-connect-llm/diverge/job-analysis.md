# Job analysis — epic-6749-connect-llm

Verdict: the job is strategic ("reach my Lighthouse from the assistant I already use, Microsoft Copilot included, with a sign-in security accepts"), not the tactical "move MCP to the backend". G1 PASS.

typesafe: not called — Jev is refused in this environment (`"jev": "unauthorized"`, `~/.nwave/config.json`, per the project CLAUDE.md). All judgments below are local.

## 1. Raw request
Pointer: `request.md` in this folder (host-written; `requester-verbatim` blocks from Stories #6736, #6747 and two chat lines of 2026-12-08; `host-summary` blocks for the Epic text and context). Not copied, not paraphrased as verbatim.

## 2. Job extraction (why-chain, tactical → physical)

| Layer | Statement | Source |
|---|---|---|
| Tactical (the request as worded) | Move MCP from the Clients repo into the Lighthouse server, with an admin on/off toggle and a copy-paste connect prompt | #6736 verbatim |
| Why? → Operational | People must connect an assistant without finding a README, creating a key, editing JSON, installing zips (O1: 3-4 manual steps per assistant) | jobs.yaml O1 |
| Why? → Strategic | Stakeholders at Copilot-first customers cannot reach Lighthouse from Copilot at all today (O5, O8, I1); use through assistants exists and grows (O10); a security review asks who signs in as whom (O9) | jobs.yaml O5, O8, O9, O10 |
| Why? → Physical (irreducible) | An authenticated channel that carries Lighthouse answers and Lighthouse know-how from one instance into whichever assistant a person already has open, and lets an admin say yes or no | — |
| Why? (stop) | "So people make delivery decisions on current flow data" — life-goal level of the product; stop here | — |

First-principles inversion: Activity = "install and configure an MCP server". Nobody wants to do that. Irreducible function = **identity-bound request + know-how transfer between an assistant and an instance**. Where the MCP process runs is a means, not the job.

## 3. Job statements
- Functional: When I want answers from Lighthouse while I work in the assistant my organisation already gives me, I want to connect that assistant to my own Lighthouse in about a minute without installing or hosting anything, so I can ask about my Teams' and Portfolios' flow and forecasts where I already am. (jobs.yaml job_story)
- Emotional (host-authored in DISCOVER, not the requester's words; open for confirmation): from "this is for engineers who can edit JSON and host a container" to "I copied one thing and it works" (jobs.yaml dimensions.emotional; host-authored, open for confirmation).
- Social: stakeholders in Microsoft Copilot use Lighthouse without asking an engineer; an admin can tell a security review exactly how assistants sign in (jobs.yaml dimensions.social; O9 is the evidence for the second half).
- Secondary job (Story #6747, verbatim): "A user that is not sure how to set it up: get help what to set where"; "A user that has also connections (e.g mcp with jira) where the LLM could fetch things on it's own and set up lighthouse accordingly."

## 4. Disruption check
Higher job: "know whether delivery is on track without opening a tool". A push of Lighthouse answers into the place people already read (Microsoft Graph index, Teams) could make "connecting an assistant" unnecessary for read-only stakeholder questions. Carried into brainstorming as a tail candidate (options-raw.md, Option 6). It cannot serve the setup job (#6747), which needs writes.

## 5. ODI outcome statements

| # | Outcome statement | Evidence |
|---|---|---|
| OUT-1 | Minimize the time it takes to get a first Lighthouse answer in the assistant after deciding to connect it | O1; Epic goal "about 1 minute" (host-summary) |
| OUT-2 | Minimize the number of components a user must install or host to connect an assistant | O1, O5 (mcp-http = a second container) |
| OUT-3 | Minimize the likelihood that a Copilot-first stakeholder cannot connect at all | O5, O8, I1 |
| OUT-4 | Minimize the likelihood that Lighthouse accepts a token that was issued for another application | O9 (Entra tenant shares issuer and keys) |
| OUT-5 | Minimize the likelihood that the assistant's tools or know-how do not match the running server version | #6736 verbatim "always in sync with the version"; job-assistant-user-get-current-lighthouse-skills-from-the-server |
| OUT-6 | Minimize the time it takes a new user to reach a working Lighthouse configuration with the assistant | #6747 verbatim; Epic "about 5 minutes" (host-summary) |
| OUT-7 | Minimize the effort an admin needs to allow or stop assistant access for the instance | #6736 verbatim "toggle it on/off on the server (admins)" |

Forbidden-word check: no easy/reliable/manage/handle; no solution named in any statement. PASS.

## 6. Opportunity candidates (desk estimates, no survey; 1-10 scale)

| Outcome | Importance | Satisfaction | Score | Status |
|---|---|---|---|---|
| OUT-3 Copilot stakeholder cannot connect | 9 | 1 | 17 | Extremely under-served |
| OUT-2 components to install or host | 8 | 3 | 13 | Under-served |
| OUT-1 time to first answer | 8 | 3 | 13 | Under-served |
| OUT-4 token for another app accepted | 8 | 3 | 13 | Under-served (open security finding, O9) |
| OUT-6 time to a working configuration | 7 | 2 | 12 | Band says "appropriately served" (10-12), but satisfaction 2 means no product exists yet (no setup skill); the band understates the gap at importance 7 |
| OUT-5 version mismatch | 6 | 6 | 6 | Over-served (#6709 built-in skills + drift test already address it, unreleased) |
| OUT-7 admin effort to allow/stop | 6 | 4 | 8 | Below 10, so the band reads "over-served"; with satisfaction under importance it is low priority rather than over-served; low evidence |

Numbers are estimates from O1-O10 and two customers reported second hand (C3); they rank attention, they do not size demand.

Riskiest assumptions carried forward (jobs.yaml): A1 people give up at setup; A2 Copilot stakeholders connect and keep using it; A3 admins switch an in-server MCP on; A4 a setup skill gets a new user configured in about 5 minutes.

Gate G1: job at strategic/physical level, no mechanism in the job statement, 7 ODI statements. PASS.
