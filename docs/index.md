---
title: Overview
layout: home
nav_order: 1
---

Lighthouse is a source-available, self-hosted flow metrics and Monte Carlo forecasting tool for software delivery teams. It helps you run probabilistic forecasts in a continuous and simple way: it connects to your Work Tracking Tool (currently Jira, Azure DevOps, Linear, ServiceNow and CSV are supported) and will automatically update your team's flow metrics and Throughput as well as your portfolio's forecasted delivery dates. Everything runs on your own infrastructure, so your data never leaves your network.

<div style="text-align: center;">
    <img src="./assets/features/teamdetail.png" alt="Team Forecasts" style="max-width: 500px;">
</div>

You can use it with a single Team for doing manual "When" and "How Many" forecasts, as well as for tracking Portfolios with one or multiple Teams. Above the Portfolios you can add as many [levels](./concepts/concepts.html#levels) as your organization needs.

Lighthouse is provided free of charge, with its source public and inspectable, by [Let People Work](https://letpeople.work). If you want to learn more about the tool, what we can offer you and your company, or just want to chat, [please reach out](https://letpeople.work#contact).

## Standalone and Server Edition

Lighthouse is available in two editions to suit different needs:

| | **Standalone** | **Server** |
|---|---|---|
| Best for | Individual use on a single machine | Teams sharing a central instance |
| Installation | Native desktop app | Web server (binary or Docker) |
| Multi-user access | ❌ Single user only | ✅ Unlimited concurrent users |
| Auto-updates | ✅ Built-in | ✅ In-app notification |
| Platforms | Windows, macOS, Linux | Windows, Linux, Docker |
| Database | Local SQLite (one per system) | SQLite or PostgreSQL |

See [Installation](./Installation/installation.html) for detailed setup and guidance on which edition to choose.

## Documentation Structure
The documentation is structured into chapters. In [Installation](./Installation/installation.html) you can find information about how to get started with setting up Lighthouse.

Under [Configuration](./Installation/configuration.html) you'll find all options that are supported. This includes various ways of how to configure Lighthouse itself, as well as how you can connect to Work Tracking Systems like Jira and Azure DevOps.

[Concepts](./concepts/concepts.html) guides you with your first steps in Lighthouse. For specific product areas see the top-level sections: [Teams](./teams/teams.html), [Portfolios](./portfolios/portfolios.html), [Metrics](./metrics/metrics.html), [AI Integration](./aiintegration.html), and [Settings](./settings/settings.html).

In [FAQ](./faq/faq.html) you find frequently asked questions.

## Contributions
If you want to help us improve the documentation, please check out the options under [Contributions](./contributions/contributions.html).