---
title: Demo Data
layout: home
parent: System
grand_parent: Settings
nav_order: 4
---

# Demo Data
Whether you just installed Lighthouse and want to see how it works, or you look for specific scenarios for teaching, we've got you covered. Lighthouse offers you to load various sample scenarios with just one click.

![Demo Data](../assets/settings/demodata.png)

{: .important}
Please be aware that loading demo data will remove any existing Portfolios and Teams.

{: .note}
The *Three Levels* scenario adds a third level on top, named *Program* with the item *Objective*, and needs a [Premium license](../licensing/licensing.html#licensed-features). Loading a demo scenario first removes the existing Teams and Portfolios and every level above the Portfolios, so the next scenario starts from Teams and Portfolios again.

There are various scenarios, some of them are available in the community edition, while others require you to have a license.


| Scenario Name | Description | Use Cases | Free vs. Premium |
|---------------|-------------|-----------|------------------|
| When Will This Be Done? | One team with a decent throughput, that works on one portfolio with a set of features. | Basic flow metrics and forecasting demonstrations, onboarding new users, showing Monte Carlo principles | Free |
| Too Much WIP | A team that is super busy, but progress is slow. | Teaching WIP limits, demonstrating flow problems, capacity planning discussions | Free |
| Product Launch | Two teams, one product they work on together. When can we launch? | Multi-team coordination, release planning with probabilistic forecasting | Free |
| Flow in Scrum | A team that is focusing on delivering at the end of their Sprint. What does it do to their flow? | Show how it impacts *flow* if we're operating with bigger batches in the name of Scrum (*we're aware that this is a Scrum Antipattern - yet it's sadly how many teams operate*) | Premium |
| It's Not Always What It Seems | Two teams that look a certain way on first glance. Explore all Flow Metrics to get a full picture and don't draw conclusions before. | Advanced analytics training, avoiding metric misinterpretation, comprehensive flow analysis | Premium |
| Dependencies | Features that wait on other Features, and Features several Teams work on. Which dependencies can Lighthouse act on, and which not? | Cross-team dependencies and program management. Shows three kinds of [dependency warning](../features/features.html#warnings) side by side: one Feature waits on a loop, one on a Feature ranked below it, and one on a Feature shared with a team that has closed nothing, which also shows the [Cannot forecast](../concepts/howlighthouseforecasts.html#when-a-team-cannot-be-forecast) state | Premium |
| Quarterly Planning | See how a Quarterly Planning could look like for a Team that uses Monte Carlo Forecasts | Strategic planning sessions, OKR setting, long-term forecasting | Premium |
| New Product Initiative | A portfolio with 20 unstarted features representing a new product in early planning stages | Initial forecasting for new initiatives, capacity planning, backlog prioritization, demonstrating "when will we finish?" forecasts | Premium |
| Shared Features | Two portfolios that both work on the same Feature. Where does shared work sit in the order? | Showing that a Feature belongs to more than one Portfolio yet holds a single place in the forecast order, explaining the [Features page](../features/features.html) and its position column | Premium |
| Three Levels | Two Teams, two Portfolios, and Programs above them on a third level, whose items are called Objectives. How do dates and progress add up across the levels? | Showing a level above the Portfolios: one Objective with a date blended from the Features below it, one Objective that [cannot be forecast](../concepts/howlighthouseforecasts.html#forecasts-above-the-portfolios) because no Feature names it as parent, and Features without a parent on the next level up | Premium |

## Feedback
We'd love to hear from you! Reach out to us at [contact@letpeople.work](mailto:contact@letpeople.work) or through our [Slack Channel](https://join.slack.com/t/let-people-work/shared_invite/zt-38df4z4sy-iqJEo6S8kmIgIfsgsV0J1A) if you have feedback on the scenarios or wish something else to be covered or adjusted.

Our goal is to make the scenarios useful so you can show the value of continuous flow and probabilistic forecasting. So please don't hesitate to get back to us!