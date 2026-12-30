"""The topics of metrics-reports-show about what a section of a metrics report is set to and what lists stand under its charts."""
import json
import time

import throwaway_lighthouse as tl
from metrics_reports_common import (about_the_pdf, create, heading, in_the_browser, metrics_report, prepared, print_path,
                                    raw_row, read_report, show_row, text, to_the_sections)
from report_requests import gql, named, path_of, plain_units, reports_of, say, send_gql, unit
from throwaway_lighthouse import ask, must

SCATTER, AGING, THROUGHPUT = "Cycle Time Scatterplot", "Work Item Aging", "Work Items Completed"


def unit_settings(at, where):
    return must(ask(at.keys["Alex"], f"/api/latest/levels/{where[0]}/units/{where[1]}/settings"), "reading a unit's settings")


def change_unit(at, where, **change):
    must(ask(at.keys["Alex"], f"/api/latest/levels/{where[0]}/units/{where[1]}", "PUT",
             {**unit_settings(at, where), **change}), "changing a unit's settings")


def saved(at, where, report, *changes):
    """The steps that open a report's edit wizard at its Sections, do what is given there and save."""
    return [["open the report", {"path": path_of(*where, report)}], ["open Edit report"], *changes,
            ["press", {"button": "Save"}], ["load the page again"]]


def in_row(row, *changes):
    return [["settings of", {"row": row}], *changes]


def newest(app):
    return app.sql('SELECT max("Id") FROM "Reports"')[0][0]


def payload_of(app, report):
    return json.loads(raw_row(app, report)[3])


# -------------------------------------------------------------------------------------------------------------- settings

def topic_settings(app):
    at = prepared(app)
    first, upper, _ = plain_units(at)
    alex = at.keys["Alex"]
    definitions = unit_settings(at, first)["cycleTimeDefinitions"]
    if not definitions:
        raise SystemExit("NOTHING FOUND: the unit has no Cycle Time of its own to choose")
    change_unit(at, first, forecastFilterRuleSetJson=json.dumps(
        {"conditions": [{"fieldKey": "workitem.type", "operator": "equals", "value": "Bug"}]}))
    if not unit_settings(at, first)["forecastFilterRuleSetJson"]:
        raise SystemExit("NOTHING FOUND: the forecast filter was not stored")
    named_one = definitions[0]["name"]
    tab = f"/levels/{first[0]}/units/{first[1]}/metrics"
    say(f"Seeded over the public REST API: {named(at, *first)} got a forecast filter (items of type Bug), so that filtered "
        f"Throughput exists there; its own Cycle Times, from the demo data, are {[one['name'] for one in definitions]}. "
        f"{named(at, *upper)} has no filter. A Premium licence is stored throughout.")

    every = [["open the picker"], ["add every one"], ["done"]]
    in_the_browser(
        at, heading(f"1. Every chart of {named(at, *first)} in the step Sections; the settings of each opened in turn. "
                    "'[x]' and '(o)' are ticked; '{...}' lists the choices of a drop-down list"),
        *to_the_sections(first), *every, ["walk settings", {"level": 1}],
        text("  Which settings are open after each press:"), ["open and close", {"first": 1, "second": 2}],
        ["press", {"button": "Cancel"}],
        heading(f"2. The same on {named(at, *upper)}; only what differs from level 1 is written out"),
        *to_the_sections(upper), *every, ["walk settings", {"level": 2, "against": 1}])
    in_the_browser(at, heading(f"3. What the Metrics tab of {named(at, *first)} lets the reader change, and its legends"),
                   ["wait for the history", {"path": tab}], ["read the controls of the tab", {"path": tab, "keep": True}],
                   text("  The same tab once more, 45 seconds later and with nothing done in between:"), ["wait", {"seconds": 45}],
                   ["read the controls of the tab", {"path": tab, "brief": True, "keep": True, "against": True}])

    say(f"\n######## 4. A report with copies of charts, each set differently, made in the wizard on {named(at, *first)}")
    process = "PBC Over Time"
    in_the_browser(
        at, ["wait for the history", {"path": f"/levels/{first[0]}/units/{first[1]}/metrics"}], *to_the_sections(first), ["open the picker"],
        ["add", {"names": [SCATTER, SCATTER, AGING, process, process, THROUGHPUT, THROUGHPUT]}], ["done"],
        *in_row(1, ["tick", {"label": "50%"}], ["tick", {"label": "70%"}]),
        *in_row(2, ["tick", {"label": "SLE line"}], ["choose", {"label": "Cycle Time", "options": [named_one]}]),
        *in_row(3, ["tick", {"label": "SLE line"}], ["tick", {"label": "Pace percentiles"}],
                ["choose", {"label": "Percentile lines from", "options": ["Work Item Age"]}]),
        *in_row(5, ["choose", {"label": "Measure", "options": ["Work Item Age"]}]),
        *in_row(7, ["tick", {"label": "Filtered Throughput"}]),
        ["read step names"], ["type the name", {"name": "Copies"}], ["press", {"button": "Create"}])
    report = newest(app)
    path, paper = {"path": path_of(*first, report)}, print_path((*first, report))
    at.let_sam_read(*first)
    in_the_browser(
        at, text("  The report page:"), ["open the report", path], ["read drawn", {"keep": True}],
        text("  after the page was loaded again:"), ["load the page again"], ["read drawn", {"against": True}],
        text("  as Sam, who may only read this unit:"), ["open the report", {**path, "who": "Sam"}],
        ["read drawn", {"who": "Sam", "against": True}],
        text("  as a PDF, every line of its text:"), ["make the PDF", {"path": paper}])
    in_the_browser(at, heading("5. Every legend entry is pressed, then a mark of each chart is pointed at and clicked"),
                   ["open the report", path], ["press the legends"], ["hover and click the points"],
                   ["read drawn", {"keep": True, "against": True}])

    look = [["read drawn", {"keep": True, "against": True}]]
    in_the_browser(at, heading("6. Alex gives row 3 a title of their own, then empties it. Each look is compared with the one before"),
                   ["open the report", path], ["read drawn", {"keep": True, "against": True}], ["open Edit report"],
                   *in_row(3, ["title", {"words": "What is getting old"}]), ["press", {"button": "Save"}], ["load the page again"],
                   *look, text("  and in the PDF:"), ["make the PDF", {"path": paper, "brief": True}],
                   ["open the report", path], ["open Edit report"], ["read step names"], *in_row(3, ["title", {"words": ""}]),
                   ["press", {"button": "Save"}], ["load the page again"], *look,
                   text("  the Metrics tab of the unit again, now that a report was created and edited, beside the look of part 3:"),
                   ["read the controls of the tab", {"path": tab, "brief": True, "against": True}])
    words = must(ask(alex, "/api/latest/terminology/all"), "reading the terms")
    wanted = {"Cycle Time": "Lead Time", "Work Item Age": "Waiting Age", "Throughput": "Output"}
    must(ask(alex, "/api/latest/terminology", "PUT",
             [{**word, "value": wanted[word["defaultValue"]]} for word in words if word["defaultValue"] in wanted]),
         "renaming the terms")
    say("\n######## 7. Alex renamed Cycle Time to Lead Time, Work Item Age to Waiting Age and Throughput to Output")
    in_the_browser(at, ["open the report", path], ["read drawn", {"keep": True, "against": True}], ["open Edit report"], ["read step names"],
                   ["press", {"button": "Cancel"}], text("  and in the PDF:"), ["make the PDF", {"path": paper, "brief": True}])
    must(ask(alex, "/api/latest/terminology", "PUT", [word for word in words if word["defaultValue"] in wanted]),
         "putting the terms back")

    in_the_browser(at, text("  (the terms are put back)"), ["open the report", path], ["read drawn", {"keep": True, "against": True}])
    show_row(app, report)
    change_unit(at, first, forecastFilterRuleSetJson=None,
                cycleTimeDefinitions=[one for one in definitions if one["name"] != named_one])
    say(f"\n######## 8. Over REST, the unit's forecast filter was removed and its Cycle Time '{named_one}' deleted. Row 2 of "
        "the report uses that Cycle Time and row 7 is set to filtered Throughput. The report opened again:")
    in_the_browser(at, ["open the report", path], ["read drawn", {"against": True}], ["open Edit report"],
                   *in_row(2, ["read open settings", {"choices": True}]), *in_row(7, ["read open settings"]),
                   *in_row(6, ["read open settings"]))

    say("\n######## 9. A setting this version does not know, written into the database into row 1 of that report")
    payload = payload_of(app, report)
    payload["sections"][0]["settings"]["aLaterSetting"] = {"kept": "as written"}
    app.sql('UPDATE "Reports" SET "TemplatePayloadJson"=? WHERE "Id"=?', (json.dumps(payload), report))
    say(f"    row 1 as stored before: {json.dumps(payload['sections'][0])}")
    in_the_browser(at, *saved(at, first, report, *in_row(1, ["tick", {"label": "50%"}], ["title", {"words": "Edited here"}])),
                   ["read drawn"])
    say(f"    row 1 as stored after the save: {json.dumps(payload_of(app, report)['sections'][0])}")

    say("\n######## 10. Settings a chart does not have, and values it does not offer, asked for over GraphQL")
    plain = create(at, first, metrics_report("Plain", ["throughput"]))
    held = read_report(at, first, plain)
    wrong = [("throughput", {"sleLine": True}), ("arrivals", {"filtered": True}),
             ("cycle-time-scatterplot", {"percentileLines": [10]}), ("within-sle-over-time", {"horizonDays": 45})]
    for chart, settings in wrong:
        before, row = len(reports_of(alex, *first)), raw_row(app, plain)
        section = {"chart": chart, "settings": settings}
        send_gql("Alex", alex, "CreateReport", unit=unit(*first),
                 report={**metrics_report("Asked for", []), "metrics": {"daysBack": 30, "sections": [section]}})
        send_gql("Alex", alex, "EditReport", unit=unit(*first), id=plain, edit={
            "name": "Changed", "shownMetricKeys": [], "concurrencyToken": held["concurrencyToken"],
            "metrics": {"sections": [*[{"id": one["id"], "chart": one["chart"]} for one in held["metrics"]["sections"]], section]}})
        say(f"      reports of the unit: {before} before, {len(reports_of(alex, *first))} after; the stored row of report "
            f"{plain} is {'the same as before' if raw_row(app, plain) == row else 'CHANGED'}")


# ----------------------------------------------------------------------------------------------------------------- lists

def templates_of(at, where):
    body = gql(at.keys["Alex"], "ReportTemplates", level=where[0], number=where[1])["body"]
    offered = json.loads(body)["data"]["unit"]["reportTemplates"]["templates"]
    return next(one["charts"] for one in offered if one["templateKey"] == "metrics")


def a_list(columns, order, descending=False, first=None):
    return {"columns": columns, "orderBy": order, "descending": descending, **({} if first is None else {"first": first})}


def report_of(at, where, name, sections, days=30):
    return create(at, where, {**metrics_report(name, [], days), "metrics": {"daysBack": days, "sections": sections}})


def open_report(where, report, **more):
    return ["open the report", {"path": path_of(*where, report), **more}]


def refresh(at, where, app):
    held = lambda: app.sql('SELECT "UpdateTime" FROM "Units" WHERE "LevelId"=? AND "Id"=?', where)[0][0]
    before = held()
    must(ask(at.keys["Alex"], f"/api/latest/levels/{where[0]}/units/{where[1]}/refresh", "POST"), "refreshing the unit")
    for _ in range(120):
        if held() != before:
            time.sleep(2)
            return
        time.sleep(0.5)
    raise SystemExit("preparing the instance failed: the unit was not refreshed within 60 s")


def add_fields(at, where, app):
    """Two more additional fields of the unit's connection, one holding made-up people, and some items without Story Points."""
    source = app.sql('SELECT "DataRetrievalValue" FROM "Units" WHERE "LevelId"=? AND "Id"=?', where)[0][0]
    head, *rows = source.strip().splitlines()
    columns = head.split(",")
    points = columns.index("Story Points")
    changed = [head + ",Assignee"]
    for at_row, row in enumerate(rows):
        cells = row.split(",")
        if at_row % 4 == 0:
            cells[points] = ""
        changed.append(",".join([*cells, ["Robin Example", "Kim Sample", ""][at_row % 3]]))
    app.sql('UPDATE "Units" SET "DataRetrievalValue"=? WHERE "LevelId"=? AND "Id"=?', ("\n".join(changed), *where))
    connection = unit_settings(at, where)["workTrackingSystemConnectionId"]
    set_fields(at, connection, lambda fields: [*fields, {"id": -1, "displayName": "Owner", "reference": "Assignee"},
                                               {"id": -2, "displayName": "Entered", "reference": "StateEnteredDate"}])
    refresh(at, where, app)
    say(f"Seeded in the database and over the public REST API: every fourth item of {named(at, *where)} lost its Story Points, "
        "each item got an Assignee out of two made-up names or none, and the connection got two additional fields, 'Owner' "
        "(holds the Assignee) and 'Entered'; then the unit was refreshed.")
    return connection


def fields_address(connection):
    return f"/api/latest/worktrackingsystemconnections/{connection}/additional-fields"


def set_fields(at, connection, change):
    held = must(ask(at.keys["Alex"], fields_address(connection)), "reading the additional fields")
    must(ask(at.keys["Alex"], fields_address(connection), "PUT",
             {"fields": change(held["fields"]), "concurrencyToken": held["concurrencyToken"], "startUpdates": False}),
         "saving the additional fields")
    return {field["displayName"]: field["id"] for field in
            must(ask(at.keys["Alex"], fields_address(connection)), "reading the additional fields")["fields"]}


def topic_lists(app):
    at = prepared(app)
    about_the_pdf()
    first, upper, _ = plain_units(at)
    alex = at.keys["Alex"]
    connection = add_fields(at, first, app)
    fields = set_fields(at, connection, lambda held: held)
    owner, points, entered = (f"field:{fields[name]}" for name in ("Owner", "Story Points", "Entered"))

    in_the_browser(
        at, heading(f"1. Chart, list, both and neither, in the step Sections on {named(at, *first)}"), *to_the_sections(first),
        ["open the picker"], ["add", {"names": [SCATTER]}], ["done"], ["settings of", {"row": 1}], ["read open settings"],
        ["tick", {"label": "Show list"}], ["read open settings"], ["tick", {"label": "Show chart"}], ["read open settings"],
        text("  Now only the list is left, and Alex tries to take it away too:"), ["tick", {"label": "Show list"}], ["read open settings"])
    say("  Neither chart nor list, asked for over GraphQL:")
    before = len(reports_of(alex, *first))
    send_gql("Alex", alex, "CreateReport", unit=unit(*first), report={**metrics_report("Neither", []), "metrics": {
        "daysBack": 30, "sections": [{"chart": "throughput", "showChart": False}]}})
    say(f"      reports of the unit: {before} before, {len(reports_of(alex, *first))} after")

    for where in (first, upper):
        in_the_browser(at, heading(f"2. Which charts of {named(at, *where)} offer a list, and what a new list starts with"),
                       *to_the_sections(where), ["open the picker"], ["add every one"], ["done"], ["walk lists"])

    for where in (first, upper):
        listed = [chart["key"] for chart in templates_of(at, where) if chart["columns"]]
        sections = [{"chart": chart, "list": a_list(["id", "name"], "id")} for chart in listed]
        report = report_of(at, where, "Every list", sections)
        window = read_report(at, where, report)["metrics"]
        in_the_browser(
            at, heading(f"3. A report on {named(at, *where)} with all {len(listed)} listed charts, each with All items by ID, over "
                        f"{window['from']} to {window['to']}; then View Data of the same charts on the Metrics tab for the same days"),
            ["wait for the history", {"path": f"/levels/{where[0]}/units/{where[1]}/metrics"}], open_report(where, report),
            ["read lists", {"keep": True, "first": 2, "last": 0}],
            ["view data on the tab", {"path": f"/levels/{where[0]}/units/{where[1]}/metrics?startDate={window['from']}&endDate={window['to']}"}])

    orders = [("cycle-time-scatterplot", column) for column in ("name", "cycleTime", "closedDate", points)]
    orders += [("work-item-aging", column) for column in ("sleRisk", "blockedSince", entered, owner)]
    sections = [{"chart": chart, "title": f"{column} {word}", "showChart": False,
                 "list": a_list(["id", column], column, descending)}
                for chart, column in orders for word, descending in (("ascending", False), ("descending", True))]
    for one in sections:
        one["title"] = one["title"].replace(points, "Story Points").replace(owner, "Owner").replace(entered, "Entered")
    report = report_of(at, first, "Orders", sections)
    in_the_browser(at, heading("4. Lists only, ordered by a column of each kind, both ways; each title says by which. '-' is an "
                               "empty cell; a long list shows its first 5 and last 4 rows"),
                   open_report(first, report), ["read lists", {"first": 5, "last": 4}])

    every = next(chart["columns"] for chart in templates_of(at, first) if chart["key"] == "work-item-aging")
    sections = [
        {"chart": "cycle-time-scatterplot", "title": "First 3", "list": a_list(["name", "cycleTime"], "cycleTime", True, 3)},
        {"chart": "cycle-time-scatterplot", "title": "First 500", "showChart": False,
         "list": a_list(["name", "cycleTime"], "cycleTime", True, 500)},
        {"chart": "work-item-aging", "title": "Every column there is", "showChart": False,
         "list": a_list([*every, points, owner, entered], "name")},
    ]
    report = report_of(at, first, "First N", sections)
    in_the_browser(at, heading("5. First 3, First 500, and a list with every column the chart offers"), open_report(first, report),
                   ["read lists", {"first": 4, "last": 0}])
    set_fields(at, connection, lambda held: [field for field in held if field["displayName"] != "Entered"])
    say("\n######## 6. The additional field 'Entered' was deleted over REST. The same report, and one whose list is ordered by it:")
    in_the_browser(at, open_report(first, report), ["read lists", {"first": 2, "last": 0}], ["open Edit report"],
                   ["settings of", {"row": 3}], ["read open settings"])

    change_unit(at, first, forecastFilterRuleSetJson=json.dumps(
        {"conditions": [{"fieldKey": "workitem.type", "operator": "equals", "value": "User Story"}]}))
    refresh(at, first, app)
    report = report_of(at, first, "Filtered", [
        {"chart": "throughput", "title": "All", "list": a_list(["id", "type"], "id", first=3)},
        {"chart": "throughput", "title": "Filtered", "settings": {"filtered": True}, "list": a_list(["id", "type"], "id", first=3)}])
    in_the_browser(at, heading("7. The forecast filter was set to 'type equals User Story'; all and filtered Throughput beside each other"),
                   open_report(first, report), ["read drawn"], ["read lists", {"first": 3, "last": 0}])
    say("  An empty list otherwise: see 'Blocked Over Time' of level 2 in parts 3 and 8, where there is one.")

    say("\n######## 8. A reader who may open less. Sam gets the right to read one unit only, and opens the reports 'Every list'")
    for where in (first, upper):
        at.let_sam_read(*where)
        report = next(one["id"] for one in reports_of(alex, *where) if one["name"] == "Every list")
        in_the_browser(at, text(f"  Sam may read {named(at, *where)} only:"), open_report(where, report, who="Sam"),
                       ["read lists", {"who": "Sam", "first": 1, "last": 0}])
        at.take_away("Sam", *where)

    sections = [{"chart": "cycle-time-scatterplot", "title": "A short list", "list": a_list(["id", "name", owner], "id", first=3)},
                {"chart": "arrivals", "title": "A long list", "list": a_list(["id", "name", "state", owner], "id")}]
    report = report_of(at, first, "On paper", sections, days=90)
    in_the_browser(at, heading("9. The PDF of a report with a short and a long list, both with the column Owner"),
                   open_report(first, report), ["read lists", {"first": 2, "last": 1}],
                   ["make the PDF", {"path": print_path((*first, report)), "ends": True}])


# ---------------------------------------------------------------------------------------------------------------- starts

STARTS = ("Daily", "Are we predictable?", "How are we doing?", "Empty")


def topic_starts(app):
    at = prepared(app)
    first, upper, _ = plain_units(at)
    for where in (first, upper):
        steps = [heading(f"1. 'Start from' on {named(at, *where)}: each choice, then what the step Start and the step Sections hold")]
        for start in STARTS:
            steps += [text(f"  {start}:"), ["open the wizard", {"path": path_of(*where)}], ["choose the type", {"title": "Metrics"}],
                      ["next"], ["start from", {"name": start}], ["read the dialog"], ["next"], ["read the sections"],
                      *([["open the picker"], ["add", {"names": ["Completed"]}], ["done"],
                         ["type the name", {"name": "Started empty"}]] if start == "Empty" else [["read every setting"]]),
                      ["press", {"button": "Create"}]]
        in_the_browser(at, *steps)
        show = [heading(f"2. The reports made from them on {named(at, *where)}, opened")]
        for report in reports_of(at.keys["Alex"], *where):
            show += [text(f"  report {report['id']}, {report['name']!r}:"), open_report(where, report["id"]),
                     ["read drawn"], ["read lists", {"first": 2, "last": 0}]]
        in_the_browser(at, *show)

    in_the_browser(
        at, heading(f"3. A choice changed after Alex edited something, on {named(at, *first)}"),
        ["open the wizard", {"path": path_of(*first)}], ["choose the type", {"title": "Metrics"}], ["next"],
        ["start from", {"name": "Daily"}], ["type the days", {"days": 12}], ["next"], ["type the name", {"name": "My own name"}],
        ["click", {"button": "Remove Blocked Over Time"}], ["read the sections"],
        text("  Alex goes back and picks another start:"), ["back"], ["start from", {"name": "Are we predictable?"}],
        ["read the dialog"], ["next"], ["read the sections"],
        text("  and then Empty:"), ["back"], ["start from", {"name": "Empty"}], ["read the dialog"], ["next"], ["read the sections"],
        ["press", {"button": "Cancel"}], heading("4. The first step after Type for Then & Now"),
        ["open the wizard", {"path": path_of(*first)}], ["read the types"], ["next"], ["read the dialog"])


# --------------------------------------------------------------------------------------------------------------- several

def outcomes(at):
    for where in plain_units(at):
        held = [(report["id"], report["name"]) for report in reports_of(at.keys["Alex"], *where)]
        say(f"    reports of {named(at, *where)}: {held}")


def several_in_the_wizard(at, units, name, *between, who="Alex"):
    """The wizard for several units up to Create: the start, what the step Sections offers, the units."""
    steps = [["open the wizard", {"path": "/reports"}], ["choose the type", {"title": "Metrics"}], ["next"], ["read the dialog"],
             ["start from", {"name": "How are we doing?"}], ["next"], ["read the sections"], ["read every setting"],
             ["open the picker"], ["read the picker"], ["done"], ["type the name", {"name": name}], ["next"],
             *[["click a box", {"label": at.units[level][number]}] for level, number in units], ["read the dialog"], *between,
             ["press", {"button": f"Create {len(units)} reports"}], ["read the dialog"]]
    return [[verb, {**(more[0] if more else {}), "who": who}] for verb, *more in steps]


def open_each(at, units, name):
    for where in units:
        for report in reports_of(at.keys["Alex"], *where):
            if report["name"] == name:
                in_the_browser(at, text(f"  the report of {named(at, *where)}:"), open_report(where, report["id"]),
                               ["read lists", {"first": 2, "last": 0}])


def topic_several(app):
    at = prepared(app)
    units = plain_units(at)
    first, upper, _ = units
    alex = at.keys["Alex"]
    another = next((1, number) for number in at.units[1] if (1, number) != first and (1, number) not in at.shared)
    at.let_write("Sam", *first)
    at.let_write("Sam", *another)
    in_the_browser(at, heading("1. Sam, who may change two units of level 1 and nothing else: several units of one level"),
                   *several_in_the_wizard(at, [first, another], "Two of one level", who="Sam"))
    open_each(at, [first, another], "Two of one level")

    in_the_browser(at, heading("2. Alex, who may change every unit: units of three levels"),
                   *several_in_the_wizard(at, units, "Three levels"))
    outcomes(at)
    open_each(at, units, "Three levels")

    at.let_write("Sam", *upper)
    say("\n######## 3. Sam also gets the right to change one unit of level 2, picks it and one of level 1, and before Sam presses "
        "Create, that right is taken away again")
    in_the_browser(at, *several_in_the_wizard(at, [first, upper], "One refused",
                                              ["take a right away", {"path": at.member_path(*upper)}], who="Sam"))
    outcomes(at)

    say("\n######## 4. The same over GraphQL: Sam asks for two units, one of which Sam may not change")
    send_gql("Sam", at.keys["Sam"], "CreateReports", units=[unit(*first), unit(*upper)],
             report=metrics_report("Over GraphQL", ["throughput"]))
    say("  and Alex asks for a chart one of the picked units does not have:")
    send_gql("Alex", alex, "CreateReports", units=[unit(*first), unit(*upper)],
             report=metrics_report("Not everywhere", ["feature-size-process-behaviour"]))
    outcomes(at)


# ------------------------------------------------------------------------------------------------------- before settings

# The last commit before a section of a metrics report could be set.
BEFORE_SETTINGS = "0e197032f^"


def topic_before_settings(app):
    say(f"(building the server and the pages of commit {BEFORE_SETTINGS}, the last one before sections could be set)")
    source = f"{app.folder}/before-server"
    tl.export(BEFORE_SETTINGS, source, "Lighthouse.Backend")
    tl.build(f"{source}/Lighthouse.Backend", from_nothing=True)
    app.binaries = f"{source}/Lighthouse.Backend/Lighthouse.Backend/bin/Debug/net11.0/linux-x64"
    app.use_pages(tl.pages_of(BEFORE_SETTINGS, app.folder))
    at = prepared(app)
    where = plain_units(at)[0]
    report = create(at, where, metrics_report("Made before", ["throughput", "cycle-time-scatterplot", "work-item-aging"]))
    row = raw_row(app, report)
    in_the_browser(at, heading(f"1. The version before shows the report it just created on {named(at, *where)}"),
                   open_report(where, report), ["read the charts"])
    app.stop()
    app.binaries = tl.APP
    app.use_pages(f"{tl.SERVER}/wwwroot")
    app.start(sign_in=True)
    say("\nThe version before was stopped and the current one started on the same database.")
    in_the_browser(at, heading("2. The current version shows the same report"), open_report(where, report), ["read the charts"],
                   text("  Alex opens Edit report and presses Save without changing anything:"), ["open Edit report"],
                   ["read the sections"], ["press", {"button": "Save"}], ["load the page again"], ["read the charts"])
    say(f"    the stored name, type, metrics and content are {'the same text' if raw_row(app, report) == row else 'NOT the same text'} "
        "as when the version before stored them")
    show_row(app, report)


TOPICS = {"settings": topic_settings, "lists": topic_lists, "starts": topic_starts, "several": topic_several,
          "before-settings": topic_before_settings}
