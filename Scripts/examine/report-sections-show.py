"""Works with the sections, the numbers and the notes choice of Then & Now reports on a real, throwaway Lighthouse and
prints what a person does, what the page then shows, what a real PDF of the report says and what is stored.

Usage: report-sections-show <topic>
  numbers     the boxes of a new report as its wizard opens; a metric left without a number; reports with one, some and all
              numbers of each metric, on the page and in the PDF, Arrivals with Total, with Per day and with both; a number
              hidden, saved and shown again
  summary     the header of a report and its line about numbers that are not shown, on the page and in the PDF, for a
              hidden number that got worse, for none that did, for a metric switched off, and when nothing else compares
  order       moving sections with the mouse, then with the keyboard alone: the order, where the keyboard is, the text for
              screen readers and the greyed out buttons after each move; the order on the page and in the PDF; a section
              hidden and shown again
  notes       the two boxes about notes; the PDF with names, without, without notes in it and of a report that has none;
              one PDF of several reports; notes that cannot be read, for one report and for several
  before      reports made by the version before this change and opened by this one: their page and PDF on both versions,
              and after a rename; then a report whose row holds things this version does not know
  several     the wizard for several units gone through once, and each report it created
  two-people  two people change the sections, order and notes choice of one report at the same time

It builds the checked-out version, runs it the way a release runs, on its own port with its own database, and removes
everything at the end. It prints what was done and what came back, and judges nothing.
"""
import difflib
import json
import shutil
import sys

import throwaway_lighthouse as tl
from report_requests import (api, day, gql, holds, named, new_report, path_of, plain_units, reports_of, say, unit)
from throwaway_lighthouse import Prepared, ask, must

REPO = sys.argv[1]
TOPIC = sys.argv[2] if len(sys.argv) > 2 else ""
tl.configure(REPO, 5297, "report-sections-show")
# The last commit whose reports had no choice of numbers, order or notes in the PDF.
BEFORE = "5a302a8d2^"

# What the wizard calls the metrics and their numbers, by the names they are stored under.
METRICS = {"cycle-time": "Cycle Time", "throughput": "Throughput", "wip": "WIP", "work-item-age": "Work Item Age",
           "arrivals": "Arrivals"}
NUMBERS = {"cycle-time": {"p95": "95th", "p85": "85th", "p70": "70th", "p50": "50th"},
           "throughput": {"total": "Total", "perDay": "Per day"},
           "wip": {"average": "Average", "median": "Median", "min": "Min", "max": "Max"},
           "work-item-age": {"average": "Average", "median": "Median", "min": "Min", "max": "Max"},
           "arrivals": {"total": "Total", "perDay": "Per day"}}
EVERY_NUMBER = {metric: list(numbers) for metric, numbers in NUMBERS.items()}


def in_the_browser(at, *steps):
    tl.in_a_browser("report-sections-screen.mjs", None, "steps", env={"EXAMINE_DATABASE": at.app.database,
                                                                                   "TMPDIR": at.app.folder},
                    people=at.keys, steps=steps)


def print_path(*reports):
    if len(reports) == 1:
        level, number, report = reports[0]
        return f"/print/levels/{level}/units/{number}/reports/{report}"
    return "/print/reports?reports=" + ",".join("-".join(map(str, one)) for one in reports)


def about_the_pdf():
    say("How the PDF is read: 'the PDF' below is a real PDF file, made by the browser from the print page of the report and "
        "read page by page; '|' starts each of its lines. The Export PDF button hands the same page to the browser's print "
        "dialog. That dialog cannot be used here, so it is counted how often it was asked for, and the text it was given is "
        "compared with the print page. The arrow before a change is a drawing and not part of the text. A line too long for "
        "its column goes on below, so words of two columns can stand in one line of the PDF. On level 1 the demo's units are "
        "named 'Team ...', and the running line puts the word for the level, also 'Team', before the name.")


def choice_of(numbers, notes=None, hidden=()):
    """The sections a wizard sends: every section in its order, with its numbers; the hidden ones are only not shown."""
    fields = {"shownMetricKeys": [metric for metric in numbers if metric not in hidden],
              "sections": [{"id": metric, "metricSettings": {"numbers": chosen}} for metric, chosen in numbers.items()]}
    return {**fields, **({"notesInPdf": notes} if notes else {})}


def create(at, where, name, choice):
    level, number = where
    answer = gql(at.keys["Alex"], "CreateReport", unit=unit(level, number), report={
        "templateKey": "then-and-now", "name": name, **choice,
        "thenAndNow": {"thenEndDate": day(tl.now()[:10], -30), "thenLengthDays": 30}})
    made = json.loads(answer["body"])["data"]["createReport"]
    if not made["report"]:
        raise SystemExit(f"preparing the instance failed, creating a report: {answer['body']}")
    return made["report"]["id"]


def row(app, report):
    name, shown, payload = app.sql('SELECT "Name", "ShownMetricKeysJson", "TemplatePayloadJson" FROM "Reports" WHERE "Id"=?',
                                   (report,))[0]
    return name, json.loads(shown), json.loads(payload)


def store_payload(app, report, payload, shown=None):
    app.sql('UPDATE "Reports" SET "TemplatePayloadJson"=? WHERE "Id"=?', (json.dumps(payload), report))
    if shown is not None:
        app.sql('UPDATE "Reports" SET "ShownMetricKeysJson"=? WHERE "Id"=?', (json.dumps(shown), report))


def show_row(app, report, what="stored in the database"):
    name, shown, payload = row(app, report)
    say(f"    {what}, report {report}: name {name!r}")
    say(f"      metrics shown: {json.dumps(shown)}")
    if "sections" not in payload:
        say("      sections: nothing is stored")
    for section in payload.get("sections", []):
        say(f"      section {json.dumps(section, ensure_ascii=False)}")
    say(f"      notes in the PDF: {json.dumps(payload['notesInPdf']) if 'notesInPdf' in payload else 'nothing is stored'}")


def then_values(app, report, metric):
    held = row(app, report)[2]["captures"][metric]
    return ", ".join(f"{label} {held[number]['value']}" for number, label in NUMBERS[metric].items())


def read_report(at, where, report):
    answer = gql(at.keys["Alex"], "Report", level=where[0], number=where[1], id=report)
    return json.loads(answer["body"])["data"]["unit"]["report"]["report"]


# --------------------------------------------------------------------------------------------------------------- numbers

def clicks(numbers_wanted, ticked_now):
    """The clicks that turn the ticked numbers of each section into the wanted ones, the new ones first."""
    for metric, wanted in numbers_wanted.items():
        for number, label in NUMBERS[metric].items():
            if number in wanted and number not in ticked_now[metric]:
                yield ["click a box", {"section": METRICS[metric], "number": label}]
        for number, label in NUMBERS[metric].items():
            if number not in wanted and number in ticked_now[metric]:
                yield ["click a box", {"section": METRICS[metric], "number": label}]


STARTING = {"cycle-time": ["p85", "p50"], "throughput": ["total", "perDay"], "wip": ["median", "max"],
            "work-item-age": ["median", "max"], "arrivals": ["total", "perDay"]}


def on_the_page_and_in_the_pdf(where, report):
    return [["open the report", {"path": path_of(*where, report)}], ["say", {"text": "    The page:"}], ["read the report"],
            ["say", {"text": "    The PDF:"}], ["make the PDF", {"path": print_path((*where, report))}]]


def topic_numbers(app):
    at = Prepared(app)
    holds(at)
    about_the_pdf()
    where = plain_units(at)[0]
    say(f"Everything here happens on {named(at, *where)}.")
    one = {"cycle-time": ["p95"], "throughput": ["perDay"], "wip": ["average"], "work-item-age": ["min"], "arrivals": ["total"]}
    some = {"cycle-time": ["p95", "p70"], "throughput": ["total"], "wip": ["average", "min", "max"],
            "work-item-age": ["median", "min"], "arrivals": ["perDay"]}
    say("\n######## 1. Alex opens Create Report and goes to the step Sections. Nothing was clicked there yet:")
    in_the_browser(
        at, ["start a new report", {"path": path_of(*where)}], ["read the boxes"],
        ["say", {"text": "\n######## 2. A metric without a number. Alex unticks Median and Max of WIP:"}],
        ["click a box", {"section": "WIP", "number": "Median"}], ["click a box", {"section": "WIP", "number": "Max"}],
        ["read the boxes"], ["say", {"text": "  Alex unticks WIP itself:"}], ["click a box", {"section": "WIP"}],
        ["read the boxes"], ["say", {"text": "  Alex ticks WIP again:"}], ["click a box", {"section": "WIP"}],
        ["read the boxes"],
        ["say", {"text": "  The same for Arrivals, after Average of WIP was ticked. Alex unticks Total and Per day:"}],
        ["click a box", {"section": "WIP", "number": "Average"}], ["click a box", {"section": "Arrivals", "number": "Total"}],
        ["click a box", {"section": "Arrivals", "number": "Per day"}], ["read the boxes"],
        ["say", {"text": "\n######## 3. One number of each metric, Arrivals with Total only. Alex opens the wizard afresh and "
                         "leaves these boxes ticked:"}],
        ["start a new report", {"path": path_of(*where)}], *clicks(one, STARTING), ["type the name", {"name": "One number each"}],
        ["read the boxes"], ["press", {"button": "Create"}])
    report = next(held["id"] for held in reports_of(at.keys["Alex"], *where) if held["name"] == "One number each")
    in_the_browser(at, *on_the_page_and_in_the_pdf(where, report), ["press Export PDF"])

    say("\n######## 4. Some numbers of each metric, Arrivals with Per day only. The report was created with the request the "
        f"page sends, asking for {json.dumps(some)}")
    in_the_browser(at, *on_the_page_and_in_the_pdf(where, create(at, where, "Some numbers", choice_of(some))))
    say("\n######## 5. All numbers of each metric, Arrivals with Total and Per day, created the same way")
    report = create(at, where, "All numbers", choice_of(EVERY_NUMBER))
    in_the_browser(at, *on_the_page_and_in_the_pdf(where, report))

    say("\n######## 6. In that last report Alex hides Average of WIP, saves, and later shows it again")
    say(f"    the Then values of WIP stored before: {then_values(app, report, 'wip')}")
    average = ["click a box", {"section": "WIP", "number": "Average"}]
    only_wip = ["read the report", {"only": "WIP"}]
    in_the_browser(at, ["open the report", {"path": path_of(*where, report)}], only_wip, ["open Edit report"], average,
                   ["press", {"button": "Save"}], only_wip)
    say(f"    the Then values of WIP stored while it is hidden: {then_values(app, report, 'wip')}")
    in_the_browser(at, ["open the report", {"path": path_of(*where, report)}], ["open Edit report"],
                   ["read the boxes"], average, ["press", {"button": "Save"}], only_wip)
    say(f"    the Then values of WIP stored afterwards: {then_values(app, report, 'wip')}")


# --------------------------------------------------------------------------------------------------------------- summary

def shown_as(value):
    return "no value" if value is None else f"{value:.2f}".rstrip("0").rstrip(".")


def set_then(app, at, where, report, changes):
    """Rewrites the frozen Then values so that Now is better, worse or the same by a known amount, then prints both."""
    now_values = {metric["key"]: {held["number"]: held["value"] for held in metric["atNow"]}
                  for metric in read_report(at, where, report)["thenAndNow"]["metrics"]}
    _, _, payload = row(app, report)
    for metric, numbers in changes.items():
        for number, plus in numbers.items():
            if plus is None:
                payload["captures"][metric].pop(number)
            else:
                payload["captures"][metric][number] = {"value": now_values[metric][number] + plus, "sampleSize": 30,
                                                       "absentReason": None}
    store_payload(app, report, payload)
    held = read_report(at, where, report)
    chosen = {section["id"]: section["metricSettings"]["numbers"] for section in held["sections"]}
    for metric in held["thenAndNow"]["metrics"]:
        name = metric["key"]
        now = {one["number"]: one["value"] for one in metric["atNow"]}
        then = {one["number"]: one["value"] for one in metric["atThen"]}
        lines = [f"{label} {shown_as(then.get(number))} -> {shown_as(now[number])}"
                 f"{'' if number in chosen[name] else ' (not chosen)'}" for number, label in NUMBERS[name].items()]
        say(f"    {METRICS[name]}{'' if name in held['shownMetricKeys'] else ' (switched off as a whole)'}, Then -> Now: "
            f"{', '.join(lines)}")


def topic_summary(app):
    at = Prepared(app)
    holds(at)
    about_the_pdf()
    where = plain_units(at)[0]
    say(f"Everything here happens on {named(at, *where)}. To have numbers that got better or worse, the frozen Then values of "
        "each report were changed directly in the database after it was created; Now is what Lighthouse computes. For Cycle "
        "Time, WIP and Work Item Age lower is better, for Throughput higher. 'Not chosen' is a number whose box is not "
        "ticked in the wizard.")
    better, worse, same = 3, -1, 0
    chosen = {**STARTING, "throughput": ["total"], "arrivals": ["total"]}
    steady = {"throughput": {"total": same, "perDay": same}, "work-item-age": {number: same for number in NUMBERS["work-item-age"]}}

    numbered = iter(range(1, 10))

    def case(title, choice, changes, then=()):
        number = next(numbered)
        say(f"\n######## {number}. {title}")
        report = create(at, where, f"Report {number}", choice)
        set_then(app, at, where, report, changes)
        in_the_browser(at, *on_the_page_and_in_the_pdf(where, report), *then)

    mixed = {**steady, "cycle-time": {"p95": worse, "p70": worse, "p85": better, "p50": better},
             "wip": {"average": better, "min": better, "median": worse, "max": worse}}
    case("Set up so that hidden numbers of Cycle Time get worse and its shown ones better, and for WIP the other way round",
         choice_of(chosen), mixed,
         [["say", {"text": "  Alex edits that report and ticks 95th and 70th too. The page then:"}], ["open Edit report"],
          ["click a box", {"section": "Cycle Time", "number": "95th"}],
          ["click a box", {"section": "Cycle Time", "number": "70th"}], ["press", {"button": "Save"}], ["read the report"]])
    case("Set up so that no hidden number gets worse", choice_of(chosen),
         {**steady, "cycle-time": {"p95": better, "p70": same, "p85": worse, "p50": worse},
          "wip": {"average": same, "min": better, "median": worse, "max": same}})
    case("Set up so that all numbers of WIP get worse, and WIP is switched off as a whole", choice_of(chosen, hidden=["wip"]),
         {**steady, "cycle-time": {number: better for number in NUMBERS["cycle-time"]},
          "wip": {number: worse for number in NUMBERS["wip"]}})
    case("Set up so that nothing shown can be compared and a hidden number gets worse: only Cycle Time is shown, and Then has "
         "no value for its two shown numbers",
         choice_of(chosen, hidden=["throughput", "wip", "work-item-age", "arrivals"]),
         {"cycle-time": {"p95": worse, "p70": same, "p85": None, "p50": None}})


# ----------------------------------------------------------------------------------------------------------------- order

def topic_order(app):
    at = Prepared(app)
    holds(at)
    about_the_pdf()
    where = plain_units(at)[0]
    report = create(at, where, "To be ordered", choice_of(STARTING))
    say(f"Report {report} on {named(at, *where)}, created with every section in the order of a new report. "
        "'The text for screen readers' below is what the page puts in its status region, which a screen reader speaks when it "
        "changes; no screen reader ran here.")
    edit = ["open Edit report"]
    arrivals = ["click a box", {"section": "Arrivals"}]
    page = [["say", {"text": "    The page:"}], ["read the report"]]
    pdf = [["say", {"text": "    The PDF:"}], ["make the PDF", {"path": print_path((*where, report))}]]
    in_the_browser(
        at, ["open the report", {"path": path_of(*where, report)}],
        ["say", {"text": "\n######## 1. With the mouse. Alex opens Edit report:"}], edit, ["read the boxes"],
        *[["move with the mouse", {"section": section, "way": way}] for section, way in
          (("WIP", "up"), ("WIP", "up"), ("Work Item Age", "down"), ("Throughput", "down"))],
        ["press", {"button": "Save"}], *page, *pdf, ["press Export PDF"],
        ["say", {"text": "\n######## 2. With the keyboard alone: only the keys named below are pressed. Alex takes Arrivals to "
                         "the top and one step back, and Throughput to the end"}],
        ["load the page again"], ["tab to", {"name": "Edit report"}], ["open Edit report with the key", {"key": "Enter"}],
        ["tab to", {"name": "Move Arrivals up"}], ["move with the key", {"key": "Enter"}],
        ["move with the key", {"key": "Enter"}], ["move with the key", {"key": "Space"}],
        ["tab to", {"name": "Move Throughput down"}], ["move with the key", {"key": "Space"}],
        ["tab to", {"name": "Save"}], ["save with the key", {"key": "Enter"}], *page)
    show_row(app, report)
    in_the_browser(
        at, ["say", {"text": "\n######## 3. Alex hides Arrivals, saves, and later shows it again"}],
        ["open the report", {"path": path_of(*where, report)}], edit, arrivals, ["read the boxes"],
        ["press", {"button": "Save"}], *page, *pdf, ["say", {"text": "  Later:"}], ["load the page again"], edit,
        ["read the boxes"], arrivals, ["press", {"button": "Save"}], *page, *pdf)


# ----------------------------------------------------------------------------------------------------------------- notes

def topic_notes(app):
    at = Prepared(app)
    holds(at)
    about_the_pdf()
    first, second, third = plain_units(at)
    at.let_write("Sam", *second)
    short = choice_of({"cycle-time": ["p85"], "wip": ["max"]})
    reports = {}
    for name, where, notes in (("Notes with names", first, "WITH_NAMES"), ("Notes without names", second, "WITHOUT_NAMES"),
                               ("Notes not asked for", third, "NONE"), ("Asked for, but has no notes", first, "WITH_NAMES")):
        reports[name] = (*where, create(at, where, name, {**short, "notesInPdf": notes}))
    noted = list(reports)[:3]
    app.stop()
    app.start(sign_in=False)
    for name in noted:
        must(ask(None, api(*reports[name], "/notes"), "POST", {"text": f"Written while sign-in was off ({name})"}), "adding a note")
    app.stop()
    app.start(sign_in=True)
    for name in noted:
        must(ask(at.keys["Alex"], api(*reports[name], "/notes"), "POST", {"text": f"By Alex ({name}).\nA second line."}), "adding a note")
    by_sam = must(ask(at.keys["Sam"], api(*reports["Notes without names"], "/notes"), "POST", {"text": "By Sam"}), "adding a note")
    must(ask(at.keys["Sam"], api(*reports["Notes without names"], f"/notes/{by_sam['id']}"), "PUT", {"text": "By Sam, changed later"}),
         "changing a note")
    app.sql("""UPDATE "ReportNotes" SET "CreatedAt"='2026-11-05 10:00:00' WHERE "AuthorDisplayName" IS NULL""")
    say("Four reports, each showing one number of Cycle Time and one of WIP:")
    for name, (level, number, report) in reports.items():
        held = must(ask(at.keys["Alex"], api(level, number, report, "/notes")), "reading the notes")
        say(f"  {name!r}, report {report} on {named(at, level, number)}. Its notes over REST, newest first: "
            f"{[(note['text'], note['createdOn'], note.get('lastEditedOn'), note.get('authorDisplayName')) for note in held]}")
    say("  Each note is (text, day, day of the last change, author). The oldest were written while sign-in was off, so nobody "
        "is known as their author; their day was moved back in the database.")

    include, names = ["click a box", {"label": "Include notes in the PDF"}], ["click a box", {"label": "With author names"}]
    in_the_browser(
        at, ["say", {"text": "\n######## 1. The two boxes. A new report, nothing clicked yet:"}],
        ["start a new report", {"path": path_of(*first)}], ["read the boxes"],
        ["say", {"text": "  after a click on 'Include notes in the PDF':"}], include, ["read the boxes"],
        ["say", {"text": "  after a click on 'With author names':"}], names, ["read the boxes"],
        ["say", {"text": "  after another click on 'Include notes in the PDF':"}], include, ["read the boxes"],
        ["say", {"text": "  and after one more on it:"}], include, ["read the boxes"])
    say("\n######## 2. The PDF of each of the four reports")
    for name, where in reports.items():
        say(f"\n  {name!r}")
        in_the_browser(at, ["open the report", {"path": path_of(*where)}], ["make the PDF", {"path": print_path(where)}],
                       ["press Export PDF"])

    several = list(reports.values())
    pick = ["pick reports", {"names": list(reports)}]
    export = ["press Export PDF", {"button": f"Export PDF ({len(several)})"}]
    say("\n######## 3. One PDF of the four reports, ticked on the page of all reports")
    in_the_browser(at, pick, ["make the PDF", {"path": print_path(*several)}], export)

    of_the_first = reports["Notes with names"]
    say("\n######## 4. The notes cannot be read while the PDF is made. Only the question for the notes is disturbed, in the "
        "browser; everything else works")
    for how in ("answers 500", "breaks the connection", "answers after 5 seconds", "never answers"):
        say(f"\n  'Notes with names'; the server {how} when the notes are asked for. Alex presses Export PDF:")
        steps = [["open the report", {"path": path_of(*of_the_first)}], ["disturb", {"query": "ReportNotes", "how": how}],
                 ["press Export PDF"]]
        if how == "answers 500":
            steps += [["say", {"text": "    The notes can be read again, and Alex presses Retry in the message:"}], ["disturb"],
                      ["press in the message", {"button": "Retry"}], ["wait for the export"]]
        in_the_browser(at, *steps)
    say("\n  'Notes not asked for'; the server answers 500 when the notes are asked for. Alex presses Export PDF:")
    in_the_browser(at, ["open the report", {"path": path_of(*reports["Notes not asked for"])}],
                   ["disturb", {"query": "ReportNotes", "how": "answers 500"}], ["press Export PDF"])
    say("\n  The four reports as one PDF; the server answers 500 for the notes of 'Notes without names' only:")
    failing = ["disturb", {"query": "ReportNotes", "how": "answers 500", "report": reports["Notes without names"][2]}]
    in_the_browser(at, pick, failing, export,
                   ["say", {"text": "    Alex presses Leave it out:"}], ["press in the message", {"button": "Leave it out"}],
                   ["wait for the export"])


# ---------------------------------------------------------------------------------------------------------------- before

def changed_lines(first, second):
    """The lines taken away and added on the way from one text to the other; a line that moved counts as both."""
    return [line for line in difflib.unified_diff(first, second, lineterm="", n=0)
            if line[:1] in "+-" and line[:3] not in ("+++", "---")]


def show_differences(first, second):
    say("  Compared with what the version before this change showed at first (- only then, + only now, order counts):")
    for kind in ("page", "PDF"):
        say(f"    {kind}, {len(first[kind])} and {len(second[kind])} lines: {changed_lines(first[kind], second[kind]) or 'none differ'}")


def show_row_differences(before, after, what):
    first, second = ({"metrics shown": shown, **payload} for _, shown, payload in (before, after))
    differing = [name for name in sorted(set(first) | set(second)) if first.get(name) != second.get(name)]
    say(f"    parts of the stored report, its name aside, that differ from {what}: {differing or 'none'} (compared: {', '.join(second)})")


def topic_before(app):
    say(f"(building the server and the pages of commit {BEFORE}, the last one from before this change)")
    source = f"{app.folder}/before-server"
    tl.export(BEFORE, source, "Lighthouse.Backend")
    tl.build(f"{source}/Lighthouse.Backend", from_nothing=True)
    app.binaries = f"{source}/Lighthouse.Backend/Lighthouse.Backend/bin/Debug/net11.0/linux-x64"
    app.use_pages(tl.pages_of(BEFORE, app.folder))
    at = Prepared(app)
    holds(at)
    about_the_pdf()
    alex = at.keys["Alex"]
    where = plain_units(at)[0]
    old = {"All metrics": new_report(alex, *where, "All metrics", days=30, all_metrics=True)["id"]}
    old["Only WIP and Cycle Time"] = must(ask(alex, api(*where), "POST", {
        "templateKey": "then-and-now", "name": "Only WIP and Cycle Time", "shownMetricKeys": ["wip", "cycle-time"],
        "thenAndNow": {"thenEndDate": day(tl.now()[:10], -30), "thenLengthDays": 30}}), "creating a report")["id"]
    for report in old.values():
        must(ask(alex, api(*where, report, "/notes"), "POST", {"text": "A note from before"}), "adding a note")
    say(f"The version before this change ran first. With it, Alex created two reports with a note each on {named(at, *where)}: "
        f"{old}.")
    rows = {report: row(app, report) for report in old.values()}
    kept = {}

    def look(which, report, *more):
        file = f"{app.folder}/texts-{len(kept)}-{which}-{report}.json"
        in_the_browser(at, *on_the_page_and_in_the_pdf(where, report), ["keep the texts", {"file": file}], *more)
        with open(file) as texts:
            kept.setdefault(report, []).append(json.load(texts))

    for name, report in old.items():
        say(f"\n######## The version before this change shows {name!r}")
        look("before", report)
    app.stop()
    app.binaries = tl.APP
    app.use_pages(f"{tl.SERVER}/wwwroot")
    app.start(sign_in=True)
    say("\nThe version before was stopped and the current one started on the same database.")
    for name, report in old.items():
        say(f"\n######## The current version shows {name!r}")
        look("now", report)
        show_differences(*kept[report])
        show_row(app, report)
        renamed = f"{name}, renamed"
        say(f"  Alex opens Edit report, changes only the name to {renamed!r} and presses Save:")
        in_the_browser(at, ["open the report", {"path": path_of(*where, report)}], ["open Edit report"], ["read the boxes"],
                       ["type the name", {"name": renamed}], ["press", {"button": "Save"}])
        show_row(app, report)
        show_row_differences(rows[report], row(app, report), "what the version before this change left")
        say("  The report opened again:")
        look("renamed", report)
        show_differences(kept[report][0], kept[report][-1])

    say("\n######## A report that a later version saved. No such version exists, so a report of this version was changed in the "
        "database: a number 'p99' and a setting 'chart' in the section of Cycle Time, a metric 'flow-efficiency', a section of "
        "another kind, a notes choice 'with-initials' and a member of its own")
    later = create(at, where, "From a later version", choice_of(STARTING, "WITH_NAMES"))
    must(ask(alex, api(*where, later, "/notes"), "POST", {"text": "A note of this report"}), "adding a note")
    _, shown, payload = row(app, later)
    payload["sections"][0]["settings"] = {"numbers": ["p99", "p85"], "chart": "histogram"}
    payload["sections"][1:1] = [{"id": "flow-efficiency", "kind": "metric", "settings": {"numbers": ["average"]}},
                                {"id": "a-text", "kind": "text", "settings": {"text": "Written later"}}]
    payload["captures"]["flow-efficiency"] = {"average": {"value": 40, "sampleSize": 30, "absentReason": None}}
    payload.update(notesInPdf="with-initials", ofALaterVersion={"any": ["thing"]})
    store_payload(app, later, payload, [*shown, "flow-efficiency"])
    show_row(app, later, "stored before it is opened")
    before = row(app, later)
    in_the_browser(at, *on_the_page_and_in_the_pdf(where, later),
                   ["say", {"text": "  Alex opens Edit report, changes only the name and presses Save:"}], ["open Edit report"],
                   ["read the boxes"], ["type the name", {"name": "Renamed here"}], ["press", {"button": "Save"}],
                   ["read the report"])
    show_row(app, later, "stored after the rename")
    show_row_differences(before, row(app, later), "before the rename")
    in_the_browser(at, ["say", {"text": "  Alex opens Edit report again, ticks 95th of Cycle Time and moves WIP up:"}],
                   ["open the report", {"path": path_of(*where, later)}], ["open Edit report"],
                   ["click a box", {"section": "Cycle Time", "number": "95th"}],
                   ["move with the mouse", {"section": "WIP", "way": "up"}], ["press", {"button": "Save"}])
    show_row(app, later, "stored after that")


# --------------------------------------------------------------------------------------------------------------- several

def topic_several(app):
    at = Prepared(app)
    holds(at)
    units = plain_units(at)
    say(f"Alex creates one report for three units: {'; '.join(named(at, *where) for where in units)}")
    in_the_browser(
        at, ["say", {"text": "\n######## 1. Alex opens Create reports on the page of all reports. The step Sections, nothing clicked:"}],
        ["start a new report", {"path": "/reports"}], ["read the boxes"],
        ["say", {"text": "  Alex unticks Throughput, chooses 95th instead of 85th of Cycle Time and Total only of Arrivals, "
                         "moves Arrivals up twice, includes the notes without author names and types a name:"}],
        ["click a box", {"section": "Throughput"}], ["click a box", {"section": "Cycle Time", "number": "95th"}],
        ["click a box", {"section": "Cycle Time", "number": "85th"}], ["click a box", {"section": "Arrivals", "number": "Per day"}],
        ["move with the mouse", {"section": "Arrivals", "way": "up"}], ["move with the mouse", {"section": "Arrivals", "way": "up"}],
        ["click a box", {"label": "Include notes in the PDF"}], ["click a box", {"label": "With author names"}],
        ["type the name", {"name": "For three units"}], ["read the boxes"], ["go to the units"],
        *[["click a box", {"label": at.units[level][number]}] for level, number in units],
        ["press", {"button": f"Create {len(units)} reports"}], ["read the dialog"])
    say("\n######## 2. Each created report")
    for where in units:
        report = next(held["id"] for held in reports_of(at.keys["Alex"], *where) if held["name"] == "For three units")
        say(f"\n  On {named(at, *where)}")
        show_row(app, report)
        in_the_browser(at, ["open the report", {"path": path_of(*where, report)}], ["say", {"text": "    The page:"}],
                       ["read the report"], ["open Edit report"], ["say", {"text": "    Its boxes in Edit report:"}],
                       ["read the boxes"])


# ------------------------------------------------------------------------------------------------------------ two-people

def topic_two_people(app):
    at = Prepared(app)
    holds(at)
    where = plain_units(at)[0]
    at.let_write("Sam", *where)
    report = create(at, where, "Changed by two", choice_of(STARTING))
    say(f"Sam is Admin of {named(at, *where)}, where report {report} is.")
    show_row(app, report, "stored before")
    path = {"path": path_of(*where, report)}
    in_the_browser(
        at, ["say", {"text": "\n######## 1. Alex and Sam both have Edit report open, each in a browser of their own"}],
        *[step for who in ("Alex", "Sam") for step in (["open the report", {**path, "who": who}], ["open Edit report", {"who": who}])],
        ["say", {"text": "  Alex chooses 95th instead of 85th, moves WIP up, includes the notes, and saves:"}],
        ["click a box", {"section": "Cycle Time", "number": "95th"}], ["click a box", {"section": "Cycle Time", "number": "85th"}],
        ["move with the mouse", {"section": "WIP", "way": "up"}], ["click a box", {"label": "Include notes in the PDF"}],
        ["read the boxes"], ["press", {"button": "Save"}], ["read the row", {"report": report}],
        ["say", {"text": "\n######## 2. Sam, who still has the wizard from before Alex saved, hides Throughput, moves Arrivals up and saves:"}],
        ["click a box", {"section": "Throughput", "who": "Sam"}],
        ["move with the mouse", {"section": "Arrivals", "way": "up", "who": "Sam"}],
        ["press", {"button": "Save", "who": "Sam"}], ["read the boxes", {"who": "Sam"}], ["read the row", {"report": report}],
        ["say", {"text": "  Sam presses Save once more:"}], ["press", {"button": "Save", "who": "Sam"}],
        ["read the boxes", {"who": "Sam"}], ["read the row", {"report": report}],
        ["say", {"text": "\n######## 3. Sam cancels, loads the page again and opens Edit report:"}],
        ["press", {"button": "Cancel", "who": "Sam"}], ["load the page again", {"who": "Sam"}],
        ["read the report", {"who": "Sam"}], ["open Edit report", {"who": "Sam"}], ["read the boxes", {"who": "Sam"}],
        ["say", {"text": "  Now Sam hides Throughput and moves Arrivals up again, and saves:"}],
        ["click a box", {"section": "Throughput", "who": "Sam"}],
        ["move with the mouse", {"section": "Arrivals", "way": "up", "who": "Sam"}],
        ["press", {"button": "Save", "who": "Sam"}], ["read the row", {"report": report}])
    show_row(app, report, "stored at the end")


TOPICS = {"numbers": topic_numbers, "summary": topic_summary, "order": topic_order, "notes": topic_notes,
          "before": topic_before, "several": topic_several, "two-people": topic_two_people}

if __name__ == "__main__":
    if TOPIC in TOPICS and not shutil.which("pdftotext"):
        raise SystemExit("The text of a PDF cannot be read: the program pdftotext is missing. Install the package poppler "
                         "(poppler-utils on Debian and Ubuntu) and run this again.")
    tl.run_topic(TOPICS, TOPIC, __doc__)
