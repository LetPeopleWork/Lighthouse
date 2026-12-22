---
title: Work Tracking Systems
layout: home
parent: System
grand_parent: Settings
nav_order: 1
---

# Work Tracking Systems
Work Tracking System connections are managed under **Settings → System → Connections**.

![Work Tracking Systems](../../assets/settings/worktrackingsystems.png)

## Adding New Work Tracking Systems
You can set up new Connections via the *Add Connection* button, and have to provide the details according to the selected Work Tracking System Type.
See [the concepts](../../concepts/concepts.html#work-tracking-system) for more details and how to specify it for your specific system.
For Jira, Azure DevOps and ServiceNow, one step is **Item types per level**: it proposes which types count on each level, and you can change them there or later on [Connection mapping](connectionmapping.html#what-a-new-connection-starts-with).

## Modifying Existing Systems
It may happen that you want to adjust your existing connections. For example if the URL changes, you want to adjust your connection details (due to an updated token), or simply want to rename it.
You can do so by clicking on the 🖊️ icon on the right side of the work tracking system, and then adjust your settings as needed.

To keep a stored secret, leave its field empty. You only enter it again to replace it, or when you change the address.

{: .important}
**Changing the address asks for the credentials again.** A change to the *Jira Url*, *Azure DevOps Url* or *Instance Url* does not send the stored token or password to the new address. **Save** and **Validate** stay disabled until you enter it, and the page says *The address changed. Enter the token again.* A connection that signs in with OAuth is signed out instead: the page says *Saving signs this connection out. Sign in again after saving.* Changes that keep the address, such as a new name, need no secret.

The item types, additional fields, level defaults and write-back of a connection are not on this page. They are on [Connection mapping](connectionmapping.html); the link *Mapping and level defaults* on the connection's page takes you to its sub-tab.

## Deleting Systems
You can also delete Work Tracking Systems if they are not needed anymore. To do so, you can click on the 🗑️ icon on the right side of the work tracking system. This will permanently delete this work tracking system.

{: .note}
You can only delete a Work Tracking System if no team and portfolio is using it. If the connection is still referenced by any team or portfolio, Lighthouse will block the deletion and show an error message. Either remove or reassign those teams and portfolios first, then retry.

## Is this connection still working?
Lighthouse keeps a health state per connection — healthy, unreachable, or credentials refused — and the [Task Manager](taskmanager.html) in the header is where you see it, together with a **Test connection** button that asks your system right now. Use it after re-entering a token: you do not have to wait for the next refresh to find out whether it worked.

## Work Tracking System Settings
There are settings that apply to any configured Work Tracking System setting. These you can find below the available and configured systems. Those settings are *advanced* settings, and in general, you ideally never need to adjust them. However, there are situations where this may be coming in handy.

### Request Timeout
You can override the default timeout for the requests that are made to your Work Tracking System. If you do so, it means that it Lighthouse will wait potentially longer for an answer from your system.

This can be useful if you're using a query that returns many items, and your system is not very fast in responding. This is more likely to happen if you're using an internally hosted system (for example Jira Data Center) which may not run on the fastest hardware.

To override, simply toggle on the override button, and specify the desired timeout in seconds. The default timeout when no override is active is 100 seconds. So if you override, you most likely want to be above that.

## Moved to Connection mapping
<a id="additional-fields"></a>Additional Fields, <a id="defaults-for-teams-and-portfolios"></a>defaults for Teams and Portfolios and <a id="data-sync-mappings"></a>write-back are set up under **Settings → Organization → Connection mapping**:

- [Additional fields](connectionmapping.html#additional-fields)
- [Defaults](connectionmapping.html#defaults)
- [Write-back](connectionmapping.html#write-back)
