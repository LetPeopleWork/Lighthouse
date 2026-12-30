"""Works with metrics reports on a real, throwaway Lighthouse and prints what a person does, what the page then shows, what a
real PDF of the report says page by page and what is stored.

Usage: metrics-reports-show <topic>
  wizard  a metrics report created on a unit of each of three levels: Type, Start with the limits of the days, Sections with
          its picker, the search, the groups and their numbers; adding twice, moving and removing with the mouse and with
          the keyboard alone; the picker after terms were renamed; the two boxes about notes; the same step for Then & Now
  charts  the picker beside the large charts of the Metrics tab of the same unit, on each level; a report with every chart
          beside the tab for the same days; the header; the numbers after the unit's data changed; charts the level does
          not have, asked for over GraphQL
  slow    one section's answer held back and one failing, then Retry; other days chosen while the new answers are held back
  change  a report renamed, edited, noted on and deleted, each looked at after a reload; a reader who may only read; two
          people saving one report; a stored report with sections this version does not know
  free    without a Premium licence: a report of each type on one unit, the words of the wizard, a second one over GraphQL;
          and, with the licence, the wizard for several units
  pdf     the PDF of a metrics report made while the app is dark, portrait and with the browser's landscape option; its
          notes left out, with and without names; one PDF of several reports; a chart that fails, and Retry; the PDF
          after the unit's data changed
  before  Then & Now reports made by the version before this feature, opened, saved without a change and exported by this
          one: page, PDF, answer and row on both; and one that lacks a metric
  words   the items of every level renamed; on each level a Then & Now report, its page and PDF; on an upper level a metrics
          report with one chart twice, set apart by its measure: the choices, the section names, the headings and the PDF
  settings  the settings under each row of the step Sections, per chart; copies of a chart set differently; titles and renamed
          terms; what the report and its PDF draw, legends and points; a deleted Cycle Time and filter; a setting from a later
          version; settings a chart does not have, asked for over GraphQL
  lists     chart, list, both and neither; which charts offer a list and with which columns; the rows beside View Data on the
          Metrics tab; every order; First N, an empty list, a deleted field, a reader who may open less; the PDF
  starts    "Start from" on units of two levels, what each choice fills in and the report made from it
  several   metrics reports for several units, of one level and of several, and a unit that is refused
  before-settings  a metrics report made by the version before sections could be set, opened and saved by this one (page only)

It builds the checked-out version, runs it the way a release runs, on its own port with its own database, and removes
everything at the end. It prints what was done and what came back, and judges nothing.
"""
import difflib
import json
import shutil
import sys
import time

import metrics_reports_half as half
import throwaway_lighthouse as tl
from report_requests import (api, day, gql, named, path_of, plain_units, reports_of, say, send_gql, send_rest, unit)
from metrics_reports_common import (about_the_pdf, create, heading, in_the_browser, metrics_report, prepared, print_path,
                                    raw_row, read_report, show_row, text, then_and_now, to_the_sections)
from throwaway_lighthouse import ask, must

REPO = sys.argv[1]
TOPIC = sys.argv[2] if len(sys.argv) > 2 else ""
tl.configure(REPO, 5298, "metrics-reports-show")
# The last commit that had no metrics report.
BEFORE = "3aef78f17^"


# ---------------------------------------------------------------------------------------------------------------- wizard

def topic_wizard(app):
    at = prepared(app)
    units = plain_units(at)
    first = units[0]
    scatter, completed, started = "Cycle Time Scatterplot", "Work Items Completed", "Work Items Started"
    in_the_browser(
        at, heading(f"1. Alex opens Create Report on {named(at, *first)}. The step Type:"),
        ["open the wizard", {"path": path_of(*first)}], ["read the types"], ["choose the type", {"title": "Metrics"}],
        ["read the types"], ["next"], text("  The step Start, nothing changed:"), ["read the dialog"],
        text("  Other days typed:"), *[["type the days", {"days": days}] for days in (0, 1, 3650, 3651, 45)],
        ["next"], text("  The step Sections, nothing changed:"), ["read the sections"],
        heading("2. The picker"), ["open the picker"], ["read the picker"],
        *[step for word in ("cycle", "WORK ITEMS", "size", "nothing like this")
          for step in (["search", {"text": word}], ["read the picker"])],
        ["search", {"text": ""}], ["add", {"names": [completed, scatter, started, completed]}],
        text("  The picker, still open:"), ["read the picker"], ["done"], ["read the sections"],
        heading("3. Moving and removing with the mouse"), ["click", {"button": f"Move {started} up"}],
        ["click", {"button": f"Move {scatter} down"}], ["click", {"button": f"Remove {scatter}"}], ["read the sections"],
        heading("4. With the keyboard alone: only the keys named below are pressed"),
        ["tab to", {"name": "Add sections"}], ["press the key on the button", {"key": "Enter"}],
        ["tab to", {"name": f"Add {scatter}"}], ["press the key on the button", {"key": "Enter"}],
        ["tab to", {"name": "Done"}], ["press the key on the button", {"key": "Enter"}], ["read the sections"],
        ["tab to", {"name": f"Move {scatter} up"}], ["press the key", {"key": "Enter"}], ["press the key", {"key": "Space"}],
        ["tab to", {"name": f"Move {started} down"}], ["press the key", {"key": "Enter"}],
        ["tab to", {"name": f"Remove {started}"}], ["press the key", {"key": "Enter"}],
        heading("5. The list is emptied"), ["click", {"button": f"Remove {scatter}"}],
        ["click", {"button": f"Remove {completed}"}], ["click", {"button": f"Remove {completed}"}], ["read the sections"],
        heading("6. The two boxes about notes, and saving a report that has one chart twice"), ["open the picker"],
        ["add", {"names": [started, completed, scatter, completed]}], ["done"],
        ["click a box", {"label": "Include notes in the PDF"}], ["read the sections"],
        ["click a box", {"label": "With author names"}], ["read the sections"], ["type the name", {"name": "Chosen order"}],
        ["press", {"button": "Create"}], ["read the head"], ["read the charts"], ["read the newest row"],
        text("  after the page was loaded again, and in its edit wizard:"), ["load the page again"], ["read the charts"],
        ["open Edit report"], ["read the sections"])

    for where in units[1:]:
        in_the_browser(at, heading(f"7. A report on {named(at, *where)}, over 7 days, its name not touched"),
                       *to_the_sections(where, 7), ["read the sections"], ["open the picker"], ["read the picker"],
                       ["add", {"names": ["Completed", "Scatterplot"]}], ["done"], ["read the sections"],
                       ["press", {"button": "Create"}], ["read the head"], ["read the charts"], ["read the newest row"])

    limits = [heading(f"8. Reports over 1 day and over 3650 days on {named(at, *first)}, created in the wizard")]
    for days in (1, 3650):
        limits += [*to_the_sections(first, days), ["open the picker"], ["add", {"names": [completed]}], ["done"],
                   ["press", {"button": "Create"}], ["read the head"]]
    in_the_browser(at, *limits)
    say("  Over GraphQL, with the same days and with those the wizard does not let through:")
    for days in (0, 1, 3650, 3651):
        send_gql("Alex", at.keys["Alex"], "CreateReport", unit=unit(*first), report=metrics_report(f"{days} days", ["throughput"], days))

    say("\n######## 9. Alex renames terms and what level 1 calls its items")
    words = must(ask(at.keys["Alex"], "/api/latest/terminology/all"), "reading the terms")
    wanted = {"Cycle Time": "Lead Time", "Throughput": "Output", "WIP": "Load", "Work Item Age": "Waiting Age"}
    changed = [{**word, "value": wanted[word["defaultValue"]]} for word in words if word["defaultValue"] in wanted]
    if len(changed) != len(wanted):
        raise SystemExit(f"NOTHING FOUND: only {len(changed)} of the {len(wanted)} terms to rename exist")
    must(ask(at.keys["Alex"], "/api/latest/terminology", "PUT", changed), "renaming the terms")
    must(ask(at.keys["Alex"], "/api/latest/levels/1/names", "PUT",
             {"unitSingular": "Crew", "unitPlural": "Crews", "itemSingular": "Ticket", "itemPlural": "Tickets"}), "renaming level 1")
    say(f"    {', '.join(f'{old} is now {new}' for old, new in wanted.items())}; Work Items of level 1 are now Tickets, Team is now Crew")
    in_the_browser(at, *to_the_sections(first), ["open the picker"], ["read the picker"],
                   *[step for word in ("lead time", "tickets", "output", "load", "waiting age", "cycle time")
                     for step in (["search", {"text": word}], ["read the picker"])],
                   ["search", {"text": ""}], ["add", {"names": ["Lead Time Scatterplot"]}], ["done"], ["read the sections"],
                   ["press", {"button": "Create"}], ["read the head"], ["read the charts"])

    in_the_browser(
        at, heading("10. The same step for a Then & Now report, with the renamed terms"),
        ["open the wizard", {"path": path_of(*first)}], ["next"], ["next"], ["read the sections"],
        ["open the picker"], ["read the picker"], ["done"], ["click a box", {"section": "Load", "label": "Average"}],
        ["click", {"button": "Remove Load"}], ["open the picker"], ["read the picker"], ["done"],
        ["type the name", {"name": "Without Load"}], ["press", {"button": "Create"}], ["read Then & Now"], ["read the newest row"],
        text("  Alex adds the metric again:"), ["open Edit report"], ["read the sections"], ["open the picker"],
        ["read the picker"], ["add", {"names": ["Load"]}], ["read the picker"], ["done"], ["read the sections"],
        ["press", {"button": "Save"}], ["read Then & Now"], ["read the newest row"])


# ---------------------------------------------------------------------------------------------------------------- charts

def topic_charts(app):
    at = prepared(app)
    today = time.strftime("%Y-%m-%d")
    days = 30
    since = day(today, 1 - days)
    tab = f"metrics?startDate={since}&endDate={today}"
    say(f"Each report below covers {days} days, and the Metrics tab is opened for the same days, {since} to {today}, which is "
        "today by the clock of this machine. A chart counts as large when it stands at least 400 pixels high on the tab; the "
        "smaller ones are tiles. A report is as wide as the page and the tab puts charts beside each other, so there can be "
        "fewer marks at an axis on the tab; 'only in' lists every text that the other one does not have.")
    first = plain_units(at)[0]
    for where in plain_units(at):
        in_the_browser(at, heading(f"The Metrics tab of {named(at, *where)}"),
                       ["wait for the history", {"path": f"/levels/{where[0]}/units/{where[1]}/{tab}"}],
                       ["read the tab", {"path": f"/levels/{where[0]}/units/{where[1]}/{tab}"}],
                       text("  The picker of a new metrics report of the same unit:"), *to_the_sections(where, days),
                       ["open the picker"], ["read the picker", {"keep": True}], ["add every one"], ["done"],
                       ["type the name", {"name": "Every chart"}], ["press", {"button": "Create"}],
                       text("  The report beside the tab, chart by chart:"),
                       ["compare with the tab", {"brief": where != first}],
                       *([text("  The charts after the page was loaded again:"), ["load the page again"], ["read the charts"]]
                         if where == first else []))

    say(f"\n######## The data of {named(at, *first)} changes after a report was saved")
    report = create(at, first, metrics_report("Saved before the change", ["throughput", "cycle-time-scatterplot"], days))
    show_row(app, report)
    look = [["open the report", {"path": path_of(*first, report)}], ["read the charts"]]
    in_the_browser(at, *look, ["change the data", {"level": first[0], "number": first[1], "add": 7}],
                   text("  the same report opened again, not saved in between:"), *look, text("  and the Metrics tab:"),
                   ["read the tab", {"path": f"/levels/{first[0]}/units/{first[1]}/{tab}"}],
                   ["open the report", {"path": path_of(*first, report)}], ["compare with the tab"])
    show_row(app, report)
    updated = app.sql('SELECT "UpdateTime" FROM "Units" WHERE "LevelId"=? AND "Id"=?', first)[0][0]
    say(f"    last update stored for the unit, in UTC: {updated}; this machine's clock is {time.strftime('%z')} from UTC")

    say("\n######## Charts asked for over GraphQL that the level does not have or nobody knows")
    size, unknown, alex = "feature-size-process-behaviour", "no-such-chart", at.keys["Alex"]
    upper = plain_units(at)[1]
    say(f"  for comparison, a chart asked for on {named(at, *upper)}, the level whose picker offers it: {size}")
    send_gql("Alex", alex, "CreateReport", unit=unit(*upper), report=metrics_report("Asked for", [size]))
    for where, charts in ((first, ["throughput", size]), (first, ["throughput", unknown]), (upper, [unknown])):
        before = [held["id"] for held in reports_of(alex, *where)]
        say(f"  on creation, {named(at, *where)}, charts {charts}")
        send_gql("Alex", alex, "CreateReport", unit=unit(*where), report=metrics_report("Asked for", charts))
        say(f"      reports of the unit before {before} and after {[held['id'] for held in reports_of(alex, *where)]}")
    held = read_report(at, first, report)
    for chart in (size, unknown):
        say(f"  on an edit of report {report}, {named(at, *first)}, with a new name, 10 days and the chart {chart} added")
        before = raw_row(app, report)
        send_gql("Alex", alex, "EditReport", unit=unit(*first), id=report, edit={
            "name": "Changed", "shownMetricKeys": [], "concurrencyToken": held["concurrencyToken"],
            "metrics": {"daysBack": 10, "sections": [*held["metrics"]["sections"], {"chart": chart}]}})
        say(f"      the stored row is {'the same as before' if raw_row(app, report) == before else 'CHANGED'}")
        show_row(app, report)


# ------------------------------------------------------------------------------------------------------------------ slow

def topic_slow(app):
    at = prepared(app)
    where = plain_units(at)[0]
    report = create(at, where, metrics_report("Slow", ["throughput", "work-in-progress-over-time", "cycle-time-scatterplot"], 90))
    completed, progress = "Work Items Completed", "Work Items In Progress Over Time"
    say(f"Report {report} on {named(at, *where)} covers 90 days and shows {completed}, {progress} and Cycle Time "
        "Scatterplot. The answers are disturbed in the browser, one question at a time; everything else works.")
    path = {"path": path_of(*where, report)}
    failing = {"query": "Throughput", "how": "fails", "says": f"from now on the question behind '{completed}' fails"}
    held_back = {"query": "WorkInProgress", "how": "is held back", "says": f"from now on the answer behind '{progress}' is held back"}
    in_the_browser(
        at, heading("1. One section fails and the answer of another is held back"), ["disturb", failing], ["disturb", held_back],
        ["open the report", path], ["read the charts", {"waiting": True}],
        text("  Retry while the question still fails:"), ["retry the section", {"title": completed}],
        ["read the charts", {"waiting": True}], ["let the held answers through"],
        text("  Both questions are answered again, and Alex presses Retry:"), ["retry the section", {"title": completed}],
        ["read the charts"])
    to_30 = [["open Edit report"], ["back"], ["type the days", {"days": 30}], ["next"], ["press", {"button": "Save"}]]
    in_the_browser(
        at, heading("2. The days are changed from 90 to 30 while every new answer of two sections is held back"),
        ["open the report", path], ["read the charts"], ["disturb", held_back],
        ["disturb", {"query": "Throughput", "how": "is held back", "says": f"and so is the one behind '{completed}'"}],
        *to_30, text("  The page while the answers for the 30 days are held back:"), ["read the charts", {"waiting": True}],
        ["let the held answers through"], text("  The page afterwards:"), ["read the charts"])
    in_the_browser(
        at, heading("3. The days are changed from 30 to 60 while the question behind one section fails"),
        ["open the report", path], ["read the charts"], ["disturb", failing], ["open Edit report"], ["back"],
        ["type the days", {"days": 60}], ["next"], ["press", {"button": "Save"}], ["read the charts"], ["disturb"],
        ["retry the section", {"title": completed}], ["read the charts"])


# ---------------------------------------------------------------------------------------------------------------- change

def topic_change(app):
    at = prepared(app)
    where = plain_units(at)[0]
    here = path_of(*where)
    report = create(at, where, metrics_report("To be changed", ["throughput", "arrivals"]))
    path = {"path": path_of(*where, report)}
    say(f"Everything here happens on {named(at, *where)}.")
    show_row(app, report)
    in_the_browser(
        at, heading("1. Alex renames the report, and loads the page again"), ["open the report", path], ["open Edit report"],
        ["read the sections"], ["type the name", {"name": "Renamed"}], ["press", {"button": "Save"}], ["load the page again"],
        ["read the head"], ["read the row", {"report": report}],
        heading("2. Alex changes the days to 14, adds a chart, moves it up and removes another"), ["open Edit report"], ["back"],
        ["read the dialog"], ["type the days", {"days": 14}], ["next"], ["open the picker"],
        ["add", {"names": ["Cycle Time Scatterplot"]}], ["done"], ["click", {"button": "Move Cycle Time Scatterplot up"}],
        ["click", {"button": "Remove Work Items Started"}], ["press", {"button": "Save"}], ["load the page again"],
        ["read the charts"], ["read the row", {"report": report}],
        heading("3. Alex writes a note, and loads the page again"),
        ["add a note", {"text": "Two people joined"}], ["load the page again"], ["read the notes"])

    at.let_sam_read(*where)
    sam, held = at.keys["Sam"], read_report(at, where, report)
    in_the_browser(at, heading("4. Sam may read this unit, and nothing more. The unit's reports and this report, as Sam sees them:"),
                   ["open the page", {"path": here, "who": "Sam"}], ["open the report", {**path, "who": "Sam"}],
                   ["read the head", {"who": "Sam"}], ["read the charts", {"who": "Sam"}], ["read the notes", {"who": "Sam"}])
    before = raw_row(app, report)
    send_gql("Sam", sam, "CreateReport", unit=unit(*where), report=metrics_report("By Sam", ["throughput"]))
    send_gql("Sam", sam, "EditReport", unit=unit(*where), id=report, edit={
        "name": "By Sam", "shownMetricKeys": [], "concurrencyToken": held["concurrencyToken"]})
    send_gql("Sam", sam, "DeleteReport", unit=unit(*where), id=report)
    send_rest("Sam", sam, "DELETE", api(*where, report))
    say(f"    the stored report is {'the same as before' if raw_row(app, report) == before else 'CHANGED'}; the reports of the unit: "
        f"{[(one['id'], one['name']) for one in reports_of(at.keys['Alex'], *where)]}")

    at.let_write("Sam", *where)
    other = create(at, where, then_and_now("A Then & Now report"))
    for number, what, both in ((5, "this metrics report", report), (6, "a Then & Now report", other)):
        there = {"path": path_of(*where, both)}
        in_the_browser(
            at, heading(f"{number}. Sam may now change reports here. Alex and Sam both have Edit report of {what} open"),
            *[step for who in ("Alex", "Sam") for step in (["open the report", {**there, "who": who}], ["open Edit report", {"who": who}])],
            ["type the name", {"name": "Saved by Alex"}], ["press", {"button": "Save"}],
            text("  Sam, who still has the wizard from before Alex saved, types another name:"),
            ["type the name", {"name": "Saved by Sam", "who": "Sam"}], ["press", {"button": "Save", "who": "Sam"}],
            ["read the sections", {"who": "Sam"}], ["read the row", {"report": both}],
            text("  Sam loads the page again and tries once more:"), ["load the page again", {"who": "Sam"}],
            ["read the head", {"who": "Sam"}], ["open Edit report", {"who": "Sam"}],
            ["type the name", {"name": "Saved by Sam", "who": "Sam"}], ["press", {"button": "Save", "who": "Sam"}],
            ["read the row", {"report": both}])

    say("\n######## 7. A report that a later version saved. No such version exists, so the row was changed in the database: a "
        "section of a kind and one of a chart this version does not know, and a setting it does not know")
    later = create(at, where, metrics_report("From a later version", ["throughput", "arrivals"]))
    payload = json.loads(raw_row(app, later)[3])
    payload["sections"][1:1] = [{"id": "s90", "kind": "text", "settings": {"text": "Written later"}},
                                {"id": "s91", "kind": "chart", "settings": {"chart": "a-later-chart", "colour": "blue"}}]
    payload["sections"][0]["settings"]["title"] = "Of a later version"
    app.sql('UPDATE "Reports" SET "TemplatePayloadJson"=? WHERE "Id"=?', (json.dumps(payload), later))
    show_row(app, later, "stored before it is opened")
    in_the_browser(at, ["open the report", {"path": path_of(*where, later)}], ["read the head"], ["read the charts"],
                   text("  Alex changes only its name:"), ["open Edit report"], ["read the sections"],
                   ["type the name", {"name": "Renamed here"}], ["press", {"button": "Save"}], ["read the row", {"report": later}],
                   text("  Alex moves a section up and adds another:"), ["load the page again"], ["open Edit report"],
                   ["click", {"button": "Move Work Items Started up"}], ["open the picker"],
                   ["add", {"names": ["Cycle Time Scatterplot"]}], ["done"], ["press", {"button": "Save"}],
                   ["load the page again"], ["read the charts"])
    show_row(app, later, "stored after that")

    in_the_browser(at, heading("8. Alex deletes the report"), ["open the report", path], ["press on the page", {"button": "Delete"}],
                   ["read the question"], ["press", {"button": "Delete"}], ["read the page"],
                   text(f"  Alex opens the address of the deleted report once more, {path['path']}:"), ["open the page", path],
                   ["read the row", {"report": report}], text(f"  Alex opens the list of reports, {here}:"),
                   ["open the page", {"path": here}])


# ------------------------------------------------------------------------------------------------------------------ free

def topic_free(app):
    at = prepared(app)
    units = plain_units(at)
    where = units[0]
    in_the_browser(at, heading("1. With the Premium licence: Alex opens Create reports on the page of all reports, the wizard for "
                               "several units"),
                   ["open the wizard", {"path": "/reports"}], ["read the types"], ["next"], ["read the dialog"], ["next"],
                   ["read the sections"], ["type the name", {"name": "For three units"}], ["next"], ["read the dialog"],
                   *[["click a box", {"label": at.units[level][number]}] for level, number in units],
                   ["press", {"button": f"Create {len(units)} reports"}], ["read the dialog"])
    for one in units:
        held = reports_of(at.keys["Alex"], *one)
        say(f"    reports of {named(at, *one)}: {[(report['name'], report['templateKey']) for report in held]}")
        for report in held:
            must(ask(at.keys["Alex"], api(*one, report["id"]), "DELETE"), "deleting a report")
    half.change_unit(at, where, forecastFilterRuleSetJson=json.dumps(
        {"conditions": [{"fieldKey": "workitem.type", "operator": "equals", "value": "Bug"}]}))
    in_the_browser(at, text(f"  {named(at, *where)} got a forecast filter. The settings of Work Items Completed with the licence:"),
                   *to_the_sections(where), ["open the picker"], ["add", {"names": ["Completed"]}], ["done"],
                   ["settings of", {"row": 1}], ["read open settings"])
    app.stop()
    app.sql('DELETE FROM "LicenseInformation"')
    app.start(sign_in=False)
    say(f"\nThose reports were deleted, the Premium licence was removed and sign-in switched off, so everybody may do everything. "
        f"The rest happens on {named(at, *where)}, which has {len(reports_of(None, *where))} reports.")
    nobody = {"Alex": ""}
    first_step = [["open the wizard", {"path": path_of(*where)}], ["read the types"]]
    in_the_browser(at, heading("2. The wizard while the unit has no report"), *first_step, ["choose the type", {"title": "Metrics"}],
                   ["next"], ["next"], ["open the picker"], ["add", {"names": ["Completed"]}], ["done"],
                   ["press", {"button": "Create"}], heading("3. The wizard while the unit has a metrics report"), *first_step,
                   ["next"], ["next"], ["type the name", {"name": "The one Then & Now report"}], ["press", {"button": "Create"}],
                   heading("4. The page of the reports while the unit has one of each"), ["open the page", {"path": path_of(*where)}],
                   people=nobody)
    say("\n######## 5. A second one of each type, asked for over GraphQL")
    for report in (metrics_report("A second one", ["throughput"]), then_and_now("A second one")):
        send_gql("somebody", None, "CreateReport", unit=unit(*where), report=report)
    held = reports_of(None, *where)
    say(f"    reports of the unit now: {[(one['id'], one['name'], one['templateKey']) for one in held]}")
    metrics = next(one["id"] for one in held if one["templateKey"] == "metrics")
    must(ask(None, api(*where, metrics), "DELETE"), "deleting the metrics report")
    in_the_browser(at, heading("6. The metrics report was deleted; the wizard while only the Then & Now report is there"),
                   *first_step, ["next"], ["read the dialog"], people=nobody)


# ------------------------------------------------------------------------------------------------------------------- pdf

def topic_pdf(app):
    at = prepared(app)
    about_the_pdf()
    first, upper, _ = plain_units(at)
    alex = at.keys["Alex"]
    scatter, completed, aging = "Cycle Time Scatterplot", "Work Items Completed", "Work Item Aging"
    say(f"\n######## 1. A report made in the wizard on {named(at, *first)}, the boxes about notes not touched")
    in_the_browser(at, *to_the_sections(first, 60), ["open the picker"], ["add", {"names": [scatter, completed, aging]}],
                   ["done"], ["type the name", {"name": "Metrics on paper"}], ["read the sections"], ["press", {"button": "Create"}])
    this = (*first, app.sql('SELECT max("Id") FROM "Reports"')[0][0])
    at.let_write("Sam", *first)
    for who, note in (("Alex", "A note Alex wrote"), ("Sam", "A note Sam wrote")):
        must(ask(at.keys[who], api(*this, "/notes"), "POST", {"text": note}), "adding a note")
    say("    Alex and Sam then wrote a note each on it: 'A note Alex wrote' and 'A note Sam wrote'.")
    path, paper = {"path": path_of(*this)}, print_path(this)
    include, names = (["click a box", {"label": label}] for label in ("Include notes in the PDF", "With author names"))
    in_the_browser(
        at, heading("2. Its PDF while the app is dark"), ["open the report", path], ["go dark"], ["read the head"],
        ["make the PDF", {"path": paper}], ["press Export PDF"],
        text("  The same page printed with the browser's landscape option:"),
        ["make the PDF", {"path": paper, "landscape": True, "brief": True}],
        heading("3. Alex clicks 'Include notes in the PDF' and nothing else"), ["open the report", path], ["open Edit report"],
        include, ["read the sections"], ["press", {"button": "Save"}],
        ["load the page again"], ["open Edit report"], ["read the sections"], ["press", {"button": "Cancel"}],
        ["make the PDF", {"path": paper, "charts": False, "only": "[Nn]ote|Alex|Sam|^[0-9]{4}-[0-9]{2}-[0-9]{2}"}], ["press Export PDF"],
        heading("4. Alex clicks 'With author names'"), ["open Edit report"], names, ["read the sections"], ["press", {"button": "Save"}], ["load the page again"],
        ["open Edit report"], ["read the sections"], ["press", {"button": "Cancel"}],
        ["make the PDF", {"path": paper, "charts": False, "only": "[Nn]ote|Alex|Sam|^[0-9]{4}-[0-9]{2}-[0-9]{2}"}], ["press Export PDF"])

    say(f"\n######## 5. One PDF of that report and two Then & Now reports of {named(at, *upper)}, one without its notes and one with "
        "them but without names. First each Then & Now report alone")
    others = {}
    for name, notes in (("Then and Now, no notes", "NONE"), ("Then and Now, notes without names", "WITHOUT_NAMES")):
        others[name] = (*upper, create(at, upper, then_and_now(name, notesInPdf=notes)))
        must(ask(alex, api(*others[name], "/notes"), "POST", {"text": f"A note on '{name}'"}), "adding a note")
        in_the_browser(at, text(f"  {name}"), ["make the PDF", {"path": print_path(others[name]), "charts": False}])
    listed = ["Metrics on paper", *others]
    in_the_browser(at, text("  The three as one PDF, ticked on the page of all reports:"), ["pick reports", {"names": listed}],
                   ["make the PDF", {"path": print_path(this, *others.values()), "charts": False}],
                   ["press Export PDF", {"button": f"Export PDF ({len(listed)})"}])

    in_the_browser(
        at, heading("6. The question behind one chart fails while the PDF is made"), ["open the report", path], ["read the charts"],
        ["disturb", {"query": "Throughput", "how": "fails",
                     "says": f"the page shows every chart; from now on the question behind '{completed}' fails"}],
        ["press Export PDF"], text("    the charts on the page after that:"), ["read the charts"], ["disturb"],
        ["press Retry in the message"])

    in_the_browser(
        at, heading("7. The unit's data changes while the report is open. The page was opened before the change:"),
        ["open the report", path], ["read the charts"], ["make the PDF", {"path": paper, "only": "Total", "charts": False}],
        ["change the data", {"level": first[0], "number": first[1], "add": 7}], text("  the open page, not loaded again:"),
        ["press Export PDF", {"compare": False}], text("  a PDF of the print page made now:"),
        ["make the PDF", {"path": paper, "only": "Total", "charts": False}])

    say(f"\n######## 8. A report with every chart that {named(at, *upper)} offers, portrait and with the landscape option")
    offered = json.loads(gql(alex, "ReportTemplates", level=upper[0], number=upper[1])["body"])["data"]["unit"]["reportTemplates"]
    charts = [chart["key"] for one in offered["templates"] if one["templateKey"] == "metrics" for chart in one["charts"]]
    every = print_path((*upper, create(at, upper, metrics_report("Every chart", charts))))
    in_the_browser(at, text(f"  {len(charts)} charts, in the order {', '.join(charts)}"), ["make the PDF", {"path": every, "brief": True}],
                   ["make the PDF", {"path": every, "brief": True, "landscape": True}])


# ---------------------------------------------------------------------------------------------------------------- before

def topic_before(app):
    say(f"(building the server and the pages of commit {BEFORE}, the last one from before this feature)")
    source = f"{app.folder}/before-server"
    tl.export(BEFORE, source, "Lighthouse.Backend")
    tl.build(f"{source}/Lighthouse.Backend", from_nothing=True)
    app.binaries = f"{source}/Lighthouse.Backend/Lighthouse.Backend/bin/Debug/net11.0/linux-x64"
    app.use_pages(tl.pages_of(BEFORE, app.folder))
    at = prepared(app)
    about_the_pdf()
    where = plain_units(at)[0]
    numbers = [{"id": "cycle-time", "metricSettings": {"numbers": ["p85"]}}, {"id": "arrivals", "metricSettings": {"numbers": ["total"]}},
               {"id": "wip", "metricSettings": {"numbers": ["max", "average"]}}]
    asked = {"With names": {"notesInPdf": "WITH_NAMES"}, "Without names": {"notesInPdf": "WITHOUT_NAMES"}, "No notes": {"notesInPdf": "NONE"},
             "Nothing chosen": {}, "Own order and numbers": {"sections": numbers, "shownMetricKeys": ["arrivals", "cycle-time"]}}
    old = {name: create(at, where, then_and_now(name, **more)) for name, more in asked.items()}
    for name, report in old.items():
        must(ask(at.keys["Alex"], api(*where, report, "/notes"), "POST", {"text": f"A note from before ({name})"}), "adding a note")
    say(f"The version before this feature ran first. With it, Alex created five Then & Now reports with a note each on {named(at, *where)}: "
        f"{old}. 'Nothing chosen' was asked for without a word about notes, order or numbers.")
    rows = {report: raw_row(app, report) for report in old.values()}
    answers = {report: ask(at.keys["Alex"], api(*where, report))["body"] for report in old.values()}
    kept = {}

    def look(which, report, *first_steps, show=False):
        file = f"{app.folder}/texts-{which}-{report}.json"
        in_the_browser(at, *first_steps, ["open the report", {"path": path_of(*where, report)}],
                       *([text("    the page:"), ["read Then & Now"], text("    the PDF:")] if show else []),
                       ["make the PDF", {"path": print_path((*where, report)), "charts": False, **({} if show else {"only": "[Nn]ote|Alex|^[0-9]{4}-[0-9]{2}-[0-9]{2}"})}],
                       ["keep the texts", {"file": file}])
        with open(file) as texts:
            kept.setdefault(report, []).append(json.load(texts))

    def compared(report):
        for kind in ("page", "PDF"):
            one, other = kept[report][0][kind], kept[report][-1][kind]
            if not one:
                raise SystemExit(f"NOTHING FOUND: the {kind} of report {report} had no text on the version before")
            lines = [line for line in difflib.unified_diff(one, other, lineterm="", n=0) if line[:1] in "+-" and line[:3] not in ("+++", "---")]
            say(f"    text of the {kind}, {len(one)} lines before and {len(other)} now, order counts: {lines or 'none differ'}")
        now = ask(at.keys["Alex"], api(*where, report))["body"]
        first, second = json.loads(answers[report]), json.loads(now)
        parts = [name for name in sorted({*first, *second}) if first.get(name) != second.get(name)]
        say(f"    parts of the REST answer that differ from before: {parts or 'none'} (compared: {', '.join(first)})")
        before, stored = rows[report], raw_row(app, report)
        say(f"    the stored name, type, metrics and content are {'the same text' if before == stored else 'NOT the same text'} as before")
        if before != stored:
            say(f"      before: {before}\n      now:    {stored}")

    for name, report in old.items():
        say(f"\n######## The version before this feature shows {name!r}")
        show_row(app, report)
        look("before", report, show=True)
    app.stop()
    app.binaries = tl.APP
    app.use_pages(f"{tl.SERVER}/wwwroot")
    app.start(sign_in=True)
    say("\nThe version before was stopped and the current one started on the same database.")
    for name, report in old.items():
        say(f"\n######## The current version shows {name!r}")
        look("now", report, show=name in ("With names", "Own order and numbers"))
        compared(report)
        say("  Alex opens Edit report and presses Save without changing anything:")
        look("saved", report, ["open the report", {"path": path_of(*where, report)}], ["open Edit report"], ["read the sections"],
             ["press", {"button": "Save"}])
        compared(report)

    say("\n######## A report that lacks a metric. The command cannot make one with the wizard, so WIP was taken out of the row of a "
        "report in the database, its captured numbers included")
    lacking = old["Nothing chosen"]
    _, _, shown, payload = raw_row(app, lacking)
    payload, shown = json.loads(payload), [metric for metric in json.loads(shown) if metric != "wip"]
    if payload["captures"].pop("wip", None) is None:
        raise SystemExit("NOTHING FOUND: the stored report had no captured numbers of WIP to take away")
    if "sections" in payload:
        payload["sections"] = [section for section in payload["sections"] if section["id"] != "wip"]
    app.sql('UPDATE "Reports" SET "TemplatePayloadJson"=?, "ShownMetricKeysJson"=? WHERE "Id"=?', (json.dumps(payload), json.dumps(shown), lacking))
    say(f"    metrics with captured numbers left: {', '.join(payload['captures'])}; metrics shown: {shown}")
    in_the_browser(at, ["open the report", {"path": path_of(*where, lacking)}], ["read Then & Now"], ["open Edit report"],
                   ["read the sections"], ["open the picker"], ["read the picker"], ["search", {"text": "wip"}], ["read the picker"])


# ----------------------------------------------------------------------------------------------------------------- words

# What each level's items are renamed to: none of them is a seeded term, so a seeded word on a page stands out.
ITEM_WORDS = {1: ("Ticket", "Tickets"), 2: ("Initiative", "Initiatives"), 3: ("Theme", "Themes")}


def topic_words(app):
    at = prepared(app)
    about_the_pdf()
    units = plain_units(at)
    alex = at.keys["Alex"]
    for level in must(ask(alex, "/api/latest/levels"), "reading the levels"):
        singular, plural = ITEM_WORDS[level["level"]]
        must(ask(alex, f"/api/latest/levels/{level['level']}/names", "PUT",
                 {"unitSingular": level["unitSingular"], "unitPlural": level["unitPlural"],
                  "itemSingular": singular, "itemPlural": plural}), f"renaming the items of level {level['level']}")
        say(f"    level {level['level']} ({level['unitPlural']}): its items are now {singular} / {plural}")

    for where in units:
        report = create(at, where, then_and_now("Then and Now", shownMetricKeys=["cycle-time", "throughput", "arrivals"]))
        in_the_browser(at, heading(f"A Then & Now report on {named(at, *where)}, items {ITEM_WORDS[where[0]][1]}. The page:"),
                       ["open the report", {"path": path_of(*where, report)}], ["read Then & Now"], text("    its PDF:"),
                       ["make the PDF", {"path": print_path((*where, report)), "charts": False}])

    upper = units[1]
    size = f"{ITEM_WORDS[upper[0]][1]} Size"
    in_the_browser(at, heading(f"A metrics report on {named(at, *upper)} holding one chart twice"), *to_the_sections(upper),
                   ["open the picker"], ["add", {"names": ["PBC Over Time", "PBC Over Time"]}], ["done"],
                   ["settings of", {"row": 2}], text("  The choices of Measure:"), ["read open settings", {"choices": True}],
                   ["choose", {"label": "Measure", "options": [size]}], text("  The sections in the wizard:"),
                   ["read the sections"], ["read step names"], ["type the name", {"name": "Told apart"}],
                   ["press", {"button": "Create"}], text("  The report:"), ["read the head"], ["read the charts"])
    report = app.sql('SELECT max("Id") FROM "Reports"')[0][0]
    in_the_browser(at, text("  Its PDF:"), ["make the PDF", {"path": print_path((*upper, report))}])


TOPICS = {"wizard": topic_wizard, "charts": topic_charts, "slow": topic_slow, "change": topic_change, "free": topic_free,
          "pdf": topic_pdf, "before": topic_before, "words": topic_words,
          **half.TOPICS}

if __name__ == "__main__":
    if TOPIC in TOPICS:
        for program in ("pdftotext", "pdftoppm", "pdfinfo"):
            if not shutil.which(program):
                raise SystemExit(f"A PDF cannot be read: the program {program} is missing. Install the package poppler "
                                 "(poppler-utils on Debian and Ubuntu) and run this again.")
    tl.run_topic(TOPICS, TOPIC, __doc__)
