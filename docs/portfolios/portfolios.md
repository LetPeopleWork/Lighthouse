---
title: Portfolios
layout: home
has_children: true
nav_order: 20
---

Portfolios are an essential building block for using Lighthouse. You can use Portfolios to keep track of when a set of Features that one or more teams are working on will be done. You can do the following things from this page:

- TOC
{:toc}

![Portfolio Overview](../assets/features/overview.png)

# Gain an Overview
The overview, as the name suggests, shows you a rough overview over all the portfolios. You can see which portfolios are defined, and how many Features are defined as part of this portfolio.

The Overview shows one table per level of your organization, the highest level first and the Teams last. If your organization has a level above the Portfolios, for example a *Strategy* level, its units have a table of their own above the Portfolios, with its own **Add** button. Everything on this page works the same for the units of every level above the Teams: you create, edit, open and delete them the same way, and their pages look the same as a Portfolio's page.

![Overview with three levels](../assets/features/overview_threelevels.png)

Long names are cut with an ellipsis and show in full on hover or keyboard focus. The *Delete* action is pinned as the last column, and a soft shadow on an edge shows that more columns are out of sight. On a phone, *Details*, *Edit*, *Clone* and *Delete* are folded into one **⋮** menu at the end of the row.

The *Deliveries* and *Reports* columns show at most two entries each: a chip per Delivery, and each [report](../reports/reports.html#reports-on-the-overview) by name. When a portfolio has more, a *+N more* link under them opens its Deliveries or Reports tab. While a cell is loading it shows a small spinner, and if its data cannot be loaded it says *Couldn't load Deliveries* or *Couldn't load Reports* rather than claiming there are none.

# Create a new Portfolio
If you want to create a new portfolio, click on the **Add Portfolio** button of the Portfolios table. On a level above, the button names that level's unit, for example **Add Strategy**. That will bring you to the [Portfolio Creation Page](./edit.html). The wizard picks the connection by itself when there is only one, and the Portfolio's item types are ticked from that connection's [Connection mapping](../settings/connectionmapping.html). If your organization works with [Teams only](../settings/terminology.html#work-with-teams-only), a Portfolio cannot be created.

# Navigate to the Portfolio Details
If you want to see more details for a specific portfolio, either click on the ℹ️ icon on the right side of the portfolio or the portfolio name to navigate to the [Portfolio Details](./detail.html).

# Modify an existing Portfolio
If you want to modify the settings of an existing portfolio, click on the 🖊️ icon on the right side of the portfolio. This will bring you to the [Portfolio Modification Page](./edit.html).

# Delete a Portfolio
If you want to delete a portfolio, you can click on the 🗑️ icon on the right side of the portfolio. This will permantenly delete this portfolio.

![Portfolio Deletion](../assets/features/portfolios_delete.png)

{: .important}
Deleting a portfolio will remove it from Lighthouse with no functionality to undo this change. This will not remove any of the involved teams in this portfolio though. The portfolio's [reports](../reports/reports.html) are deleted with it. Its Features that belong to no other portfolio leave the teams' Features tabs and their forecasts at once, even when a Feature in another portfolio names one of them as its parent. That Feature then shows its parent by its ID instead of its name, see [Parent](detail.html#parent).

{: .note}
You can always add a portfolio again using the same queries. Deleting a portfolio has no effect at all on the data in your Work Tracking System.


# Constraints in the Free Version
If you are using the free version, you are restricted to one Portfolio on a single Lighthouse instance. Levels above the Portfolios need a [Premium license](../licensing/licensing.html#licensed-features); without one, units on those levels stay readable but are not refreshed.

{: .important}
If you have more than the allowed number, Lighthouse will prevent any updates to all portfolios until you are not above the maximum number.
