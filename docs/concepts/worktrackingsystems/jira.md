---
title: Jira
layout: home
nav_order: 1
parent: Work Tracking Systems
grand_parent: Concepts
---

This page will give you an overview of the specifics to Jira when using Lighthouse. In detail, it will cover:  

- TOC
{:toc}

# Work Tracking System Connection
To create a connection to a Jira system, you need three things:
- The URL of your Jira Instance
- The username for the user that will be used to connect to the Jira Instance
- The API token for this user

![Create Jira Connection](../../assets/concepts/worktrackingsystem_Jira.png)

The URL will look something like this: `https://letpeoplework.atlassian.net` where *letpeoplework* is your instance name.  

You can paste the address straight from your browser: for Jira Cloud (`*.atlassian.net`), Lighthouse keeps only the site address, so `https://letpeoplework.atlassian.net/jira/software/projects` is saved as `https://letpeoplework.atlassian.net`. For Jira Data Center, enter the base URL including any context path your Jira is served under (for example `https://jira.example.com/jira`); Lighthouse keeps that path on every request.

## Authentication
Depending on whether you use Jira Cloud or Jira Data Center, you have different Authentication Options.

### Jira Cloud (OAuth)

OAuth lets you authorise Lighthouse as an application in your Atlassian tenant, governed centrally in the Atlassian developer console — no shared token to rotate, no service account to manage. OAuth is a **Premium** feature and applies to **Jira Cloud only**.

#### Register an OAuth 2.0 (3LO) app

1. Sign in to [`developer.atlassian.com`](https://developer.atlassian.com) with an Atlassian account that has admin access to the Jira Cloud tenant you want to connect.
2. **My apps** → **Create** → **OAuth 2.0 integration**. Give the app a name (e.g. *Lighthouse — `<tenant>`*).
3. **Authorization** → **Callback URL**: paste `{your-lighthouse-base-url}/api/oauth/callback`. The host must match what your operators have configured as `Lighthouse:BaseUrl` (see [OAuth Callback Base URL](../../Installation/configuration.html#oauth-callback-base-url)); the path `/api/oauth/callback` is fixed.
4. **Permissions** → **Jira API**. The console splits scopes across two tabs — add the ones from each tab as listed below, then add `offline_access` alongside (it sits next to the Jira API permission card, not inside it).

    **Classic scopes**: `read:jira-work`, `read:jira-user`

    **Granular scopes**: `read:project:jira`, `read:issue:jira-software`, `read:board-scope:jira-software`, `read:sprint:jira-software`

    **OIDC protocol scope**: `offline_access`

    All seven must be granted. `offline_access` is what lets Atlassian return a `refresh_token` so Lighthouse can keep the connection alive after the access token expires; without it the consent dance succeeds once and then the connection breaks at the first refresh.

    **For write-back**: if the connection will [write back](#write-back-rights), also add the classic scope `write:jira-work`. Atlassian grants only the scopes the app lists.

5. Copy the **Client ID** and **Client Secret** from the **Settings** page. Treat the Client Secret like a password.

#### Configure the connection in Lighthouse

1. In Lighthouse, open **Settings → System → Connections** and click **New Jira connection** (or **Edit** on an existing one if you are migrating off an API token).
2. Set **Authentication** to **Jira Cloud (OAuth)**. This option is hidden if your instance has no Premium licence.
3. Paste the **Client ID** and **Client Secret** from the Atlassian developer console.
4. Verify the read-only **Callback URL** field. It MUST match exactly what you registered with Atlassian — scheme, host, and `/api/oauth/callback` path. If it shows a warning, set `Lighthouse:BaseUrl` on the server first and reload the page.
5. Click **Connect**. You are redirected to Atlassian; sign in, **Accept** the requested scopes, and you are sent back to Lighthouse. On success the connection's status moves to **Connected**.

Lighthouse asks Atlassian only for the rights the connection needs. A connection without [write-back](../../settings/connectionmapping.html#write-back) asks to read work items; once it has one, a sign-in also asks to write them. After you sign in, the **Authentication** section of the connection shows what the sign-in allows: *Rights: Read work items* or *Rights: Read and write work items*.

#### Write-back rights

When a connection whose sign-in may only read has a write-back, a yellow warning appears in the *Write-back* list on [Connection mapping](../../settings/connectionmapping.html#write-back) and on the connection's card in the connections list: Lighthouse can only read from Jira with this sign-in. Click **Sign in again** and accept in Atlassian to give Lighthouse the right to write. Until then, Lighthouse writes nothing to Jira for that connection and notes in the log, once per write-back run, that it skipped the write.

A Jira sign-in made before Lighthouse recorded rights counts as read-only, because those sign-ins never asked for write rights. If such a connection writes back, sign in again once.

#### Silent refresh and reconnect

Atlassian access tokens expire after roughly an hour. Lighthouse refreshes them silently before they expire; the admin sees nothing. If a refresh fails (revoked grant, scope change, network timeout) the connection's `Status` transitions to `RefreshFailed`, a yellow *Reconnect required* banner appears on the connection card, background syncs against that connection stop, and you have to click **Reconnect** and complete the Atlassian consent flow again to restore service.

When at least one OAuth connection exists, system admins see a cloud icon in the application header that reports OAuth health at a glance and links to the affected connection's edit dialog when something needs attention.

#### Troubleshooting

| Symptom | Likely cause | Fix |
|---|---|---|
| HTTP 400 *invalid_redirect_uri* after consent | Callback URL registered with Atlassian doesn't match `{Lighthouse:BaseUrl}/api/oauth/callback` exactly. | Confirm `Lighthouse:BaseUrl` and re-copy the URL into Atlassian. Scheme + host + port + path must match character-for-character. |
| *"Use your site address, e.g. https://yourcompany.atlassian.net"* when validating | The URL does not lead to your Jira Cloud site's root, so Atlassian answered the site lookup with a web page. Usually a custom domain or a mistyped address. | Enter your `https://<site>.atlassian.net` address. |
| HTTP 400 *invalid_scope* | One of the seven scopes is missing from the app permissions. The most common cause is forgetting to check the **Granular scopes** tab separately from **Classic scopes**. | Re-open the app under **Permissions → Jira API**, check both tabs, confirm `offline_access` is also ticked, retry. |
| Auth-type dropdown does not show **Jira Cloud (OAuth)** | The instance has no Premium licence, or it has lapsed. | Confirm the licence status in **Settings → System → License**. |
| Yellow *"Reconnect required"* banner appears on a connection that was syncing fine | A silent refresh attempt failed — most often a revoked grant or `offline_access` removed from the app. | Click **Reconnect** on the banner and complete the consent flow again. If the banner reappears immediately, re-check that `offline_access` is granted on the Atlassian app. |
| Connection shows **Connected** but **Select Jira Board** is disabled | Boards endpoint does not support OAuth (3LO) — Atlassian limitation, same as scoped API tokens. The button's tooltip says so. | Configure teams and portfolios manually. See the [scoped-token](#scopes) caveat above for the same restriction. |

For deeper issues, capture the failing callback URL from the browser's address bar (it contains the `error=` / `error_description=` parameters) and include it when reporting the problem.

### Jira Cloud (API Token)
You can find more information on how to create an Access Token in the [Atlassian Documentation](https://support.atlassian.com/atlassian-account/docs/manage-api-tokens-for-your-atlassian-account/)

### Jira Cloud (Scoped Access Token)
While a regular API Token will grant you the same permissions as the user that creates is has, you can also use tokens with only specific *scopes*. This allows you to fine tune the permissions so you have detailed control over what is allowed and what is not allowed. If you are using Service Accounts, you must use a Scoped Access Token, as regular API Tokens aren't supported.

#### Scopes
The following scopes are needed for Lighthouse:
- *read:jira-user*
- *read:jira-work*

If you want to syncronize back data from Lighthouse to Jira, you additionally need:
- *write:jira-work*

{: .note}
With the Scoped Access Tokens, it's **not possible** to load any boards. This is a restriction by Jira, as the endpoint to load the boards does not support this method of authentication. Lighthouse disables **Select Jira Board** in that case, and its tooltip says why. Either just manually configure your teams/portfolios, or start out with a personal API Token, and then switch to the scoped token once you are done with your configuration.

### Jira Data Center (Personal Access Token)
The above description is true if you are working against a Jira Cloud instance. In case you are connecting to an on-premise Jira version (*Server* or *Data Center*), there are small differences. Lighthouse supports Jira Server and Data Center from version 8 onwards.

Instead of an *API Token*, you have to provide a *Personal Access Token*. See the [Atlassian Documentation](https://confluence.atlassian.com/enterprise/using-personal-access-tokens-1026032365.html) for more details.

A *Personal Access Token* will not require you to specify a username, as it's part of the token itself.

{: .important}
Treat the API or access token like a password: don't share it, and don't keep it anywhere in plain text. Lighthouse encrypts it before it is written to the database, never sends it back to the browser, and you can revoke it in Jira at any time. [Security](../../security.html) explains how that works, and what it does not protect against.

<a id="quiet-data-sync-notifications"></a>

# Quiet Write-back (Notifications)

When [write-back](../../settings/connectionmapping.html#write-back) writes a forecast or
a metric into Jira, Lighthouse asks Jira **not** to notify anyone. Whether Jira honours that depends on
one permission, and Jira grants it per project.

The account Lighthouse connects with needs, **for every project it writes into**, either:

- **Administer Jira** — the global permission, covers every project at once, or
- **Administer Projects** — the project permission, granted per project.

Without it, Jira refuses the request to stay quiet. Lighthouse then writes the value anyway — **write-back
never stops working because of this** — but everyone watching that work item receives an email, and
Lighthouse logs a warning naming the affected projects.

Because the permission is per project, one connection can be silent in one project and noisy in another.

## Check whether your account can suppress notifications

Ask Jira directly. Open this in a browser where you are signed in **as the account Lighthouse uses**,
replacing `your-site` and `PROJ` with your site and the project key:

```
https://your-site.atlassian.net/rest/api/2/mypermissions?projectKey=PROJ&permissions=ADMINISTER,ADMINISTER_PROJECTS
```

On Data Center, use your base URL instead: `https://jira.example.com/rest/api/2/mypermissions?...`.

In the response, look at `havePermission` for each entry. If **either** `ADMINISTER` or
`ADMINISTER_PROJECTS` is `true`, write-back into that project is silent. If both are `false`, it is not.

{: .important}
The `projectKey` is not optional. Called without it, Jira answers `"havePermission": true` with HTTP 200 —
it does not report an error — so a check that leaves it out will tell you everything is fine when it is
not. Run it once per project you sync into.

The other way to check is empirical: have a colleague watch one of the work items Lighthouse writes to,
then trigger a team or portfolio update. If no email arrives, suppression is working. Watch it with a
second account, not your own — Jira does not email you about your own changes, so testing with the
Lighthouse account's own inbox always looks quiet.

## Grant the permission

If the check says `false`, someone with Jira administrator rights can fix it in either of two places:

- **Per project** — *Project settings* → *Permissions* → grant **Administer Projects** to the Lighthouse
  account (or to a group or project role it belongs to). Repeat for each project you sync into. On a
  company-managed project this edits the project's permission scheme, which may be shared with other
  projects — check what else uses it before changing it.
- **Site-wide** — grant the Lighthouse account **Jira Administrator** (the global *Administer Jira*
  permission). This covers every project at once, but it is a broad right; prefer the per-project grant
  unless you sync into many projects.

## What "quiet" does not mean

Suppression covers **email notifications only**. Regardless of permission, every write still:

- appears in the work item's **history / changelog**,
- bumps the work item's **Updated** timestamp,
- fires **webhooks**, listeners and automation rules.

# Additional Fields

Lighthouse allows you to configure **Additional Fields** for Jira connections. These fields let you retrieve and display extra information from your Jira issues, including custom fields and built-in properties.

{: .note}
The community edition supports one additional field. You get unlimited with the premium license.

### Example Additional Fields
Following may be interesting additional fields for Jira:
- **Fix Version** (`Fix versions`)
- **Components** (`Components`)
- **Sprint** (`Sprint`)

### How to Add or Configure Additional Fields
You manage the additional fields of a connection on [Connection mapping](../../settings/connectionmapping.html#additional-fields). When adding a field, you will be prompted for:
- **Display Name**: A user-friendly name for the field.
- **Field Reference**: The Jira field name or key (e.g., `Flagged`, `customfield_10011`).

The Field Reference may also name an issue link type instead of a field. A Portfolio then reads its waits from that link type when it names the field as its Dependency Field, see [Naming a different link type](#naming-a-different-link-type). A Team's or Portfolio's Parent sources can name one too, see [Teams](../../teams/edit.html#naming-an-issue-link-type-on-a-jira-connection) and [Portfolios](../../portfolios/edit.html#naming-an-issue-link-type-on-a-jira-connection).

For help finding the correct field reference, see the [Jira custom field documentation](https://confluence.atlassian.com/jirakb/find-my-custom-field-id-number-in-jira-744522503.html). The UI provides direct links and helper text to guide you.

#### Example: Adding a Custom Field
Suppose you want to add a custom field called "Business Value". You would enter:
- Display Name: `Business Value`
- Field Reference: `customfield_12345`

# Options

## Request Timeout
- **Request Timeout (seconds)**: Controls how long Lighthouse will wait for a response from Jira before timing out. The default is `100` seconds, but you can adjust this in the connection settings if you experience slow network conditions or large queries.

# Query
Queries for Jira are written in [Jira Query Language (JQL)](https://www.atlassian.com/blog/jira/jql-the-most-flexible-way-to-search-jira-14). An example Query for a Team called "Lagunitas", where all issues for this Team are labeled with their team name, could look like this:

```
project = "LGHTHSDMO" AND labels = "Lagunitas"
```

You can use any kind of filtering you'd like and that is valid according to the JQL specification. An extended query that would exclude certain states would look like this:

```
project = "LGHTHSDMO" AND labels = "Lagunitas" AND status NOT IN (Canceled)
```

# Team Backlog
When you create a new team, you will have to define a query that will get the items that belong to the specific team backlog. The query should **not** specify *Work Item Types* (for example Story, Bug, etc.) nor specific *Work Item States* (like In Progress, Canceled), as those things will be specified outside the query.

{: .definition}
The work items we look for on team level are the ones that you plan with on that level. Often this would be *Stories* and *Bugs*. They should be delivering value and you should be able to consistently close them. *Subtasks* tend to be too detailed and technical (so they do not deliver value), while *Epics* may be too big (see [Projects](#projects) for more details on how to handle this). This is the general guidance, but your context might be different, so adjust this as needed.

{: .note}
Which item types count as Work Items, and which as Features, is chosen per connection on [Connection mapping](../../settings/connectionmapping.html). A Team ticks its types from that list.

What should be in there is everything else that defines whether an item is belonging to a team or not, like:
- Project (via *project*)
- Label (via *label*)
- Components (via *component*)
- Anything else that is needed to identify an item for your team, including custom fields if you have them

```bash
project = "LGHTHSDMO" AND labels in (Team B)
component = "Team A"
YourCustomField = "crypticValueThatIdentifesYourTeam"
```

{: .note}
The whole syntax of JQL is at your disposal. Remember, with great power comes great responsibility. Lighthouse will not be able to validate if what you write is making sense or not. There is a minimal verification on saving of a team, that makes sure that at least one item is found by the query. As long as that's the case, Lighthouse will assume it's correct.

# Projects
Projects are made up of items that have *child items* - in Lighthouse this is called a *Feature*. In a Jira context, this often means *Epics*. But it could be other (custom) types as well. The types a Portfolio reads are chosen on [Connection mapping](../../settings/connectionmapping.html).

When creating a project, you need to specify a query that will fetch the features that are relevant for this project. This may be via:
- Release (*fixVersion*)
- Label (*label*)
- Whatever else may identify a feature to belong to a specific project

As with the [Teams](#team-backlog), you do **not** have to specify work item type and state in the query itself when defining the project.

Example JQL Queries for Projects could look like these:

```bash
project = "LGHTHSDMO" AND fixVersion = "Release GCZ 1886"
project = "LGHTHSDMO" AND labels = "Version 1.33.7"
```

# Feature Order
The Order of Features (usually *Epics*, but it may be any other type) is based on the *Rank* property.

Jira is using the [LexoRank Algorithm](https://confluence.atlassian.com/adminjiraserver/managing-lexorank-938847803.html) to adjust the ranks. While it's quite interesting (you can read more about it [here](https://tmcalm.nl/blog/lexorank-jira-ranking-system-explained/)), it's not relevant that you understand it.  

What you must understand is that you simply need to re-order your items in Jira and that this order will be taken into account by Lighthouse. Higher up means higher priority, further down will mean less priority.



# Status and Work Item Type Names

Jira can translate the names of statuses and work item types, and it shows each person the names in their own language. Lighthouse always works with the original names, the ones the statuses and types were created with, whatever language the account behind your token uses. An account set to German and one set to English therefore see the same states and Work Item Types in Lighthouse. The names you configure on a Team or Portfolio are matched against these original names.

The [Board Wizard](#board-wizard) lists the original names too. If a Team or Portfolio was set up with translated names, for example *In Arbeit* where the status was created as *In Progress*, run the Board Wizard again or change the names to the original ones by hand.

At each refresh, Lighthouse reads Jira's list of statuses and its list of work item types. The refresh fails if one of them cannot be read, or if Jira reports a status or type that is still missing from its list after Lighthouse reads that list once more. The Task Manager then shows what Jira answered, and a Team keeps the Work Items from its last refresh. Make sure the account behind the token can browse every project your queries cover.

{: .note}
Jira Data Center has no separate original name, so Lighthouse uses the names it reports, as before. This has not been tested on a Data Center instance whose administrators translate status names.

# Board Wizard

Use the Jira Board Wizard to automatically discover and import configuration from the Boards in your Jira Instance. The Wizard will:
- Show you all available boards from your Jira instance
- Upon selection of a Board, fetch the JQL, Work Item Types, and State Configuration for the board

![Select Jira Board](../../assets/concepts/jira_wizard.png)

You may adjust all those values to your liking after that. For example, if the state mapping is not what you want to use.

{: .note}
If the Wizard cannot read your boards, or the board you selected, it says what Jira answered, for example *401 Unauthorized*, or *no answer* if Jira could not be reached. Check the connection's URL and sign-in details, then try again. If Jira answers but offers no board Lighthouse can use, the Wizard says so: the account may not have access to any board.

Please be aware that this is a one-time operation. Lighthouse does not keep your settings in sync with the selected board. If you make changes in your Jira board, you must either update them manually, or rerun the Wizard.

# Dependencies
Lighthouse reads what a Feature is waiting on from its **issue links**, taking every link whose inward description is *is blocked by*. That is Jira's default wording for the waiting end of a *Blocks* link.

Jira writes each link once and offers it from both ends: the waiting issue is handed an inward link, the issue being waited on an outward one. Only the waiting end is read, so each dependency is recorded once. The other link types — *relates to*, *duplicates* and the rest — arrive in exactly the same shape and are ignored, which is why the description matters. Lighthouse never creates, changes or removes a link.

{: .important}
A Jira administrator can rename link descriptions. If your Features are linked to each other but none of the links is called *is blocked by*, Lighthouse reads no dependencies at all — and writes a warning to the [Logs](../../settings/logs.html) naming the link descriptions it did see instead. Check there first if a portfolio shows no dependencies where you expect them.

This works the same on Jira Cloud and Jira Data Center; no extra configuration or field selection is needed.

### Naming a different link type

A Portfolio can read another link type instead. Add it as an Additional Field of the connection, with the link type's name or one of its two phrases as the Field Reference. Then name that Additional Field as the Portfolio's [Dependency Field](../../portfolios/edit.html#dependency-field). Lighthouse reads the waits from that link type alone, and the native *is blocked by* links are not read for that Portfolio.

Name the phrase on the end that waits. For Jira's *Blocks* link type that is *is blocked by*. The other end, *blocks*, reads the links the other way round and would show each dependency backwards. The link type's own name, or a phrase both ends share such as *relates to*, cannot say which end waits, so Lighthouse reads nothing from it and says so in the refresh history.

If the named link matches no link on any Feature of the Portfolio, Refresh History says so under the Portfolio's figures and lists the link names it did see. See [Refresh History](../../settings/refreshhistory.html).

What you then see is described on the [Features page](../../features/features.html#dependencies).
