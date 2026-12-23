---
title: Concepts
layout: home
nav_order: 60
has_children: true
---

This section will give you a brief overview over how to set up Lighthouse with connections to your work tracking system, add teams and create portfolios.

Lighthouse currently works with [Jira](./worktrackingsystems/jira.html), [Azure DevOps](./worktrackingsystems/azuredevops.html), [CSV](./worktrackingsystems/csv.html), [Linear](./worktrackingsystems/linear.html), and [ServiceNow](./worktrackingsystems/servicenow.html). Check out the dedicated subpages for details on how to configure it Lighthouse for the respective systems.

For external automation clients and integrations, use the [API Versioning](./api-versioning.html) contract as the source of truth.

- TOC
{:toc}

Once you're done with the basics, check out the detailed description of the product areas such as [Teams](../teams/teams.html) and [Portfolios](../portfolios/portfolios.html).

# Overview
Lighthouse has a few basic components that you need to be aware of:
- Work Tracking Systems that define how to connect to your systems
- Queries are how you can filter data for Teams and Portfolios
- Team are entities that have a Throughput and work on a dedicated backlog
- Portfolios are having Features where one or more teams work on
- Levels tie these together: Teams work on Work Items, which roll up into Features of Portfolios

The following chart shows those building blocks and how they interact.

```mermaid
%%{init: {'theme': 'neutral'}}%%
flowchart TD
    A(Team) -->|has| G[Throughput]
    A -->|uses| B(Work Tracking System)
    C(Portfolio) -->|uses| B
    C -->|contains| H[Features]
    A -->|contributes to| C
    B -->|uses| F[Query]
    F -->|connects to| D(Jira)
    F -->|connects to| E(Azure DevOps)
    F -->|connects to| I(...)
```

# Levels
Lighthouse has as many levels as your organization needs. One Team, one Portfolio, or one entry of a level above is called a **unit**. On the first level, **Teams** work on **Work Items**. On the second level, **Portfolios** hold **Features**, and Work Items roll up into the Features they belong to. Each further level groups the items of the level directly below it, for example a *Strategy* level whose *Initiatives* hold Features. These are the seeded words; your organization may use its own on [Structure & terms](../settings/terminology.html#levels). A new level is always added on top; the third level and higher need a [Premium license](../licensing/licensing.html#licensed-features). Without Premium, the levels above the second level are frozen: you can open and delete their units, but they are not refreshed and cannot be changed.

Which item types of a Work Tracking System count at each level is decided once per connection on [Connection mapping](../settings/connectionmapping.html). The units of each level tick their types from that level's list. The same page holds the additional fields of the connection, the defaults each level's units follow, and write-back.

If you only work with Teams, you can remove the levels above them, from the top down. Lighthouse then has one level: Teams and their Work Items, and no Portfolios, Features or Deliveries. See [Work with Teams only](../settings/terminology.html#work-with-teams-only).

# Work Tracking System
The Work Tracking System is the place where your backlog lives. Lighthouse is designed to onboard more systems as needed, join our Slack or reach out via email if you'd like to see a new system supported.

Currently supported are [Jira](./worktrackingsystems/jira.html), [Azure DevOps](./worktrackingsystems/azuredevops.html), [Linear](./worktrackingsystems/linear.html), [ServiceNow](./worktrackingsystems/servicenow.html) and [CSV](./worktrackingsystems/csv.html).

{: .note}
ServiceNow is supported at **team level only** — portfolios are not available for it. See the [ServiceNow page](./worktrackingsystems/servicenow.html#portfolios) for the reason. Linear fills the first two levels, Teams and the level above. Jira, Azure DevOps and CSV fill every level. Each connection offers only the levels its tracker can fill, see [Connection mapping](../settings/connectionmapping.html#only-the-levels-a-tracker-can-fill).

The general workflow is the same for any Work Tracking System, the difference is in the information required to connect to the system and how to write the [queries](#query).

## Creating a Work Tracking System Connection
You can create a new connection to your work tracking system under **Settings → System → Connections**.

Once defined, you can reference them via name when you set up your teams and portfolio. What information is needed for the connection depends on the specific Work Tracking System, please check in the subpages for your system to get more detailed information.

![Work Tracking Systems](../assets/concepts/worktrackingsystem_type_selection.png)

# Query
Lighthouse is using the built-in query languages from the work tracking systems to fetch the data needed for the forecasts. This makes the tool flexible and allows you to define teams and portfolios in whatever way makes sense to you.

For specifics on the query language as well as some examples and support, check the specific subpages for your system.

# Teams
Before we can forecast anything, we need to have at least one team configured.

{: .definition}
> A team is defined by the fact that it is getting items to done. Or in other words, each team has a [Throughput](https://kanbanguides.org/english/#elementor-toc__heading-anchor-10).    

Lighthouse needs the Throughput to create forecasts. How to get this Throughput depends on the [Query](#query). It's up to you how you want to define this in Lighthouse.

It often make sense to use the same team definition that you have in your environment. However, there might be situation when you want to define it differently, for example 'merging' the Throughput of two teams and model it as a single team in Lighthouse.

Most often also the team level items are something like *User Stories* and *Bugs*. However again, you can define what types should be included in this defintion. You may change this to other types. If you are looking to forecast completion dates of Epics, you may want to check out the use of [Portfolios](#portfolios).

{: .note}
> You need at least one team, and then you can start making use of Lighthouse. See [Teams](../teams/teams.html) and [Portfolios](../portfolios/portfolios.html) for details on product areas.

# Refinement

Before a team starts on a Work Item, it usually refines it: clarifies what is needed, slices it and gets a feel for its size. Most teams have one or more states for work at that stage, such as *Backlog* or *Analysing*.

A Team admin marks those states as the Team's **refinement states**, chosen from its *To Do* and *Doing* states. The Team's **Refinement** tab then lists every Work Item in those states, in backlog order, so the team sees what is waiting to be refined. Refinement states do not change any metric or forecast.

Lighthouse then helps with the two questions every refinement raises:

- **How much should we refine?** Refine enough, then stop. Once the Team says when it refines, Lighthouse runs a How Many forecast on the Team's Throughput over one Refinement cycle (the working days between the next Refinement and the one after it) and turns it into a range, for example 5–8 Work Items. Whatever the next Refinement leaves ready has to last that long. The tab compares the Work Items already ready with that range and says whether the Team is **below** it (refine more), **in** it (nothing more is needed) or **above** it (stop refining: refined work that waits goes stale), and it marks which Work Items are needed first.
- **Is this Work Item small enough?** Every Team member answers one question per Work Item: is it doable within our [SLE](../teams/edit.html#service-level-expectation)? The answer is *Yes*, *Yes, if…* (with the condition) or *No*, and anyone can add a comment or ask a question. Votes are open all the time, so nobody has to wait for a meeting. Enough Yes votes make a Work Item Ready; a No or several conditions send it to discussion instead. A Team whose work tracking system already records when a Work Item is ready can let rules decide that instead, and the votes then serve as a second opinion.

See [Team Settings](../teams/edit.html#refinement) and [Team Details](../teams/detail.html#refinement) for how to set it up and what the tab shows.

# Portfolios

{: .definition}
> A Portfolio as a collection of *Features*. A feature is a higher-level item that contains child-items. The child-items are the items that the [Teams](#teams) are working on. Many teams can contribute to a single portfolio, and each team can be involved in many portfolios.

Portfolios allow to scale your forecasts beyond the team level. When you need to answer when your collection of *Features* will be done, defining a portfolio is the way to go.

Refer to [Portfolios](../portfolios/portfolios.html) to get more details on how to fine-tune and configure Portfolios.

# Forecast
All of the above is done so that in the end we can run forecasts. Lighthouse is using *Monte Carlo Simulations* to run *How Many* (can be done for a specific team) as well as *When* forecasts. See [How Lighthouse Forecasts](./howlighthouseforecasts.html) for more details.

# Feature Order
The order or features is crucial when forecasting completion dates. Lighthouse will forecast the features in order, *top* to *bottom*, based on the **all Features** that are defined in this Lighthouse instance.  

It is therefore important that you maintain your Feature Backlog and adjust the order based on the needs of your business.

{: .recommendation}
Predictability is not something you are, it's something you do. Lighthouse will not be valuable if the input data is not good. You may also use Lighthouse to make suboptimal backlogs or subpar backlogmanagement more transparent.

Check [Jira](./worktrackingsystems/jira.html#feature-order) or [Azure DevOps](./worktrackingsystems/azuredevops.html#feature-order) for more details on how the order is defined.