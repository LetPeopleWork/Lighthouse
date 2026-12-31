"""Shows what the pages say about items above and below each other, in an organization with four levels.

Usage: items-below-show <topic>
  counts         an item of a Strategy with children on the level directly below; then a child two levels below is added,
                 then one that no unit holds: Overall, every unit row and the list that opens from it
  nothing-below  an item whose only children skip a level or are in no unit, one without children, and items right above
                 the Teams with their Work Items
  parents        the Parent column in every list that has one: a parent a unit holds, one no unit holds, one whose child
                 has another kind of link or none, and no parent
  not-held       items that are only named as a parent, looked for in every list, search and list of details
  held-later     an item first only named as a parent, then held by a Program, opened, and then blocked
  reader         a reader who may not open one of the units below, beside one who may open everything

It builds the checked-out version, runs it the way a release runs, on its own port with its own database, and removes
everything but the pictures at the end. It prints what was prepared and what the pages show, and judges nothing.
"""
import csv
import datetime
import io
import json
import os
import shutil
import subprocess
import sys
import time

import throwaway_lighthouse as tl
from report_requests import gql, path_of, say, unit
from throwaway_lighthouse import PEOPLE, a_first_key, ask, create_key, must

REPO = sys.argv[1]
TOPIC = sys.argv[2] if len(sys.argv) > 2 else ""
tl.configure(REPO, 5294, "items-below-show")

COLUMNS = ("ID", "Name", "State", "Type", "Started Date", "Closed Date", "Created Date", "Parent Reference Id", "Tags", "Url")
WAITING, ONGOING, DONE = "To Do", "In Progress", "Done"
TRACKER = "https://tracker.example.com"
TYPES = {"Teams": "User Story", "Portfolios": "Epic", "Programs": "Change", "Strategies": "Goal"}
ATLAS, BOREALIS = "Atlas", "Borealis"
CHECKOUT, BILLING = "Checkout", "Billing"
GROWTH, RETENTION = "Growth", "Retention"
NORTHSTAR = "Northstar"
UNITS = {"Teams": (ATLAS, BOREALIS), "Portfolios": (CHECKOUT, BILLING), "Programs": (GROWTH, RETENTION), "Strategies": (NORTHSTAR,)}
PICTURES = f"{REPO}/Scripts/examine/bin/pictures/items-below-show/{TOPIC}"


def day(ago):
    return (datetime.date.today() - datetime.timedelta(days=ago)).isoformat()


def item(reference, name, parent="", state=ONGOING, link=None, tags="", closed=2):
    """One row of a unit's file. Its link ends with its own reference unless another link is given."""
    return {"ID": reference, "Name": name, "State": state, "Started Date": "" if state == WAITING else day(closed + 5),
            "Closed Date": day(closed) if state == DONE else "", "Created Date": day(60), "Parent Reference Id": parent,
            "Tags": tags, "Url": f"{TRACKER}/browse/{reference}" if link is None else link}


def history(first, count, parent):
    """Finished Work Items spread over the last weeks, so that the Team can be forecast."""
    return [item(f"ST-{first + at}", f"Finished work {first + at}", parent, DONE, closed=1 + 2 * at) for at in range(count)]


def not_prepared(what):
    return SystemExit(f"preparing the instance failed: {what}. "
                      "The pages would not show the case the topic is about. "
                      "Run the topic again; if it fails the same way, start Lighthouse from this checkout and look at its log.")


class Organization:
    """Four levels with their units, each unit reading a file of its own that a topic can change."""

    def __init__(self, app, files):
        self.app, self.files, self.keys, self.shown = app, {}, {"": None}, 1
        self.key = None
        app.start(sign_in=False)
        tl.import_licence()
        for one, several, thing, things in (("Program", "Programs", "Change", "Changes"), ("Strategy", "Strategies", "Goal", "Goals")):
            must(ask(None, "/api/latest/levels", "POST", {"unitSingular": one, "unitPlural": several, "itemSingular": thing,
                                                          "itemPlural": things}), f"adding the level {several}")
        self.levels = {held["unitPlural"]: held["level"] for held in must(ask(None, "/api/latest/levels"), "reading the levels")}
        if set(self.levels) != set(TYPES):
            raise not_prepared(f"the levels are {self.levels}")
        self.connection = self.connect()
        self.where = {name: (self.levels[level], self.create(level, name, files.get(name, [])))
                      for level, names in UNITS.items() for name in names}
        self.refresh()

    def connect(self):
        options = {"Delimiter": ",", "Date Time Format": "yyyy-MM-dd", "Tag Separator": "|", "ID Column": "ID", "Name Column": "Name",
                   "State Column": "State", "Type Column": "Type", "Started Date Column": "Started Date",
                   "Closed Date Column": "Closed Date", "Created Date Column": "Created Date",
                   "Parent Reference Id Column": "Parent Reference Id", "Tags Column": "Tags", "Url Column": "Url",
                   "Current State Since Column": "", "Synthesize State Journey For Demo": "False",
                   "Owning Team Column": "Owning Team", "Estimated Size Column": "Estimated Size", "Depends On Column": ""}
        made = must(ask(None, "/api/latest/worktrackingsystemconnections", "POST", {
            "id": 0, "name": "Files", "workTrackingSystem": "Csv", "authenticationMethodKey": "none", "additionalFieldDefinitions": [],
            "options": [{"key": key, "value": value, "isSecret": False, "isOptional": True} for key, value in options.items()]}),
            "creating the connection")
        for several, kind in TYPES.items():
            address = f"/api/latest/connection-mappings/{made['id']}"
            mapping = must(ask(None, address), "reading the mapped types")
            answer = ask(None, f"{address}/levels/{self.levels[several]}/types", "POST", {"type": kind, "version": mapping["version"]})
            # The two lowest levels come with their types.
            if several in ("Programs", "Strategies"):
                must(answer, f"mapping the type {kind}")
        return made["id"]

    def text(self, level, rows):
        lines = io.StringIO()
        writer = csv.DictWriter(lines, COLUMNS, lineterminator="\n")
        writer.writeheader()
        writer.writerows({**row, "Type": TYPES[level]} for row in rows)
        return lines.getvalue().rstrip("\n")

    def create(self, level, name, rows):
        self.files[name] = list(rows)
        body = {"id": 0, "name": name, "dataRetrievalValue": self.text(level, rows), "workItemTypes": [TYPES[level]],
                "toDoStates": [WAITING], "doingStates": [ONGOING], "doneStates": [DONE],
                "workTrackingSystemConnectionId": self.connection, "serviceLevelExpectationProbability": 80,
                "serviceLevelExpectationRange": 25, "systemWIPLimit": 0, "stalenessThresholdDays": 0,
                "blockedStalenessThresholdDays": 0, "doneItemsCutoffDays": 365}
        if level == "Teams":
            body.update(throughputHistory=30, featureWIP=2, useFixedDatesForThroughput=False)
        else:
            body.update(usePercentileToCalculateDefaultAmountOfWorkItems=False, defaultWorkItemPercentile=85,
                        percentileHistoryInDays=90, defaultAmountOfWorkItemsPerFeature=10, infersDefaultFeatureSize=False)
        return must(ask(None, f"/api/latest/levels/{self.levels[level]}/units", "POST", body), f"creating {name}")["id"]

    def level_of(self, name):
        return next(level for level, names in UNITS.items() if name in names)

    def change(self, name, **settings):
        level, number = self.where[name]
        address = f"/api/latest/levels/{level}/units/{number}"
        held = must(ask(self.key, f"{address}/settings"), f"reading the settings of {name}")
        must(ask(self.key, address, "PUT", {**held, **settings}), f"changing {name}")

    def put(self, name, *rows):
        """Adds the items to the unit's file, each in place of one with the same reference."""
        new = {row["ID"] for row in rows}
        self.files[name] = [row for row in self.files[name] if row["ID"] not in new] + list(rows)
        self.change(name, dataRetrievalValue=self.text(self.level_of(name), self.files[name]))

    def take(self, name, reference):
        if all(row["ID"] != reference for row in self.files[name]):
            raise not_prepared(f"{name} does not hold {reference}")
        self.files[name] = [row for row in self.files[name] if row["ID"] != reference]
        self.change(name, dataRetrievalValue=self.text(self.level_of(name), self.files[name]))

    def refresh(self):
        """Refreshes every unit of every level, the Teams first, and waits until nothing is left to do."""
        def times():
            return dict(((level, number), at) for level, number, at in self.app.sql('SELECT "LevelId", "Id", "UpdateTime" FROM "Units"'))

        self.quiet()
        before = times()
        must(ask(self.key, "/api/latest/levels/refresh", "POST"), "refreshing every unit")
        for _ in range(240):
            now = times()
            if all(now[where] != before[where] for where in self.where.values()):
                self.quiet()
                self.check()
                return
            time.sleep(0.5)
        late = [name for name, where in self.where.items() if now[where] == before[where]]
        raise not_prepared(f"not refreshed within two minutes: {', '.join(late)}")

    def quiet(self):
        idle = 0
        for _ in range(480):
            idle = 0 if must(ask(self.key, "/api/latest/update/status"), "reading the updates")["hasActiveUpdates"] else idle + 1
            if idle == 6:
                return
            time.sleep(0.25)
        raise not_prepared("the updates did not end within two minutes")

    def check(self):
        """Every item of every file has arrived with the unit that holds it."""
        for name, (level, number) in self.where.items():
            wanted = {row["ID"] for row in self.files[name]}
            if self.levels["Teams"] == level:
                held = {row[0] for row in self.app.sql('SELECT "ReferenceId" FROM "WorkItems" WHERE "TeamId"=?', (number,))}
            else:
                listed = must(ask(self.key, f"/api/latest/levels/{level}/units/{number}/items"), f"reading the items of {name}")
                held = {row["referenceId"] for row in listed["features"]}
            if held != wanted:
                raise not_prepared(f"{name} should hold {sorted(wanted)} and holds {sorted(held)}")

    def place(self, name):
        return {"unit": name, "isLeaf": self.level_of(name) == "Teams"}

    def every_place(self):
        return [self.place(name) for name in self.where]

    def describe(self):
        say("What was prepared: four levels, each unit with a file of its own that Lighthouse reads as its tracker. From the "
            "top, every unit with its items and the parent each item names. Links are made up and lead nowhere.")
        for level in reversed(TYPES):
            for name in UNITS[level]:
                self.describe_unit(name)

    def describe_unit(self, name):
        level = self.level_of(name)
        say(f"  {level}, {name}:{'' if self.files[name] else ' no item'}")
        finished = [row for row in self.files[name] if row["Name"].startswith("Finished work")]
        for row in self.files[name]:
            if row not in finished:
                say(f"    {row['ID']} \"{row['Name']}\", {row['State']}, names {row['Parent Reference Id'] or 'no item'} as its parent, "
                    f"link {row['Url'] or '(none)'}{', tag ' + row['Tags'] if row['Tags'] else ''}")
        for parent in sorted({row["Parent Reference Id"] for row in finished}):
            say(f"    and {sum(row['Parent Reference Id'] == parent for row in finished)} finished ones that name {parent}")

    def browse(self, *steps, people=None):
        """Goes through the steps in one browser. A step that finds nothing where there must be something ends the topic."""
        stopped = tl.in_a_browser("items-below-screen.mjs", None, "steps", steps=steps, people=people or {}, pictures=PICTURES,
                                  firstPicture=self.shown,
                                  env={"EXAMINE_PAGES": page_objects(self.app), "NODE_PATH": f"{REPO}/Lighthouse.EndToEndTests/node_modules"})
        if stopped:
            raise SystemExit("THE TOPIC WAS NOT FINISHED: a step in the browser could not be done; see the lines above. "
                             "What is printed is not everything the topic shows, so do not judge by it. "
                             "Run the topic again; if it stops at the same step, the page no longer matches its page object.")
        self.shown = len(os.listdir(PICTURES)) + 1


def page_objects(app):
    """The page objects of the E2E tests, compiled once into the throwaway folder."""
    folder = f"{app.folder}/page-objects"
    if not os.path.exists(folder):
        compiled = subprocess.run(["node_modules/.bin/tsc", "--outDir", folder, "--sourceMap", "false"],
                                  cwd=f"{REPO}/Lighthouse.EndToEndTests", capture_output=True, text=True)
        if compiled.returncode:
            raise SystemExit("compiling the page objects failed, and without them no page can be read. Fix the error below in "
                             f"Lighthouse.EndToEndTests and run the topic again: {compiled.stdout[-1500:]} {compiled.stderr[-500:]}")
    return folder


def text(line):
    return ["say", {"text": line}]


def heading(line):
    return text(f"\n######## {line}")


def usual_files():
    """A Goal with three Changes on the level directly below, two of them ongoing, and the work under each."""
    return {
        NORTHSTAR: [item("G-1", "Enter the market")],
        GROWTH: [item("C-1", "Sell online", "G-1"), item("C-2", "Sell abroad", "G-1")],
        RETENTION: [item("C-3", "Keep customers", "G-1", DONE)],
        CHECKOUT: [item("E-1", "Pay by card", "C-1"), item("E-2", "Pay in any currency", "C-2")],
        BILLING: [item("E-3", "Send reminders", "C-3", DONE)],
        ATLAS: [*history(1, 12, "E-1"), item("ST-51", "Card form", "E-1"), item("ST-52", "Card errors", "E-1", WAITING),
                item("ST-53", "Exchange rates", "E-2")],
        BOREALIS: history(101, 12, "E-3"),
    }


def leave_without_a_unit(at, reference, holder, named_by, namer, name, parent):
    """An item can only be known without a unit after a unit held it: the unit's file loses it, while an item still names it."""
    at.put(holder, item(reference, name, parent))
    at.put(namer, item(named_by, "Its parent is in no unit", reference))
    at.refresh()
    at.take(holder, reference)
    at.refresh()


# ---------------------------------------------------------------------------------------------------------------- counts

def topic_counts(app):
    at = Organization(app, usual_files())
    at.describe()

    def look(title):
        at.browse(heading(title), text("  The list of Northstar:"), ["read the list", at.place(NORTHSTAR)],
                  text("  The list that opens from the progress of G-1:"), ["open the details", {**at.place(NORTHSTAR), "item": "G-1"}])

    look("1. G-1 has three children, all on the level directly below: C-1 and C-2 in Growth, C-3 (done) in Retention")
    at.put(BILLING, item("E-4", "Straight to the Goal", "G-1"))
    at.put(BOREALIS, item("ST-151", "Work under E-4", "E-4"), item("ST-152", "More work under E-4", "E-4", WAITING))
    at.refresh()
    look("2. Added: E-4 of Billing, two levels below, names G-1 as its parent, and Borealis works on E-4")
    leave_without_a_unit(at, "C-9", GROWTH, "E-5", BILLING, "In no unit any more", "G-1")
    at.put(BOREALIS, item("ST-153", "Work under E-5", "E-5"))
    at.refresh()
    look("3. Added: C-9, which names G-1 as its parent. Growth held it once; it is no longer in the file of any unit. "
         "E-5 of Billing still names C-9 as its parent, and Borealis works on E-5")
    at.put(ATLAS, item("ST-54", "Work named straight under the Goal", "G-1"))
    at.refresh()
    look("4. Added: the Work Item ST-54 of Atlas, three levels below, names G-1 as its parent")
    at.browse(heading("5. The lists of the units on the way down, as they are now"),
              *[step for name in (GROWTH, RETENTION, CHECKOUT, BILLING) for step in (text(f"  {name}:"), ["read the list", at.place(name)])])


# --------------------------------------------------------------------------------------------------------- nothing-below

def topic_nothing_below(app):
    files = usual_files()
    files[NORTHSTAR] += [item("G-2", "Only named from further down"), item("G-3", "Named by nobody")]
    files[BILLING] += [item("E-6", "Skips the Programs", "G-2")]
    files[CHECKOUT] += [item("E-7", "Named by nobody", "C-2")]
    files[BOREALIS] += [item("ST-161", "Work under E-6", "E-6"), item("ST-162", "Work named straight under the Goal", "G-2")]
    at = Organization(app, files)
    leave_without_a_unit(at, "C-8", GROWTH, "E-8", BILLING, "In no unit any more", "G-2")
    at.describe()
    say("  In no unit: C-8 \"In no unit any more\". Growth held it once and it named G-2 as its parent; no file has it any more. "
        "E-8 of Billing still names C-8 as its parent.")
    north, checkout = at.place(NORTHSTAR), at.place(CHECKOUT)
    at.browse(
        heading("1. The list of Northstar. G-2 is named as parent by E-6 (two levels below), C-8 (in no unit) and the Work Item "
                "ST-162; G-3 by nobody"), ["read the list", north],
        *[step for goal in ("G-2", "G-3", "G-1") for step in (text(f"  The list that opens from the progress of {goal}:"),
                                                              ["open the details", {**north, "item": goal}])],
        heading("2. The list of Checkout, right above the Teams. E-1 and E-2 have Work Items, E-7 has none"), ["read the list", checkout],
        *[step for epic in ("E-1", "E-2", "E-7") for step in (text(f"  The list that opens from the progress of {epic}:"),
                                                              ["open the details", {**checkout, "item": epic}])],
        heading("3. The same items on the page of the Team Atlas"), ["read the list", at.place(ATLAS)],
        text("  The list that opens from the progress of E-1 there:"), ["open the details", {**at.place(ATLAS), "item": "E-1"}])


# --------------------------------------------------------------------------------------------------------------- parents

def the_kinds_of_parent(first, prefix, held, unknown, plural):
    """One item per kind of parent, for one unit."""
    def name(at):
        return f"{prefix}-{first + at}"

    return [
        item(name(0), f"Parent among the {plural}", held),
        item(name(1), "Parent in no unit", f"{unknown}-90"),
        item(name(2), "Parent in no unit, link ends otherwise", f"{unknown}-91", link=f"{TRACKER}/items/open?number=7{first}"),
        item(name(3), "Parent in no unit, no link", f"{unknown}-92", link=""),
        item(name(4), "Names no parent"),
    ]


def topic_parents(app):
    files = usual_files()
    files[NORTHSTAR] += the_kinds_of_parent(11, "G", "", "AMB", "")[1:]
    files[GROWTH] += the_kinds_of_parent(21, "C", "G-1", "G", "Goals")
    files[CHECKOUT] += the_kinds_of_parent(31, "E", "C-1", "C", "Changes")
    files[ATLAS] += the_kinds_of_parent(61, "ST", "E-1", "E", "Epics")
    # Numbers as references, with the address of an item built the way Azure DevOps builds it.
    files[ATLAS] += [item("4711", "Number as reference", "4700", link="https://boards.example.com/Shop/_workitems/edit/4711")]
    files[ATLAS] += [item(f"ST-{70 + at}", f"Work under E-{31 + at}", f"E-{31 + at}", WAITING) for at in range(5)]
    at = Organization(app, files)
    at.change(ATLAS, refinement={"states": [{"state": WAITING}, {"state": ONGOING}]})
    at.refresh()
    at.describe()
    say("  No unit holds G-90 to G-92, C-90 to C-92, E-90 to E-92, 4700 or anything that starts with AMB.")

    reports = {}
    for name in (ATLAS, GROWTH):
        body = gql(None, "CreateReport", unit=unit(*at.where[name]), report={
            "templateKey": "metrics", "name": "Items and parents", "shownMetricKeys": [], "metrics": {"daysBack": 30, "sections": [
                {"chart": "work-item-aging", "title": "Under way", "list": {"columns": ["id", "name", "parent"], "orderBy": "id",
                                                                           "descending": False}}]}})["body"]
        made = (json.loads(body).get("data") or {}).get("createReport") or {}
        if not made.get("report"):
            raise not_prepared(f"creating a report: {body}")
        reports[name] = path_of(*at.where[name], made["report"]["id"])

    at.browse(
        heading("1. The list of items of a unit on each level"),
        *[step for name in (NORTHSTAR, GROWTH, CHECKOUT, ATLAS)
          for step in (text(f"  {name}{', the Features its Team works on' if name == ATLAS else ''}:"), ["read the list", at.place(name)])],
        heading("2. The dialog that lists the children of an item, with its column Parent switched on under Manage columns"),
        *[step for name, one in ((NORTHSTAR, "G-1"), (GROWTH, "C-1"), (CHECKOUT, "E-1"))
          for step in (text(f"  {one} of {name}:"), ["open the details", {**at.place(name), "item": one, "column": "Parent"}])],
        heading("3. The dialog behind a tile of the Metrics tab, 'View Data' of Work In Progress, with Parent switched on"),
        *[step for name in (NORTHSTAR, GROWTH, CHECKOUT, ATLAS)
          for step in (text(f"  {name}:"), ["open View Data", {**at.place(name), "widget": "WorkInProgressOverview",
                                                               "category": "FlowOverview", "column": "Parent"}])],
        heading("4. The Refinement tab of the Team Atlas"), ["read the refinement list", at.place(ATLAS)],
        heading("5. The list of items in a metrics report"),
        *[step for name, path in reports.items()
          for step in (text(f"  {name}:"), ["read the report", {"path": path, "section": "Under way"}])])


# -------------------------------------------------------------------------------------------------------------- not-held

def topic_not_held(app):
    files = usual_files()
    files[CHECKOUT] += [item("E-9", "Child of an item nobody holds", "C-70")]
    files[ATLAS] += [item("ST-81", "Work under E-9", "E-9")]
    at = Organization(app, files)
    leave_without_a_unit(at, "C-9", GROWTH, "E-5", BILLING, "In no unit any more", "G-1")
    at.describe()
    say("  In no unit: C-70, which E-9 names as its parent and no file ever had; and C-9 \"In no unit any more\", which Growth "
        "held once, which E-5 names as its parent and which named G-1 as its own.")
    missing = ["C-70", "C-9"]
    at.browse(
        heading("1. The searches. The list of a unit can also find a child by the parent it names; the lines say which rows are "
                "left. For comparison C-2, which Growth holds, is looked for too"),
        ["look for", {"items": [*missing, "C-2"], "units": at.every_place()}],
        heading("2. The children in their own lists"),
        text("  E-9 in the list of Checkout:"), ["read the list", {**at.place(CHECKOUT), "items": ["E-9"]}],
        text("  E-5 in the list of Billing:"), ["read the list", {**at.place(BILLING), "items": ["E-5"]}],
        heading("3. The whole list of Growth, the Program that held C-9"), ["read the list", at.place(GROWTH)],
        heading("4. The list that opens from G-1, which C-9 named as its parent"),
        ["open the details", {**at.place(NORTHSTAR), "item": "G-1"}],
        heading("5. 'View Data' of Work In Progress on the Metrics tab of Growth"),
        ["open View Data", {**at.place(GROWTH), "widget": "WorkInProgressOverview", "category": "FlowOverview"}])


# ------------------------------------------------------------------------------------------------------------ held-later

def topic_held_later(app):
    files = usual_files()
    files[CHECKOUT] += [item("E-9", "Child that was there first", "C-50")]
    files[ATLAS] += [item("ST-81", "Work under E-9", "E-9")]
    at = Organization(app, files)
    at.change(GROWTH, blockedRuleSetJson=json.dumps(
        {"version": 1, "mode": "or", "conditions": [{"fieldKey": "feature.tags", "operator": "contains", "value": "Blocked"}]}))
    at.refresh()
    at.describe()
    say("  C-50 is in no file yet. E-9 of Checkout names it as its parent. The settings of Growth say that an item with the tag "
        "Blocked is blocked.")
    growth, child = at.place(GROWTH), {**at.place(CHECKOUT), "items": ["E-9"]}

    def look(title):
        at.browse(heading(title), text("  C-50 in the list of Growth:"), ["read the list", {**growth, "items": ["C-50"]}],
                  text("  Its child E-9 in the list of Checkout:"), ["read the list", child],
                  text("  The list that opens from C-50:"), ["open the details", {**growth, "item": "C-50"}],
                  text("  What is blocked in Growth, on its Metrics tab, first the tile, then its 'View Data':"), ["read the blocked items", growth])

    look("1. C-50 is only named as a parent")
    arrived = {"name": "Arrived later", "parent": "G-1"}
    at.put(GROWTH, item("C-50", **arrived))
    at.refresh()
    look("2. C-50 \"Arrived later\" is now in the file of Growth, and every unit was refreshed")
    at.put(GROWTH, item("C-50", **arrived, tags="Blocked"))
    at.refresh()
    look("3. C-50 now has the tag Blocked, and every unit was refreshed")


# ---------------------------------------------------------------------------------------------------------------- reader

def topic_reader(app):
    at = Organization(app, usual_files())
    at.describe()
    app.stop()
    firsts = {}
    for person, subject in PEOPLE.items():
        app.store("UserProfiles", {"Subject": subject, "SubjectClaimType": "sub", "DisplayName": person})
        firsts[person], row = a_first_key(person, subject)
        app.store("ApiKeys", row)
    sam = app.sql('SELECT "Id" FROM "UserProfiles" WHERE "DisplayName"=?', ("Sam",))[0][0]
    app.start(sign_in=True)
    people = {person: create_key(first, f"{person}'s key") for person, first in firsts.items()}
    for name in (NORTHSTAR, GROWTH):
        must(ask(people["Alex"], f"/api/latest/authorization/portfolios/{at.where[name][1]}/members/{sam}", "PUT", {"role": "Viewer"}),
             f"letting Sam read {name}")
    say("Sign-in is on now. Alex may open everything. Sam may open Northstar and Growth, and no other unit; so not Retention, "
        "which holds C-3.")
    north = at.place(NORTHSTAR)
    for person in PEOPLE:
        at.browse(heading(f"{person} looks at the list of Northstar"), ["read the list", {**north, "who": person}],
                  text("  The list that opens from the progress of G-1:"), ["open the details", {**north, "who": person, "item": "G-1"}],
                  people=people)


TOPICS = {"counts": topic_counts, "nothing-below": topic_nothing_below, "parents": topic_parents, "not-held": topic_not_held,
          "held-later": topic_held_later, "reader": topic_reader}

if TOPIC in TOPICS:
    if not os.path.exists(f"{REPO}/Lighthouse.EndToEndTests/node_modules/.bin/tsc"):
        raise SystemExit("The packages of the E2E tests are missing, and the pages are read with them. "
                         f"Run 'pnpm install' in {REPO}/Lighthouse.EndToEndTests first.")
    shutil.rmtree(PICTURES, ignore_errors=True)
tl.run_topic(TOPICS, TOPIC, __doc__)
