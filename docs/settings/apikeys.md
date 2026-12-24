---
title: API Keys
layout: home
parent: Access
grand_parent: Settings
nav_order: 2
---

# API Keys

API keys let you authenticate non-browser Lighthouse clients such as the CLI, MCP servers, scripts, and other automation workflows. If you are setting up Lighthouse for AI clients or automation, start with [AI and Automation](../aiintegration.html) and then come back here to create the credential.

![API Keys Settings](../assets/settings/apikeys.png)

## Why API Keys Exist

Browser users sign in through the normal Lighthouse authentication flow. Automated clients are different: they need a stable credential they can send on each request without an interactive login.

Typical use cases include:

- Running `lh` from a terminal or CI pipeline
- Starting `@letpeoplework/lighthouse-mcp-stdio` for a local AI client
- Hosting `@letpeoplework/lighthouse-mcp-http` as a shared MCP endpoint
- Writing custom scripts that call Lighthouse programmatically

## Prerequisite: Authentication Must Be Enabled

API keys are only available when Lighthouse authentication is enabled. If authentication is disabled, the API Keys settings page will show an informational message and the **New API Key** action will remain unavailable.

See [Authentication](../Installation/authentication.html) for the full setup.

{: .note}
API keys are intended for non-browser clients. They complement interactive sign-in; they do not replace it.

## Creating a New API Key

1. Open *Settings*, then *Access*.
2. Go to *API Keys*.
3. Click *New API Key*.
4. Enter a **Name** and, optionally, a **Description**.
5. Optionally expand **Scopes** to restrict the key to specific units. Each scope row picks a scope type (System, or one of your levels, for example Team or Portfolio), an access (read or write), and — for a level — the specific unit on it. A level above the Portfolios, such as a Strategy level, is listed like any other level.
6. Create the key and copy the generated plaintext value immediately.

A key can also create keys through the API. A key with scopes must name scopes for the new key, within its own rights: asking for a key without scopes is refused, because such a key would carry all of its owner's rights.

The same rule holds when a key with scopes lists or deletes keys through the API. It sees and deletes only those of its owner's keys that it could create itself. Any other key is missing from the list, and deleting it answers as if it did not exist. A key without scopes, and you when you are signed in, can list and delete all of your keys.

![Create API Key Dialog](../assets/settings/apikeys_create.png)

{: .important}
The plaintext API key is shown only once, directly after creation. Lighthouse stores only a protected representation of the key. If you lose the value, you must delete the key and create a new one.

## What a Key Looks Like

A key has this form:

```text
lh_<id>_<secret>
```

`lh_` marks it as a Lighthouse key. The ID has 16 characters and tells Lighthouse which key you sent, so it checks only that one. The secret is long and random, and it is what proves that the key is yours. Always use the whole value: part of a key does not sign in.

The ID is not a secret. Lighthouse shows its beginning in the list of keys so you can tell your keys apart. It never shows the secret again.

## Managing Existing Keys

The API Keys table shows metadata for each configured key:

| Field | Meaning |
| --- | --- |
| Name | Friendly label for the key |
| Key | The beginning of the key: `lh_` and the first 8 characters of its ID, followed by `…`. A key created before keys had an ID shows a dash. |
| Description | Optional note about where the key is used |
| Created At | When the key was created |
| Last Used | When the key was most recently used |

When RBAC is enabled, an additional **Scopes** column is shown. Each cell renders the per-key permission rows (role + scope target), or **Unrestricted** for keys that were created without explicit scopes (these inherit the owner's permissions at runtime). When RBAC is disabled, the Scopes column is hidden and scopes do not restrict which Teams and Portfolios a key can read or change. They still limit which keys it can create, list and delete.

This makes it easier to distinguish long-running automation keys from test credentials and to spot keys that are no longer in active use.

## Deleting a Key

Keys can be deleted at any time from the *Actions* column.

Deletion is permanent. There is no in-place rotate or reveal action. The normal lifecycle is:

1. Create a new key.
2. Update the consuming script, CLI config, or MCP server.
3. Delete the old key.

## Keys Created by an Earlier Version

Keys that were created before keys had the `lh_` form keep working, and they have no end date. You do not have to change your scripts or client set-ups.

The first time such a key signs in after the update, Lighthouse stores a fast way to check it. This happens by itself. The key keeps its value, and the **Key** column keeps showing a dash for it. Until that first use, Lighthouse can only check the key the slow way.

## Too Many Attempts

The slow check of an older key costs the server a lot of work, and anyone can send wrong keys in the older form without signing in. So Lighthouse limits it: in 60 seconds, at most 10 requests can cause a slow check. The limit counts all callers together, separately in each running Lighthouse server.

A request beyond the limit is not checked. It is answered with `429 Too Many Requests` and a `Retry-After` header that gives the seconds to wait. The answer says nothing about whether the key is right or wrong.

A script should read `Retry-After`, wait that many seconds, and send the same request again.

Keys in the `lh_` form never meet this limit, and neither does an older key that has signed in since the update. A request can be told to wait when it sends an older key that has not signed in since the update, or a key in the older form that is mistyped or was deleted. If somebody keeps sending wrong keys, this can happen again and again. Once every older key in Lighthouse has signed in, nobody is told to wait any more. What helps at once is to create a new key and use it instead.

Whoever runs the Lighthouse server can change the limit in the [server configuration](../Installation/configuration.html#limit-on-slow-api-key-checks). There is no setting for it in the app.

## Using the Key

Most Lighthouse automation clients read the key from `LIGHTHOUSE_API_KEY`.

CLI example:

```bash
LIGHTHOUSE_API_KEY=<key> lh team list --json
```

MCP stdio example:

```bash
LIGHTHOUSE_URL=https://lighthouse.example.com \
LIGHTHOUSE_API_KEY=<key> \
npx -y @letpeoplework/lighthouse-mcp-stdio
```

MCP HTTP example:

```bash
LIGHTHOUSE_URL=https://lighthouse.example.com \
LIGHTHOUSE_API_KEY=<key> \
npx -y @letpeoplework/lighthouse-mcp-http
```

For broader setup examples, including Docker and MCP client configuration, see [AI and Automation](../aiintegration.html).