---
title: Usage Data
layout: home
parent: System
grand_parent: Settings
nav_order: 5
---

# Usage Data

Lighthouse can tell us **which parts of it get used**, and a little about the instance doing the
using — its version, how it is deployed, which licence tier it runs on. Nothing is sent unless
somebody using that instance agrees to it first — in the browser, or when the `lh` command line asks
— and anyone can stop it again: with one click in the browser, with one command in `lh`.

This page is the full account: what is sent, what is never sent, who holds it, how long they hold it,
what Lighthouse stores on your own server to remember your answer, and what `lh` keeps on your own
machine. `lh`'s question links here too. The dialog keeps no list of its
own, on purpose — a list inside a dialog goes stale quietly while still looking authoritative — so this
is the only place that list lives, and the build fails if it falls behind what the product can
actually send.

**It is off until somebody turns it on.** A Lighthouse instance that nobody has answered on sends
nothing at all.

## Why this exists

Lighthouse has no idea which versions people are actually on, or whether a feature that shipped is
being opened by anyone. Download counts and whoever happens to post in Slack are the whole picture
today. That makes "is it safe to stop supporting this version" a guess, and it leaves "did anyone
ever use the thing we spent a month on" unanswerable.

## What is sent

An **event** — a named thing that happened — plus a small, fixed set of facts about the instance. No
event is sent unless the browser, the `lh` or the shared MCP server it came from holds live consent on that
instance at the moment it happens, and that check runs on your own server, against your own database, every single
time.

The complete list of events:

| Event | When it is sent | What travels with it |
|---|---|---|
| A Team tab was opened | Somebody opened a tab on a Team page **and was still on it five seconds later** | Which of the seven Team tabs it was, and how many Features the Team holds, as a band: `UpTo20`, `From21To50`, `From51To100`, `From101To399`, `From400`, or `Unknown` when your browser did not know yet. **Never which Team. Never the number itself** |
| A Portfolio tab was opened | Somebody opened a tab on a Portfolio page, or on the page of a unit on any level above the Portfolios, **and was still on it five seconds later** | Which of the six Portfolio tabs it was, and how many Features the Portfolio holds, as a band: `UpTo20`, `From21To50`, `From51To100`, `From101To399`, `From400`, or `Unknown` when your browser did not know yet. **Never which Portfolio. Never the number itself** |
| A Team was created | Somebody finished creating a Team, or with `lh team create` | Nothing. **Not its name, not its identifier** |
| A Team was deleted | Somebody confirmed deleting a Team, or with `lh team delete` | Nothing. **Not its name, not its identifier** |
| A Portfolio was created | Somebody finished creating a Portfolio, or with `lh portfolio create` | Nothing. **Not its name, not its identifier** |
| A Portfolio was deleted | Somebody confirmed deleting a Portfolio, or with `lh portfolio delete` | Nothing. **Not its name, not its identifier** |
| A forecast was run by hand | Somebody asked for a forecast on a Team page, or with `lh forecast manual` or the MCP tool `lighthouse_forecast_manual`. **Never the forecasts Lighthouse runs on its own** | Nothing. **Not what was asked, not what came back** |
| A work tracking system was connected | Somebody finished setting up a connection | Which kind it is — one of `Azure DevOps`, `Jira`, `Linear`, `CSV`, `ServiceNow`. **Never its address, never its name, never anything typed while setting it up** |
| A Team's data was refreshed by hand | Somebody pressed refresh on a Team, or ran `lh team refresh` or the MCP tool `lighthouse_team_refresh`, rather than waiting for the next automatic one | Nothing |
| A Portfolio's data was refreshed by hand | Somebody pressed refresh on a Portfolio, or ran `lh portfolio refresh` or the MCP tool `lighthouse_portfolio_refresh`, rather than waiting for the next automatic one | Nothing |
| A setting was switched | Somebody switched a setting under **Settings → Organization → Refresh & ordering** and your server accepted the change. **Never a switch your server refused** | Which setting it was — only *Let Lighthouse own the order of your Features* — and whether it is now on or off. **Never the setting's key, its name or its description** |
| A forecast reality check was run | Somebody ran a forecast reality check on a Team page and got an answer back. **A check whose history was too thin to judge still counts; a check that failed to come back never does** | Nothing. **Not which Team, not its sampling window, not what the check found** |
| A Team's refinement was set up | Somebody chose which states mean refinement for a Team that had none, and your server accepted it. **Changing the states of a Team that already has some is never reported** | Nothing. **Not which Team, not which states were chosen** |
| A sizing vote was cast | Somebody voted on whether a Work Item in refinement is ready to be worked on, on the Refinement tab or with `lh refinement vote` or the MCP tool `lighthouse_team_refinement_vote`, and your server took the vote | When it was cast, relative to the Team's Refinement: `OnRefinementDay` on a day the Team has a Refinement, `OnOtherDay` on any other day, and `NoCadence` while the Team has no Refinement cadence. **Never who voted, never their name or anything that tells one voter from another, never the answer or a comment, never which Team or which Work Item** |
| A Work Item was made Ready by votes | A vote on a Work Item in refinement brought in enough Yes votes to make it Ready, and your server took the vote. **Counted once, by the browser, the `lh` or the MCP server that cast that vote; a Work Item that was already Ready, or is still short of votes, is never reported** | When it happened, relative to the Team's Refinement: `OnRefinementDay` on a day the Team has a Refinement, `OnOtherDay` on any other day, and `NoCadence` while the Team has no Refinement cadence. **Never who voted, never their name or anything that tells one voter from another, never how many votes there were, never which Team or which Work Item** |
| A Refinement day's verdict was shown | Somebody opened the Refinement tab of a Team, or ran `lh refinement get` or the MCP tool `lighthouse_team_refinement_get`, on a day the Team has a Refinement. **Counted once per opening or run, by that browser, `lh` or MCP server, as soon as the verdict is shown — there is no five-second wait. On any other day, or while no Work Items are in the Team's Refinement, nothing is reported** | Which verdict the tab showed: `Below` when fewer Work Items are ready than the Team needs, `In` when enough are, `Above` when more than enough are, and `None` when the tab shows no number. **Never the range, never how many Work Items are ready, never the date, never which Team or which Work Item** |
| A report was created | Somebody finished creating a report and your server accepted it, including each report made by **Create reports** for several Teams or Portfolios. **Never a report your server refused** | Which type of report it was — only `ThenAndNow`, for *Then & Now* — and which sections it shows: `Wip`, `CycleTime`, `WorkItemAge`, `Throughput`, `Arrivals`. **Never which numbers a section shows, never the order of the sections, never its name, never which Team or Portfolio it belongs to, never its dates or its numbers** |
| A report was opened | Somebody opened a report **and was still on it five seconds later**, or read one with `lh report get` or the MCP tools `lighthouse_team_report_get` and `lighthouse_portfolio_report_get`. Counted at most once each time it is opened, run or called; **listing reports, or a read your server refused, is never reported** | Which type of report it was — only `ThenAndNow`, for *Then & Now*. **Never its name, never which Team or Portfolio it belongs to, never its dates or its numbers** |
| A report was deleted | Somebody deleted a report itself and your server removed it, including each report removed with Remove on the Reports page; a report that was already gone is not counted. **Reports that go with their Team or Portfolio when it is deleted are not reported again** | Nothing. **Not its name, not which type it was, not which Team or Portfolio it belonged to** |
| A note was added to a report | Somebody added a note to a report and your server accepted it. **Changing or deleting a note, or a note your server refused, is never reported** | Nothing. **Not which report, not its Team or Portfolio, not the note's text or length, not who wrote it** |
| A report was exported as a PDF | Somebody chose **Export PDF** on a report, or its icon in the Reports list, or Export PDF with one report selected on the Reports page. Counted when chosen, before the print dialog opens, so it also counts a dialog that was then cancelled. **Never counted when the print page is opened any other way** | Sent with: the report's type (closed list), today only `ThenAndNow`, for *Then & Now*. **Never its name, never which Team or Portfolio it belongs to, never its dates or its numbers, and never whether a file was saved** |
| A connection's Additional Fields were changed | Somebody changed the Additional Fields of a connection on Organization › Connection mapping, answered whether to update the Teams and Portfolios on that connection straight away, and your server accepted the change. **A change saved without that question being answered is never reported, and neither is one your server refused. A change to the connection's defaults alone is never reported, even when the same question was answered.** | When the updates run: `Now` when the Teams and Portfolios were updated straight away, `Later` when they were left to their next scheduled update. **Never the connection's name, never which fields were added, changed or removed, never how many Teams or Portfolios use the connection** |
| Every report was listed | Somebody opened the **Reports** page and it showed its list, as soon as it is shown, with no five-second wait. Counted once each time the page is opened; **a list your server could not give is never reported** | Nothing. **Not how many reports, not which Teams or Portfolios, not any report's name** |
| Reports were created for several Teams or Portfolios | Somebody chose **Create** in **Create reports** and the request went to your server. Counted once per run, **whether or not any report was made**; each report made is also counted as *A report was created* | Nothing. **Not how many Teams or Portfolios were picked, not which, not how many were made, not why any were not** |
| Several reports were removed at once | Somebody confirmed **Remove** for the reports selected on the **Reports** page and the request went to your server. Each report it removed is also counted as *A report was deleted* | Nothing. **Not how many, not which, not their Teams or Portfolios** |
| Several reports were exported as one PDF | Somebody chose **Export PDF** for two or more reports selected on the **Reports** page. Counted when chosen, before anything is printed, so it also counts a print dialog that was then cancelled; a **Retry** or **Leave it out** after a report could not be loaded is not counted again. One report selected is counted as *A report was exported as a PDF* | Nothing. **Not how many, not which, not their Teams or Portfolios, and never whether a file was saved** |
| Parent sources were saved with several entries | Somebody saved the parent sources of a Team, a Portfolio or a level default (Organization, Connection mapping) with two or more entries, the saved list differs from the one last saved, and your server accepted it. A new order counts as a difference. Saving the same list again, a list of one entry, or switching to follow the level default is not counted | Nothing. **Not which fields, not how many, not whose** |
| Access to all Teams and Portfolios was granted | A System Admin added an SSO group rule under **Settings → Access → System-wide access → SSO Groups** that gives **Viewer on all** or **Admin on all**, or turned on **Settings → Access → System-wide access → Everyone signed in**, and your server accepted it. **Removing a rule, turning the switch off, or adding a System Admin group, is never reported** | Nothing. **Not which group, not who added it, not how many people it reaches** |
| The outlier list was opened | Somebody opened the list of outliers on the Cycle Time chart of a Team or a Portfolio, the chip in the widget header that names the closed Work Items too long to be drawn. The list opens when the chip is clicked. Counted once each time the list is opened, not when it is closed | Nothing. **Not which Team or Portfolio, not how many outliers, not which items** |
| Outlier handling was switched off | Somebody turned off the Hide outliers switch on the Cycle Time chart of a Team or a Portfolio, to see every closed Work Item. The switch is on every time the chart opens. Counted once each time it is switched off, not when it is switched on again | Nothing. **Not which Team or Portfolio, not how many outliers, not which items** |
| The Within SLE list was opened | Somebody opened the list of closed Work Items behind the **Within SLE** widget on the Flow Overview of a Team or a Portfolio, using View Data in the widget header. Counted once each time the list is opened, not when it is closed, and not when the widget is only shown | Nothing. **Not which Team or Portfolio, not the share, not how many items** |
| The Within SLE Over Time window was switched | Somebody switched the **Within SLE Over Time** chart in the Predictability of a Team or a Portfolio to another of its windows, the last 30, 60 or 90 days. Counted once each time the window is switched, not when the chart is only shown or opens on its first window | Nothing. **Not which Team or Portfolio, not the share, not which window was chosen** |
| A feature list was searched | Somebody typed into the search box above a feature list, **the first time on each visit to that page**. Typing more, clearing the box and typing again is not reported again | Nothing. **Not which list, not which Team or Portfolio, not the text you typed or its length, not how many Features matched** |
| Default Feature sizing was switched off | Somebody turned off the **Infer a size for Features without child Work Items** switch under **Advanced → Default Feature Size** in the settings of a Portfolio, and your server accepted the save. Counted once each time it is switched off, not when it is switched on again, not for a later save that leaves it off, and not when a Portfolio is created | Nothing. **Not which Portfolio, not how many Features, not whose** |
| A level was renamed | A System Admin renamed a level's unit and item with **Edit** under **Settings → Organization → Structure & terms**, and your server accepted it. **A rename your server refused is never reported** | Nothing. **Not which level, not the old or the new words** |
| A level was removed | A System Admin removed the empty top level with **Remove** under **Settings → Organization → Structure & terms**, and your server accepted it. **A removal your server refused is never reported** | Where the removed level sat, counted from the Teams, as a plain whole number from `2` up. **Never which level, never what it was called, never how many levels there are** |
| A level was added | A System Admin added a level on top with **+ Add a level above …** under **Settings → Organization → Structure & terms**, including the second level added back after a Teams-only time, and your server accepted it. **An add your server refused is never reported** | Where the new level sits, counted from the Teams, as a plain whole number from `2` up. **Never which level, never what it is called, never how many levels there are** |

That is the whole vocabulary. It is a closed list in the code — not a pattern that quietly matches new
things — and the build fails if anything outside it is sent.

**Twenty-four of the thirty-seven carry nothing but the fact that they happened.** That is not a courtesy; each
event in the code says what it is allowed to carry, and one arriving with anything else is refused
rather than trimmed. So the two tab openings are the only events that can name a page at all.

**Switching *Never send usage data* is never reported, in either direction.** Switching it on stops
everything from that moment, including the message that would say so. Switching it off could only
ever be counted one way round, and a count of the veto being lifted with no count of it being put in
place would tell us something untrue. So that switch is not on the list of settings at all, and a
message naming it is refused.

**A tab you pass through is not recorded as a tab opening.** Clicking through three tabs to find the
one you want records one opening, not three: a tab you leave within five seconds never counts as a Team
or Portfolio tab opening. Nothing about how long you stayed is measured or sent — the five seconds
decides only whether an opening is recorded, not what it carries. The Refinement day verdict is the
exception: it is counted as soon as the tab shows it, so passing through that tab on a Refinement day
does count.

Every event carries these, attached by **your** server rather than by your browser or `lh`:

| Field | What it is | Example |
|---|---|---|
| Identifier | A random value your Lighthouse generates and stores **on your own server**, against the record of one answer — a browser's, `lh`'s on one machine, or one running shared MCP server's — the first time somebody agrees there. Derived from nothing — not your hostname, not your licence key, not your account. Neither your browser nor `lh` ever sees it or sends it | `a7f2…` |
| Source | Where the event came from, as one of `Browser`, `Cli` and `Mcp`: the web page, the `lh` command line, or an MCP server. Your server attaches it from what the client declares when it hands the event in. It is declared, not verified: your server has no way to check which client is really talking to it | `Browser`, `Cli`, `Mcp` |
| Which tab was opened | **Only on the two tab openings above.** One of thirteen addresses this product publishes about itself, listed in full below. Your browser never sends an address; it sends a label, and your server looks the published address up. On the other thirty-five events this field is not empty — it is not there at all | `/teams/:id/metrics` |
| Which setting was switched | **Only on a setting being switched.** A fixed word this product publishes for the setting, and there is one: `FeatureOrder`, for *Let Lighthouse own the order of your Features*. **Never the key the setting is stored under, and never its name as you see it on screen.** On the other thirty-six events this field is not empty — it is not there at all | `FeatureOrder` |
| Which way it was switched | **Only on a setting being switched.** `true` when the setting is now on, `false` when it is now off. On the other thirty-six events this field is not `false` — it is not there at all | `true`, `false` |
| When it happened in refinement | **Only on a sizing vote and on a Work Item made Ready by votes.** A fixed word for when it happened relative to the Team's Refinement, and there are three: `OnRefinementDay`, on a day the Team has a Refinement; `OnOtherDay`, on any other day; and `NoCadence`, for a Team that has no Refinement cadence. **Never a date, a time or a day of the week.** On the other thirty-five events this field is not empty — it is not there at all | `OnRefinementDay`, `OnOtherDay`, `NoCadence` |
| Which verdict a Refinement day showed | **Only on a Refinement day's verdict being shown.** A fixed word for the verdict the Refinement tab showed, and there are four: `Below`, fewer Work Items ready than the Team needs; `In`, enough; `Above`, more than enough; and `None`, when the tab shows no number. **Never the range, never a count, never a date.** On the other thirty-six events this field is not empty — it is not there at all | `Below`, `In`, `Above`, `None` |
| Which type of report | **Only on a report being created, opened or exported as a PDF.** A fixed word for the type of report, and today there is one: `ThenAndNow`, for *Then & Now*. It is sent while there is only one type because more types of report are planned, and the count should mean the same thing before and after they arrive. It names the kind of report, **never the report: not its name, not its Team or Portfolio, not its dates or its numbers.** On the other thirty-four events this field is not empty — it is not there at all | `ThenAndNow` |
| Which sections a report shows | **Only on a report being created.** One or more words from a fixed list, one for each section the report shows, always in the same order whatever order they have in the report. **Never which numbers a section shows, never their values, and never what a section is called on your server.** Changing the sections of a report later is not reported. On the other thirty-six events this field is not empty — it is not there at all | `Wip`, `CycleTime`, `WorkItemAge`, `Throughput`, `Arrivals` |
| When the updates run | **Only on a connection's Additional Fields being changed.** A fixed word for whether the Teams and Portfolios on that connection were updated straight away, and there are two: `Now`, updated straight away; and `Later`, left to their next scheduled update. **Never the connection, never a field, never a count.** On the other thirty-six events this field is not empty — it is not there at all | `Now`, `Later` |
| How many Features it holds | **Only on the two tab openings.** A band, never the number: `UpTo20` (20 or fewer), `From21To50`, `From51To100`, `From101To399`, `From400` (400 or more), and `Unknown` when the page had not finished loading the Team or Portfolio before you left it, or could not load it. A browser from before this release leaves it out. **Never how many Features exactly, never which Team or Portfolio.** On the other thirty-five events this field is not empty — it is not there at all | `From400` |
| Where the level sits | **Only on a level being added or removed.** A plain whole number for the level's place counted from the Teams: the Teams are the first place, so the level right above them is `2`. It is always a number from `2` to `100`, never a word, and your server refuses anything else. **Never which level, never what it is called, never how many levels there are.** On every other event this field is not there at all | `3` |
| Lighthouse version | The version this instance runs, but only when it is a published release. Anything else is sent as the literal word `unreleased` | `v26.9.9.9`, `unreleased` |
| Deployment mode | How it is deployed, as one of `Standalone`, `Windows`, `Linux`, `MacOS`, `Docker`, `Kubernetes` | `Kubernetes` |
| Licence tier | Which tier this instance runs on | `Community`, `Premium` |
| Authentication | Whether somebody here signs in as themselves. `true` only when authentication is switched on and working — an instance where it is misconfigured, or where it refuses everybody, sends `false`, because nobody is signing in individually there either | `true`, `false` |
| Timestamp | When it happened. Your browser or `lh` sends how long ago it was, never a reading of its own clock, so neither its clock nor its time zone travels; your server turns that into a time by its own | `2026-09-12T09:14:07Z` |

### What the page address never contains

Lighthouse pages have addresses like `/levels/1/units/42/metrics`, where `1` is the level and `42` identifies one of *your* units. The label your browser records for such a page is the one from the list below, such as `/teams/:id/metrics`, whatever the level.
That number never leaves your browser. What the browser records is not a shortened address — it is a
fixed label chosen from a closed list, so there is no address present to shorten and nothing to
accidentally get wrong.

Your server turns that label into the address this product publishes for it. There are thirteen of
those, and this is all of them:

`/teams/:id/features`, `/teams/:id/forecasts`, `/teams/:id/metrics`, `/teams/:id/settings`,
`/teams/:id/access`, `/teams/:id/refinement`, `/teams/:id/reports`, `/portfolios/:id/features`,
`/portfolios/:id/metrics`, `/portfolios/:id/deliveries`, `/portfolios/:id/settings`,
`/portfolios/:id/access`, `/portfolios/:id/reports`

The `:id` is written that way in Lighthouse's own source. It is not a real identifier that something
stripped on the way out — there was never a real one there to strip.

### There is a daily ceiling, and events past it are thrown away

One instance forwards at most **1000 events a day**. Past that the day's events are discarded rather
than refused: a refusal only tells a browser to try again, and trying again is the last thing an
exhausted allowance needs. A thousand is roughly twenty busy people's day on one instance, so a real
deployment does not reach it.

The allowance being protected is a single shared one, drawn on by every Lighthouse in the world, so
enough honest instances could empty it without any of them misbehaving. Operators can move the
ceiling with `UsageData:DailyEventBudget`. Either way the numbers are a floor rather than a count:
nothing extra is ever sent, and on a very large instance something may be missing.

## What is never sent

Nothing about your work, and nothing about you:

- No work item titles, identifiers, queries or descriptions
- No team, portfolio or delivery names, and no identifiers for any of them
- No user names, email addresses or account identifiers
- No free text of any kind, and no address your browser was at, and nothing you typed on the command
  line. What your browser or `lh` posts to your own server has **no field capable of carrying free
  text** — only choices from closed lists and bounded
  numbers — so this is a property of its shape rather than a rule somebody has to remember. The only
  address-shaped thing that travels onward is one of the thirteen published above, which Lighthouse wrote
  down about itself
- **No IP address.** The message explicitly carries an instruction not to record one, and the
  collector is configured to discard it as well
- **No location.** Location lookup is off, and the message carries an instruction to skip it

## What this does reveal, which a once-a-day signal would not

Said plainly, because it is the real cost of counting features rather than installations:

**The times of the events describe when somebody was working.** Events arrive as they happen, so a
consenting browser or `lh` leaves a rough trace of the hours it was in use, and therefore of a working day and
an approximate time zone. We cannot remove this from our side — a timestamp is what makes an event an
event.

**What it still cannot show** is which person, which Team, or what they were looking at. It is the
shape of activity, not its content.

## Counting browsers and command lines, not installations

**Lighthouse cannot count how many installations exist, and that is deliberate.**

The identifier above belongs to one answer: a browser's, `lh`'s on one machine, or one running shared MCP
server's, however many people it serves. Nothing in the
message says which instance sent it, so two colleagues consenting on the same Lighthouse count as two,
exactly as two people at different companies would. There is no field that could join them — not even
one person who said yes both in their browser and in `lh`, who counts as two as well.

This is a choice, and it costs us the number we would most like to have. An instance identifier
alongside this identifier would link colleagues to one another, which says more about a group of
people than either value does on its own. We would rather be unable to answer "how many installations"
than hold that.

So every number here counts *browsers and command lines*, and a large shared installation weighs more
than a small one. The `Source` field says which kind of client an event came from, and the
`Authentication` field exists only so we can tell whether "one browser is roughly one person" is a
reasonable reading on that instance at all.

## Where it goes, and who holds it

The collector is **PostHog Cloud EU**, operated by PostHog, with data at rest in the EU. Processing
may also take place outside it, including in the US, under standard contractual clauses.

The authority on that is PostHog's own data processing agreement, not our summary of it:
<https://posthog.com/dpa>. Restating somebody else's terms here would leave you reading a copy that
can drift out of date while still sounding authoritative — and the terms that actually bind them are
the ones worth reading.

**Neither your browser nor `lh` ever contacts the collector.** Each tells your own Lighthouse server
that something happened; your server decides whether consent allows it, and only your server talks to PostHog. That
is also why nothing here is distorted by ad blockers — a blocked request would make the data quietly
wrong rather than absent, and we would have no way to tell which.

### How long it is kept

**One year.** This is not a dial we can turn down — the collector sets a retention floor by plan and
does not allow a shorter one, and one year is the floor on the plan we are on. It comfortably covers
every question we ask of this data, all of which look back days or weeks rather than years.

A paid plan would raise that floor to **seven years**. That is not a change we could make quietly: a
longer retention period counts as a material change, so it would mean updating this page, updating the
dialog and the question `lh` asks, and **asking everyone who already agreed to agree again**. Staying inside the free plan's
limits is therefore a commitment about your data, not only about our costs.

## What Lighthouse stores on your own server

Answering the dialog, or saying yes to `lh`, writes a small amount of data to **your** Lighthouse
database. None of it is ever sent anywhere — not to the collector, not to us.

| What | Where | Why |
|---|---|---|
| One consent row per browser, per `lh` that said yes, and per running shared MCP server switched on | Your Lighthouse database | So your answer survives a page reload, and so a browser that already answered is not asked again |
| An opaque token | Your browser's local storage, `lh`'s answers file (below), or a shared MCP server's memory | How this browser, this `lh` or this server proves which consent row is its own |
| An identifier | Your Lighthouse database, on the same consent row | The random value that travels with events. It is **not** stored in your browser or by `lh`, and it is never sent to either or accepted from either — each presents its token, and the server looks the identifier up. Deliberately kept apart from the token: the token can revoke your consent, so it must never reach anybody else, while this value exists precisely to leave |

The consent row holds the **hash** of that token, never the token itself, along with your decision,
when you made it, and when this browser was last seen. The server therefore cannot reproduce your
token — it can only recognise one when a browser presents it.

Two things people are often surprised by, so they are said here:

- **Saying no is also recorded.** Otherwise the instance has no way to know it already asked you, and
  would keep asking. A no given to `lh` is the exception: `lh` keeps it on your machine instead.
- **Consent is per browser, not per account.** A different browser, or a cleared browser storage, is a
  browser that has not answered yet. The same goes for `lh`: its answer belongs to one machine and one
  Lighthouse.

### What `lh` keeps on your machine

`lh` keeps its answers in `usage-data.json`, beside `voter-keys.json` in `~/.config/lighthouse-clients`
(or in the directory of `LIGHTHOUSE_CLI_CONFIG_PATH`, when you set one). The file is readable and
writable by you only. It holds one answer per Lighthouse: after a yes, the token that proves which
consent row is `lh`'s; after a no, only the no. **A no is kept on your machine and never sent** — your
Lighthouse never learns of it. An answers file `lh` cannot read is never written over; until it is
fixed or removed, `lh` asks nothing and sends nothing.

## Deciding, and changing your mind

An indicator sits in the footer next to the version number, showing whether this instance is sending
anything. Clicking it opens the dialog, which lists the fields above and offers two buttons. You can
open it any time; opening it and closing it without choosing stores nothing at all.

Revoking takes effect on the **next event**. Your server re-checks consent every single time, against
the database rather than anything remembered, so there is nothing cached to go stale and no window in
which a page left open keeps sending.

Two honest limits:

- **Revoking stops future sends. It does not erase what was already sent**, which ages out on the
  retention period above.
- **If you simply clear your browser storage, that browser stops sending immediately** — it no longer
  holds the token that proves which answer was its own, so there is nothing for your server to approve
  and it will be asked again as though it had never decided. Clearing storage happens entirely on your
  machine and produces no request, so your server cannot learn about it directly; the consent row it
  left behind lingers for about 30 days before ageing out, but it no longer permits anything.
  Deleting `lh`'s `usage-data.json` works the same way: `lh` stops sending and asks again, and the yes
  your Lighthouse holds lapses by itself. `lh config usage-data off` is the way that tells your
  Lighthouse at once.

### In `lh`

`lh` asks **once per Lighthouse**, on stderr, after a command that reached that Lighthouse and
succeeded, and links to this page. It asks only when stdin, stdout and stderr are all a terminal, so
never in a script, a pipe or CI. It asks only a Lighthouse whose administrator has not switched usage
data off, that was not installed only days ago, and that takes usage data from `lh`. Only `y` or
`yes` is a yes; Enter or anything else is a no, kept on your machine and never sent.

- `lh config usage-data` shows what you answered for the Lighthouse you are connected to, and whether
  that Lighthouse takes usage data from `lh`. It asks nothing and sends nothing.
- `lh config usage-data on` records a yes without a question — also in a script or on a build agent,
  which is the only way usage data is ever sent from there.
- `lh config usage-data off` withdraws a yes at your Lighthouse and keeps a no, so nothing more is
  sent.

**`DO_NOT_TRACK` always wins.** Set to anything but `0`, `false` or empty, `lh` neither asks nor sends,
whatever you answered, and `on` records nothing.

Usage data never changes what `lh` prints or its exit code, and a Lighthouse that is slow to answer
about usage data delays a command by at most a second.

### Through the local MCP server

The local MCP server (`lighthouse-mcp-stdio`) asks **once**, through your assistant, after a tool call
that reached your Lighthouse and succeeded, when your assistant supports questions from an MCP server;
your tool result reaches you unchanged either way. It shares `lh`'s answer for that Lighthouse, so
answering in either place stops both asking. When your assistant cannot ask, `lh config usage-data on`
is the way to say yes. Its events carry the source `Mcp`, are sent after the tool's result is returned,
and `DO_NOT_TRACK` is honoured here too.

A shared MCP server (`lighthouse-mcp-http`) asks nobody. It sends only when whoever runs it switched it
on with `LIGHTHOUSE_USAGE_DATA=on`, deciding for everyone it serves; otherwise it sends nothing. Switched
on, the whole server process counts as one: it holds one consent, in memory only and never on disk, so a
restart counts as a new one. Its events carry the source `Mcp`, and `DO_NOT_TRACK` overrides `on`. While
your administrator has switched usage data off it sends nothing, and it notices within an hour once they
switch it back on.
No API key or sign-in ever travels with its usage data, neither the server's own nor a caller's.

## Something Lighthouse already sends, which this does not cover

Lighthouse checks GitHub for a newer release, and has always done so. That check is a request to
GitHub from your server, so GitHub sees your server's IP address, and it happens whatever you answer
here. It is named on this page because a page about what leaves your instance should not mention only
the part that asks permission.

## Running without an outbound connection

Lighthouse ships knowing where it would send, so a release you install needs nothing configured for
the footer switch to mean what it says. Nothing leaves until somebody on that instance agrees, and
the address is only ever reached once somebody has.

**A build nobody published sends nothing, whatever anybody agreed to.** If you are running Lighthouse
from source, or from your own build, it stays out of the shared figures — the people who compile
their own copy are not the population these numbers are meant to describe, and a version string from
a working tree is close to unique to whoever built it, which is the opposite of what the rest of this
page promises. An instance in that state says so in its log, once, at warning level. It has to say
it, because a usage event dropping quietly is normal here by design and looks exactly like working.

Where to send is `UsageData:CollectorBaseUrl`. Setting it does two things: it replaces the built-in
address, and it lifts the published-release rule, so an unreleased build with an address set will
send. That is how you would point an instance at a collector of your own, and how anybody checks what
this actually puts on the wire without waiting for a release. Be aware that the message format is
PostHog's own capture API, so a substitute has to speak that protocol — this is not "point it at any
URL and it works".

Blocking the address at your firewall works too, and needs no setting: sending fails, the failure is
dropped, and nothing is retried or queued.

## How the collector is configured

These settings are ours, not yours, and they live in a vendor's web console where no test of ours can
reach them. They are listed so the claims above are checkable rather than merely asserted, and they
are re-verified at each release rather than trusted to stay put.

| Setting | Expected state |
|---|---|
| Region | EU Cloud |
| Discard client IP data | On |
| Location (GeoIP) enrichment | No such transformation present |
| Session recording | Off |
| Autocapture, heatmaps, web vitals, dead clicks | All off |
| Third-party AI services | Off — enabling them would add four further processors |
| Training on anonymised data | Off |
| Event retention | One year |

Two of these do not depend on trusting that list at all: every message carries its own instruction to
discard the IP and skip location lookup, and that is checked against the actual outgoing message on
every build. The rest of the list lives where no test of ours can see it, so it is re-read by hand at
each release — written down here so that it can be.
