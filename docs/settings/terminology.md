---
title: Structure & terms
layout: home
parent: Organization
grand_parent: Settings
nav_order: 1
---

# Structure & terms
Found on **Settings → Organization → Structure & terms**. Only System Administrators open it.

The tab holds two things: the **levels** of your organization, and **your own words** for Cycle Time, Delivery and the rest. Which item types of a connection count at each level is set on [Connection mapping](connectionmapping.html).

{: .note}
This documentation writes the words Lighthouse seeds: Team, Portfolio, Work Item, Feature and Delivery. Each one reads in your own word wherever you renamed it, on this tab.

![Structure & terms](../assets/settings/structureandterms.png)

## Levels
Lighthouse works on as many levels as your organization needs. Teams work on Work Items, on the lowest level. Each level above groups the items of the level directly below it: Work Items roll up into Features, and Features belong to Portfolios. A level above the Portfolios can group Features in its own items, for example a *Strategy* level with *Initiatives*.

The **Levels** box shows one row per level with its number, its **Name** (Team · Teams, Portfolio · Portfolios) and its **Item name** (Work Item · Work Items, Feature · Features). The top level is the first row and the Teams level is the last row. A line above the table says how many levels your organization has.

![The Levels box with three levels](../assets/settings/structure_levels_three.png)

The **Mapped** column marks a level that no connection has item types for as *not set up yet*, with **Set up in Connection mapping**. If Lighthouse cannot check, it says *Could not read*.

### Rename a level
A System Administrator with a [Premium license](../licensing/licensing.html#licensed-features) renames a level with **Edit** on its row. The dialog asks for four words:

- Name (singular)
- Name (plural)
- Item name (singular)
- Item name (plural)

A short tip sits under the two singular fields. *Name* is what you call one of these in your organization, for example a Portfolio or a Strategy. *Item name* is what you call the main thing these hold. It is only a name: if you say *Feature* but track it as an Epic in your work tracking system, enter *Feature*.

Every field needs a name. When you save, every screen, chart and doc page of your instance reads the new words. Without a Premium license, *Edit* is disabled.

Renaming a level changes words only. No Team, Portfolio or number changes.

### Add a level
A System Administrator adds a level with the one button above the table, **+ Add a level above** followed by the unit word of the top level, for example *+ Add a level above Portfolios*.

1. Select the button. The dialog *New level above Portfolios* opens with four empty fields: name and item name, singular and plural.
2. Enter the four words of the new level.
3. Select **Add**.

A new level always goes on top. You cannot put a level between two levels. To get a level in between, add a level on top, [rename the levels](#rename-a-level) so that their words fit, and move the item types to the level where they belong on [Connection mapping](connectionmapping.html). The units then tick their types again. This is a one-time set-up.

The new level reads no item types yet. Add its types on [Connection mapping](connectionmapping.html), then create its units on the Overview. Adding a level is allowed even if none of your connections can fill it: ServiceNow fills the Team level only and Linear the first two levels, see [Only the levels a tracker can fill](connectionmapping.html#only-the-levels-a-tracker-can-fill). Then the create form of a unit on the new level tells you which connection to add.

The second level is free. The third level and every level above it need a [Premium license](../licensing/licensing.html#licensed-features). Without one, the button is disabled when your organization already has two levels, and its tooltip names Premium.

If a Premium license ends, the levels above the second level are frozen. The Levels box then says: *Without Premium, {the levels above level 2} are frozen: you can open and delete them, but they are not refreshed and cannot be changed. Renew Premium to use them again.* The box names the frozen levels in your own words. A level is frozen by its place in the structure, not by its name or number, so this holds for any number of levels. The Teams level and the level right above it stay free.

### Remove a level
Only the top level can be removed, and only while it holds no units. **Remove** shows on the top row only. While the level holds units, *Remove* is disabled and its tooltip says how many to delete. The Teams level cannot be removed.

### Work with Teams only
If you only work with Teams, remove the levels above them, one by one from the top:

1. Delete all units of the top level first, for example all Portfolios.
2. Select **Remove** on the top row and confirm. When the level right above the Teams goes, the dialog asks *Remove the Portfolio level? Lighthouse then shows Teams only.* For a higher level it names the level that becomes the top one, for example *Remove the Program level? The Portfolio level and the levels below it stay.*

When only the Teams level is left, the box reads *Your organization has one level.* At one level, Portfolios, Features and Deliveries are not shown anywhere in Lighthouse, and a Portfolio cannot be created.

To go back, select **+ Add a level above Teams** and name the level again.

{: .note}
If a change to the levels is saved at the same moment as another one, Lighthouse reads the levels again. If a save fails, the box says *Could not save. Try again.*, or the reason the server gave, such as the Premium license.

![Rename a level](../assets/settings/structure_rename_level.png)

## Configuration issues
The **Configuration issues** box lists what in your set-up you may want to check. It shows only while there is something to show, and only to System Administrators. It goes away by itself when every line is fixed. It holds three kinds of line:

| Line | What to do |
|------|------------|
| *{Unit} reads no Work Item types and is not refreshed until one is ticked.* | Select **Open settings** and tick at least one type. The line goes away by itself. |
| *On {connection}, {type} is a Work Item type and a Feature type. Teams and Portfolios read it as before. Lighthouse is not meant to be used this way: it often means a type is missing in your tracker.* | Fix the mapping on [Connection mapping](connectionmapping.html), or select **Dismiss** if it is as intended. |
| *{item} now belongs to {Portfolio} only. {Other Portfolio} read it too and no longer lists it (the Portfolio with the lower number keeps it).* | Nothing to do if this is correct. Otherwise narrow the query of one of the two units. If the item left a Delivery of the other unit, the line names that Delivery. |

A dismissal is kept for that connection and type. If the dismissal cannot be saved, the line says *Could not save. Try again.* If the box cannot load, it says *Could not load the upgrade notes.* with **Try again**.

## Terminology
Lighthouse allows you to customize the terminology used throughout the application to better align with your organization's language and workflow conventions. This helps eliminate confusion by ensuring consistent terminology that matches how your organization refers to work and concepts.

![Terminology Configuration](../assets/settings/terminologyConfiguration.png)

The structure words, Team, Teams, Portfolio, Portfolios, Work Item, Work Items, Feature and Features, are no longer in this list. They belong to the levels: [rename a level](#rename-a-level) to change them.

### Configurable Terms
The list holds the following terms:

| Term Category | Default Value | Description | Example Alternatives |
|---------------|---------------|-------------|---------------------|
| **Cycle Time** | Cycle Time | Time from when work starts until completion | Lead Time, Flow Time, Delivery Time |
| **Throughput** | Throughput | Number of items completed in a given time period | Velocity, Delivery Rate, Completion Rate |
| **Work In Progress** | Work In Progress | Items currently being worked on | WIP, In Progress, Active Work |
| **WIP** | WIP | Abbreviated form of Work In Progress | IP, Active, Current |
| **Work Item Age** | Work Item Age | How long an item has been in progress | Item Age, Story Age, Task Age |
| **Tag** | Tag | Labels or categories applied to work items | Label, Category, Type, Keyword |
| **Work Tracking System** | Work Tracking System | The external system that stores your work items | Issue Tracker, Project Management Tool, ALM Tool |
| **Work Tracking Systems** | Work Tracking Systems | Plural form of work tracking system | Issue Trackers, Project Management Tools, ALM Tools |
| **Blocked** | Blocked | Items that cannot progress due to impediments | Impediment, Stuck, On Hold, Waiting |
| **Service Level Expectation** | Service Level Expectation | Expected time for work completion | SLE, Target Time, Goal, Commitment |
| **SLE** | SLE | Abbreviated form of Service Level Expectation | Target, Goal, Expectation |
| **Delivery** | Delivery | A point in time by which a defined list of features should be done | Milestone, Checkpoint, Release |
| **Deliveries** | Deliveries | Plural form of delivery | Milestones, Checkpoints, Releases |
| **Refinement** | Refinement | The stage where Work Items are clarified and prepared before work on them starts | Grooming, Preparation |
| **Refinements** | Refinements | Plural form of refinement | Groomings, Preparations |

### How to Configure
1. Navigate to *Settings* → *Organization* → *Structure & terms*
2. Locate the *Terminology Configuration* section
3. For each term you want to customize:
   - View the current default value and description
   - Enter your preferred terminology in the input field
   - Leave blank to use the default value
4. Click *Save* to apply your changes

### Benefits of Customization
- **Consistency**: Eliminates confusion from mixed terminology throughout the application
- **Familiarity**: Use terms that your team already knows and understands
- **Alignment**: Match existing organizational vocabulary and processes
- **Adoption**: Reduce the learning curve for new users by using familiar language
- **Communication**: Improve clarity when discussing metrics and workflows with stakeholders

### Best Practices
{: .recommendation}
- **Team Alignment**: Involve your team in deciding on terminology to ensure everyone understands and agrees with the chosen terms
- **Organizational Standards**: Align with existing terminology used in your organization's other tools and processes
- **Documentation**: Update any team documentation or training materials to reflect the customized terminology
- **Consistency**: Use the same terms consistently across all teams and portfolios in your Lighthouse instance

{: .note}
Changes to terminology are applied immediately throughout the entire application interface. All existing data and configurations remain unchanged - only the display labels are updated.
