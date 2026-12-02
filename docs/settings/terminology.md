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
Lighthouse works on two levels. Teams work on Work Items. Work Items roll up into Features, and Features belong to Portfolios.

The **Levels** box shows one row per level with its number, its **unit** words (Team · Teams, Portfolio · Portfolios) and its **item** words (Work Item · Work Items, Feature · Features). A line above the table says how many levels your organization has.

### Rename a level
A System Administrator with a [Premium license](../licensing/licensing.html#licensed-features) renames a level with **Edit** on its row. The dialog asks for four words:

- Unit (singular)
- Unit (plural)
- Item (singular)
- Item (plural)

Every field needs a name. When you save, every screen, chart and doc page of your instance reads the new words. Without a Premium license, *Edit* is disabled.

Renaming a level changes words only. No Team, Portfolio or number changes.

### Work with Teams only
If you only work with Teams, remove the empty level 2:

1. Delete all Portfolios first. While level 2 holds Portfolios, *Remove* is disabled and its tooltip says how many to delete.
2. Select **Remove** on level 2 and confirm *Remove the Portfolio level? Lighthouse then shows Teams only.*

The box then reads *Your organization has one level.* At one level, Portfolios, Features and Deliveries are not shown anywhere in Lighthouse, and a Portfolio cannot be created.

To go back, select **+ Add a level above Teams**. The new level has the seeded words (Portfolio, Portfolios, Feature, Features), not the words it had before.

{: .note}
If a change to the levels is saved at the same moment as another one, Lighthouse reads the levels again. If a save fails, the box says *Could not save. Try again.*

![Rename a level](../assets/settings/structure_rename_level.png)

## After the upgrade
When Lighthouse upgraded to levels, it picked each Team's and Portfolio's item types from what they read before. The **After the upgrade** box lists what it found and you may want to check. It shows only while there is something to show, and only to System Administrators. It holds two kinds of line:

| Line | What to do |
|------|------------|
| *{Unit} reads no Work Item types and is not refreshed until one is ticked.* | Select **Open settings** and tick at least one type. The line goes away by itself. |
| *On {connection}, {type} is a Work Item type and a Feature type. Teams and Portfolios read it as before.* | A type on both levels often means a type is missing in your tracker. Fix the mapping on [Connection mapping](connectionmapping.html), or select **Dismiss** if it is as intended. |

A dismissal is kept for that connection and type. If the dismissal cannot be saved, the line says *Could not save. Try again.*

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
