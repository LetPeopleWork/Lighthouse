---
title: Licensing
layout: home
nav_order: 3
has_children: false
---

# Two different licenses

Two separate things on this page are called a "license", and they are not related:

- **The source code license** governs what you may do with Lighthouse's source code. It applies to everyone. That is the section immediately below.
- **The premium license key** is the *license.json* file you buy to unlock premium capabilities. Everything from *About Licenses* onwards is about that.

# The source code license

Lighthouse is **source available**. The source is public on GitHub, you can read it, run it, audit it and change it for your own use. It is not open source under the Open Source Initiative's definition, and it is not closed.

## What changed, and when

Lighthouse was published under the MIT License from 2025 until **v26.9.9.9**, released on 9 September 2026. Everything up to and including that release **remains MIT licensed in perpetuity** — that does not change, and it is not retroactive. If you are running one of those versions, or hold a copy or a fork of one, your rights under the MIT License are untouched.

Source from after that point is under the Lighthouse Source Available License 1.0. The full text is in the [LICENSE file](https://github.com/LetPeopleWork/Lighthouse/blob/main/LICENSE).

## What this means for you

For almost everyone, nothing changes. Find yourself below; the tables after it have the detail.

**You run Lighthouse inside your company.** Nothing changes. Run it on your own infrastructure for as many people as you like. Read and audit every line — which is what makes "your data never leaves your network" a checkable claim rather than a promise. Change the code for your own needs, as much as you like, run your modified version, and use a code assistant to help you do it.

**You consult or coach with Lighthouse.** Both shapes of that work are permitted, and stay permitted even though we offer such services ourselves: helping a client set up and run **their own** deployment, and pulling a client's data into **your own** instance and handing them the forecast, report or advice. What you may not do is give the client access to your instance — see the note below the tables.

**You build on top of Lighthouse.** Plugins, extensions, integrations, applications built around it, and tools that consume its output or API are all fine. The line is a separate product whose *primary purpose* is to provide what Lighthouse provides, instead of Lighthouse — and that line holds even when the product never leaves your own company.

**You are evaluating Lighthouse.** Read it, run it, study it, test it, fork it and keep your changes to yourself. Reading and studying the source to understand how it works is a right no license can take away from you. If you are looking at an older release, *What changed, and when* above tells you which terms it carries.

The restrictions are about what you may provide to **other people**, not about what you do with your own instance.

## Allowed, and not allowed

These examples are guidance to help you find the boundary. They do not expand or restrict the rights the LICENSE file grants — where an example and the LICENSE disagree, the LICENSE governs.

**Allowed**

| You want to | Fine? |
|---|---|
| Run Lighthouse for your whole company from one instance | Yes |
| Modify Lighthouse heavily and run your own version internally | Yes |
| Use a code assistant or AI agent to make those modifications | Yes |
| Write a plugin or extension for Lighthouse | Yes |
| Integrate Lighthouse with another tool you use | Yes |
| Build a dashboard or report that consumes Lighthouse's output or API | Yes |
| Build an internal tool that does something else and happens to overlap Lighthouse in places | Yes — unless replacing Lighthouse becomes its primary purpose |
| Fork the repository and keep your changes to yourself | Yes |
| Read, study and test the source to understand how it works | Yes — and no license can take that right away |
| Install, configure, operate, train on or consult about Lighthouse **on a client's own deployment** | Yes |
| Analyze a client's data on **your own** instance and hand them the forecast, report or advice | Yes |

**Not allowed**

| Someone wants to | Why not |
|---|---|
| Offer Lighthouse, or a modified Lighthouse, as a hosted or managed service to others | It is a hosted service built on our software |
| Run Lighthouse **for** a client, on infrastructure you control, so they get access rather than running it | Same reason — the client must run their own instance |
| Give a client a login, a shared dashboard, or an embedded view of *your* instance | Same reason — they are getting access to the software, not your analysis of their data |
| Remove or bypass the license key check, or hide the features it protects | Named directly in the license |
| Remove or alter the licensing and copyright notices | Named directly in the license |
| Build a separate forecasting product out of Lighthouse's source that replaces it | It is a competing substitute — and this holds even if it is free, even if it is only used inside one company, and even if it is rewritten in a different language |
| Feed the source to an AI to produce any of the above | The result is what matters, not how it was produced |

{: .note}
> **"Can our platform team build our own internal dashboard?"** Almost always yes. The question splits three ways:
>
> - **It reads what Lighthouse produces** — forecasts, exports, the API — and presents it your way. **Fine.** That is a tool consuming output, and it stays fine however polished it gets.
> - **It does something else** — a delivery portal, an exec report, a team scorecard — and overlaps Lighthouse in places. **Fine**, unless providing substantially what Lighthouse provides becomes its primary purpose.
> - **It reimplements the forecasting so you can stop running Lighthouse.** That is the case that is not allowed, and it stays not allowed even though the tool never leaves your company and you never sell it.
>
> The test is not how much it overlaps. It is whether the thing is built to replace Lighthouse or to work with it. If you are building the first kind and it grows into the third, talk to us before it does — that is a conversation, not an enforcement problem.

{: .note}
> If you are a consultant or coach working with Lighthouse, both of these are explicitly permitted, and stay permitted even though we offer such services ourselves:
>
> - helping a client set up, run and get value from **their own** Lighthouse deployment; and
> - pulling a client's data into **your own** instance, and handing them the forecast, report or advice that comes out of it.
>
> The line is what the client ends up with. Your analysis of their data is your work product. Access to a running Lighthouse is the software itself, and giving them that — a login, a shared dashboard, an embedded view — makes your instance a hosted service for them, which is not permitted.
>
> Two practical notes for that second case. A premium license covers the **organization that bought it**, so your own instance is covered by your license; a client running their own instance needs their own. And pulling a client's delivery data onto your infrastructure is a data-protection question as well as a licensing one — our "your data never leaves your network" claim is about *their* network, so agree that move with them in writing.

**If you are not sure**, ask us at [letpeople.work](https://letpeople.work#contact){:target="_blank"}. A question is cheaper for both of us than a guess.

## Why we changed it

The short version: publishing the source is how we let you verify that Lighthouse keeps your delivery data on your own infrastructure, and we want to keep doing that. What we did not intend was to hand someone a complete forecasting product to resell, or to make the paid tier trivially removable. The MIT License permitted both. This one does not, and changes nothing else.

There is a free Community edition, and there always will be.

# About Licenses
Lighthouse is free to use in the basic version, and certain features require a license key. The license key can be acquired through the https://letpeople.work website.

A license unlocks [Premium Capabilities](#licensed-features) that are aimed at enterprises and make your life easier if you want to scale the usage of Lighthouse.

The revenue we are making through the licenses fund the development, and most of the premium features will eventually be made available in the free version as well.

After you purchased a license through our website, you will get an email with your license which comes in form of a *license.json* file. This license file than can be loaded in your Lighthouse instance and will instantly unlock the premium capabilities of this instance.

{: .important}
Be aware that **any** manual modification in the license file will lead to the file becoming invalid and thus will not unlock any premium capability in Lighthouse

The license can be used in up to 50 instances within the organization that has aquired the license. The license is valid for one year, from the date of purchase. After this, Lighthouse will go back to the non-premium version, until you renew your license.

{: .note}
Please check https://letpeople.work for the complete and up to date terms and conditions

# Licensed Features
There are two kind of "Premium Features" that you unlock with a license. Some features are constraints that are meant to be permanent, as they are mainly useful when the tool adoption is scaling within an organization. These are the constraints that are in place if you are a free user:
- Maximum of three teams per Lighthouse instance (compared to unlimited teams with a license)
- Maximum of one portfolio per Lighthouse instance (compared to unlimited portfolios with a license)
- One [report](../reports/reports.html#community-and-premium) of each type per team and per portfolio, for example one Then & Now report and one Metrics report (compared to unlimited reports with a license)
- Levels above the second level are frozen when a Premium license ends: you can open and delete their units, but they are not refreshed and cannot be changed. The place of a level in the structure decides this, not its name. See [Add a level](../settings/terminology.html#add-a-level)
- Two levels, Teams and the level above. A third level and higher cannot be [added](../settings/terminology.html#add-a-level)
- Levels keep their names: [renaming a level](../settings/terminology.html#rename-a-level) needs a license
- No [write-back](../settings/connectionmapping.html#write-back) of metrics and forecasts to your work tracking system. Write-backs left over from a license can be deleted, and are not written
- One [additional field](../settings/connectionmapping.html#additional-fields) per connection

{: .important}
If you have more than the maximum amount of teams or portfolios, the continuous update for **all** teams and portfolios will stop, until you will get under the limit again.

{: .note}
Lighthouse checks your license and your current number of Teams and Portfolios once per page and shares the answer with every button that creates a Team or a Portfolio: the *Add Team* and *Add Portfolio* buttons, the Get Started steps, the create wizards and *Create*/*Save* on a new or copied Team or Portfolio. While the check is still loading, these stay disabled. If it could not be done, they stay disabled and say *Couldn't check your license. Reload the page to try again.* (on a copied Team or Portfolio, the save indicator at the top reads *Not saved: Couldn't check your license. Reload the page to try again.*). At the free limit they are disabled with a note that free users can only create up to the limit. Changing the settings of an existing Team or Portfolio is never blocked by the check.

A create that does not come through these buttons, for example from a script, the [API](../aiintegration.html) or a client, is checked too. At the free limit Lighthouse refuses it with `403 Forbidden` and the answer *Free users can use up to 3 Teams.* or *Free users can use up to 1 Portfolio.* The answer uses your own words: if you renamed *Team* or *Portfolio* under [Terminology](../settings/terminology.html), it says your word, singular for a limit of 1 and plural otherwise.

On top of those permanent constraints on the free version, there will be some features that become available to premium users first, and eventually will make their way to the free tier.

{: .note}
For an up to date list of Premium Features please consult our [Website](https://letpeople.work/lighthouse#lighthouse-premium)

# License Information In Lighthouse
In Lighthouse, you can see the License Status in the toolbar:
![Toolbar](../assets/licensing/toolbar.png)

The same details are on **Settings → System → License**, which also holds the buttons to load, update and clear a license:
![License tab](../assets/settings/license.png)

The color of the 🛡️ icon indicates the license status. You will also see this on hover:
- Gray: No License (Free user)
- Green: License Valid
- Orange: License Active but will expire in the next 30 days
- Red: License invalid (may have been tampered with or has expired)

When you click on the License icon, you will see the full license details:
![License Details](../assets/licensing/licenseinformation.png)

With [RBAC](../settings/rbac.html) enabled, only a System Admin sees who the license belongs to: the name, email, organization and license number. Everyone else sees whether the license is valid and when it expires.

This includes the details of the person who ordered the license as well as the organization.

{: .important}
This information cannot be changed. If you try to manually adjust this, Lighthouse will mark the license as invalid.

# Loading a License
You can load a license if you have no license yet:

![No License](../assets/licensing/no_license.png)

1. Click on the license icon and then *Add License*
2. This will bring up a file dialog - select the *license.json* file that was sent to you

After this, you will see the license information. Ideally the icon turns green and your license was successfully loaded.

It could also be that the license is not valid or invalid.

# Updating a License
If you have an existing license and receive an updated license file (for example, after extending your license period), you can update it:

1. Click on the license icon
2. Select *Update License*
3. Choose the new *license.json* file that was sent to you

The new license information will replace the existing one, and your premium features will be updated accordingly.

# Clearing a License
If you need to remove a license from your Lighthouse instance:

1. Click on the license icon
2. Select *Clear License*
3. Confirm the action

After clearing the license, your instance will revert to the free version with its constraints. You can load a new license at any time using the *Add License* option.

# Renewing a License
When your license is about to expire or has expired, you can purchase a license extension directly:

1. Click on the license icon
2. Select *Renew License*
3. You will be redirected to the https://letpeople.work website where you can purchase a license extension

After completing the purchase, you will receive a new license file via email that you can load using the *Update License* option.

# Invalid Licenses
If you try to load a file that was not an official license, or an official license that was manually modified, Lighthouse will detect this and display the information:

![Invalid License](../assets/licensing/invalid_license.png)

Simply upload the correct license file again and it will load correctly.

{: .note}
I know someone smart will try to outsmart us. So just for your information, the same check is done with already loaded licenses. So no, you cannot go tamper with the database and artificially prolong the duration. Also that would be against our terms and conditions - we much rather prefer if you'd be reaching out to see how you can contribute and we could find a way to make a license more affordable for you if that is a problem

# Expired Licenses
Valid licenses can expire. After the expiration date, the premium features will not be available anymore and the constraints of the free version will take effect.
If you are nearing the expiration, Lighthouse will show a warning indication in orange:

![About to Expire License](../assets/licensing/licensed_abouttoexpire.png)

After the expiration, it will change to red:  
![Expired License](../assets/licensing/valid_expired.png)