"""Works with reports on a real, throwaway Lighthouse and prints what a user sees and what a caller gets back.

Usage: report-work-show <topic>
  report            a report on each of three levels: its numbers over REST and GraphQL, the text of its page and of its
                    PDF, with the pages from before this change and with the current ones
  refusals          somebody who may not read a unit, or may only read it, opens reports and tries to create, edit and delete
  reasons           every refusal of a change, in the wizard and over GraphQL and REST: the limit of the free version, a
                    start before the kept history, unusable input, an unknown type, and two people editing one report
  notes             adding, changing and deleting notes, on the page and over GraphQL, with REST beside it
  all-reports       the page of all reports and the units its create wizard offers, for four kinds of reader
  runs              creating for several units and removing several reports at once, with refused ones among them, the
                    largest run and one more, and the same without a Premium licence
  slow-report       one report while its answer is held back and while reading it fails
  slow-notes        the notes of a report while their answer is held back and while reading them fails
  slow-all-reports  the page of all reports while its answer is held back and while reading it fails
  final-answers     refusals that asking again cannot change, and a slow answer that arrives after the reader moved on
  rest              every REST address of reports on the version before this change and on the current one, and whether
                    the published description marks it deprecated

It builds the checked-out version, runs it the way a release runs, on its own port with its own database, and removes
everything at the end. It prints what was sent and what came back, and judges nothing.
"""
import datetime
import difflib
import glob
import json
import os
import re
import shutil
import sys

import throwaway_lighthouse as tl
from throwaway_lighthouse import MISSING, Prepared, ask, must, show

REPO = sys.argv[1]
TOPIC = sys.argv[2] if len(sys.argv) > 2 else ""
tl.configure(REPO, 5296, "report-work-show")
# The last commit before reading, changing and listing reports moved to GraphQL.
BEFORE = "ed0734b5e"


def say(text=""):
    """Prints a line, writing a long run of one letter short so that the rest of the line stays readable."""
    tl_say(re.sub(r"(.)\1{59,}", lambda run: f"{run[1] * 10}...({len(run[0])} times '{run[1]}')", text))


tl_say, tl.say = tl.say, say


def pages_documents():
    """The GraphQL operations exactly as the pages send them, read from their sources."""
    texts = []
    for name in sorted(glob.glob(f"{REPO}/Lighthouse.Frontend/src/modules/reports/*.ts")):
        with open(name) as source:
            texts += re.findall(r"graphql\(`(.*?)`\)", source.read(), re.S)
    fragments = {text.split()[1]: text for text in texts if text.split()[0] == "fragment"}
    operations = {}
    for text in texts:
        words = text.split()
        if words[0] == "fragment":
            continue
        used, wanted = [], re.findall(r"\.\.\.(\w+)", text)
        for fragment in wanted:
            used.append(fragments[fragment])
        operations[words[1].split("(")[0]] = "".join([text, *used])
    return operations


DOCUMENTS = pages_documents()


def gql(key, operation, **variables):
    return ask(key, "/api/graphql", "POST",
               {"query": DOCUMENTS[operation], "operationName": operation, "variables": variables})


def send_gql(who, key, operation, **variables):
    answer = gql(key, operation, **variables)
    say(f"    {who} sends GraphQL {operation} {json.dumps(variables)}")
    show("answer", answer, "      ")
    return answer


def send_rest(who, key, method, path, body=None):
    answer = ask(key, path, method, body)
    say(f"    {who} sends REST {method} {path}{'' if body is None else ' ' + json.dumps(body)[:200]}")
    show("answer", answer, "      ")
    return answer


def browser(key, scenario, **details):
    env = {"EXAMINE_DATABASE": details.pop("database")} if "database" in details else None
    tl.in_a_browser("report-work-screen.mjs", key, scenario, env=env, **details)


def path_of(level, number, report=None):
    return f"/levels/{level}/units/{number}/reports" + ("" if report is None else f"/{report}")


def api(level, number, report=None, more=""):
    return tl.rest_path(level, number) + ("" if report is None else f"/{report}") + more


def day(text, plus=0):
    return (datetime.date.fromisoformat(text) + datetime.timedelta(days=plus)).isoformat()


def unit(level, number):
    return {"level": level, "number": number}


def plain_units(at):
    """One unit on each of three levels that shares its number with no other and has reports."""
    taken = [*at.shared, at.without_reports]
    return [next((level, number) for number in at.units[level] if (level, number) not in taken) for level in (1, 2, 3)]


def reports_of(key, level, number):
    return json.loads(ask(key, api(level, number))["body"])["reports"]


def stored(at, level, number, what="Stored now, read by Alex over REST"):
    held = [(report["id"], report["name"]) for report in reports_of(at.keys["Alex"], level, number)]
    say(f"    {what}, level {level} number {number}: {held}")


def templates_of(key, level, number):
    return must(ask(key, api(level, number, more="/templates")), "reading the report types")


def new_report(key, level, number, name, days=14, ended_days_ago=30, all_metrics=False):
    offered = next(t for t in templates_of(key, level, number)["templates"] if t["templateKey"] == "then-and-now")
    keys = [metric["key"] for metric in offered["metrics"]]
    end = (datetime.date.today() - datetime.timedelta(days=ended_days_ago)).isoformat()
    return must(ask(key, api(level, number), "POST", {
        "templateKey": "then-and-now", "name": name, "shownMetricKeys": keys if all_metrics else keys[:1],
        "thenAndNow": {"thenEndDate": end, "thenLengthDays": days}}), "creating a report")


def holds(at):
    say("The instance: the product's own demo data for three levels, two further units that share their number with a unit "
        "on level 1, and reports. Sign-in is on and a Premium licence is stored unless the text says otherwise. Alex may do "
        "everything (system administrator). Sam may do only what is said below.")


def named(at, level, number):
    return f"level {level} number {number} ({at.units[level].get(number, 'no such unit')})"


# ---------------------------------------------------------------------------------------------------------------- report

def numbers_of_rest(report):
    found = {}
    for metric, sides in report["thenAndNow"]["metrics"].items():
        for side, numbers in sides.items():
            for number, held in numbers.items():
                found[f"{metric} {side} {number}"] = (held["value"], held.get("sampleSize"), held.get("absentReason"))
    return found


def numbers_of_graphql(report):
    return {f"{metric['key']} {side} {held['number']}": (held["value"], held["sampleSize"], held["absentReason"])
            for metric in report["thenAndNow"]["metrics"] for side in ("atThen", "atNow") for held in metric[side]}


def both_pages(app, at):
    """The pages built from before this change and the current ones, served in turn by the same server."""
    say(f"(building the pages of commit {BEFORE}, from before this change)")
    earlier = tl.pages_of(BEFORE, app.folder)
    current = f"{app.folder}/current"
    shutil.copytree(f"{app.run}/wwwroot", current)

    def serve(pages):
        app.stop()
        app.use_pages(pages)
        app.start(sign_in=True)

    return [(f"the pages from before this change (commit {BEFORE})", earlier), ("the current pages", current)], serve


def topic_report(app):
    at = Prepared(app)
    holds(at)
    alex = at.keys["Alex"]
    chosen = []
    for level, number in plain_units(at):
        report = new_report(alex, level, number, f"Quarter compared, level {level}", days=90, all_metrics=True)
        chosen.append((level, number, report["id"]))
    say("One report was created on each level with all its metrics: 90 days of Then ending 30 days ago.")
    for level, number, report in chosen:
        say(f"\n######## {named(at, level, number)}, report {report}")
        by_rest = ask(alex, api(level, number, report))
        by_graphql = gql(alex, "Report", level=level, number=number, id=report)
        show(f"REST GET {api(level, number, report)}", by_rest)
        show("GraphQL, the query Report of the pages", by_graphql)
        one = json.loads(by_rest["body"])
        other = json.loads(by_graphql["body"])["data"]["unit"]["report"]["report"]
        first, second = numbers_of_rest(one), numbers_of_graphql(other)
        say("    every number side by side (metric, side, number: value, sample size, why absent) REST | GraphQL")
        for name in sorted(set(first) | set(second)):
            say(f"      {name}: {first.get(name)} | {second.get(name)}")
        differing = [name for name in set(first) | set(second) if first.get(name) != second.get(name)]
        for field in ("name", "templateKey", "createdOn", "shownMetricKeys"):
            if one.get(field) != other.get(field):
                differing.append(f"{field}: {one.get(field)!r} / {other.get(field)!r}")
        for window in ("thenWindow", "nowWindow", "thenRebuildable"):
            if one["thenAndNow"].get(window) != other["thenAndNow"].get(window):
                differing.append(f"{window}: {one['thenAndNow'].get(window)!r} / {other['thenAndNow'].get(window)!r}")
        say(f"    differences between the two: {differing or 'none'}")

    versions, serve = both_pages(app, at)
    seen = []
    for what, pages in versions:
        serve(pages)
        out = f"{app.folder}/texts-{len(seen)}.json"
        browser(alex, "report", out=out,
                reports=[{"label": f"level {level}", "path": path_of(level, number, report)} for level, number, report in chosen])
        with open(out) as texts:
            seen.append(json.load(texts))
    say("\nThe text of each report page in a real browser, and of its PDF. The PDF is read from the hidden print frame that "
        "Export PDF fills and prints: its content is what the print dialog is given, line breaks shown as ' / '. Both "
        "versions of the pages talk to the same current server.")
    for level, _, _ in chosen:
        for kind in ("page", "pdf"):
            say(f"\n== level {level}, {kind}")
            texts = [[line.strip() for line in version[f"level {level}"][kind].splitlines() if line.strip()]
                     for version in seen]
            for (what, _), lines in zip(versions, texts):
                say(f"  with {what} ({len(lines)} lines): {' / '.join(lines)}")
            changed = [line for line in difflib.unified_diff(*texts, lineterm="", n=0) if line[:1] in "+-"
                       and line[:3] not in ("+++", "---")]
            say(f"  lines that differ (- before, + current): {'none' if not changed else ''}")
            for line in changed:
                say(f"    {line}")


# -------------------------------------------------------------------------------------------------------------- refusals

def topic_refusals(app):
    at = Prepared(app)
    holds(at)
    alex, sam = at.keys["Alex"], at.keys["Sam"]
    readable, closed, other = plain_units(at)
    at.let_sam_read(*readable)
    of_closed = reports_of(alex, *closed)[0]["id"]
    say(f"Sam may only read {named(at, *readable)}. Sam has no right on {named(at, *closed)} or any other unit.")
    everyone = ask(alex, "/api/latest/authorization/everyone-signed-in")["body"]
    say(f"The setting that everyone signed in can view everything: {everyone}")

    say("\n== 1. Sam opens three things Sam has no right to know about")
    cases = [("a report that exists on a unit Sam may not read", *closed, of_closed),
             ("a report that does not exist, on the same unit", *closed, MISSING),
             ("a report on a unit that does not exist", closed[0], MISSING, of_closed)]
    answers = []
    for what, level, number, report in cases:
        say(f"  {what}: level {level}, number {number}, report {report}")
        answers.append(gql(sam, "Report", level=level, number=number, id=report))
        show("GraphQL (the query of the report page)", answers[-1])
        say(f"      headers {answers[-1]['headers']}")
        show("REST   ", ask(sam, api(level, number, report)))
    for first, second in ((0, 1), (0, 2)):
        say(f"  GraphQL answer {first + 1} compared with answer {second + 1}:")
        tl.show_differences(answers[first], answers[second])
    say("  The words on the page for each, opened by Sam in a real browser; then, for comparison, a report that does not "
        "exist on the unit Sam may read:")
    browser(sam, "look", wait=8000, pages=[{"label": what, "path": path_of(level, number, report)}
                                          for what, level, number, report in cases]
            + [{"label": "for comparison, missing report on the readable unit", "path": path_of(*readable, MISSING)}])
    say("\n== 1b. The right is taken away while Sam has a page open; then Sam opens a report from it")
    second = plain_units(at)[2]
    at.let_sam_read(*second)
    name = reports_of(alex, *second)[0]["name"]
    say(f"  Sam may read {named(at, *second)} and has its Reports tab open.")
    browser(sam, "right-removed", path=path_of(*second), report=name,
            meanwhile={"what": "Alex takes Sam's right on that unit away", "key": alex, "method": "DELETE",
                       "path": at.member_path(*second)})
    say("\n== 2. What Sam is offered on the pages")
    browser(sam, "look", wait=3000, pages=[
        {"label": "the Reports tab of the unit Sam may read", "path": path_of(*readable)},
        {"label": "a report of that unit", "path": path_of(*readable, reports_of(alex, *readable)[0]["id"])},
        {"label": "the Reports tab of the unit Sam may not read", "path": path_of(*closed)}])

    def tries(level, number):
        report = reports_of(alex, level, number)[0]["id"]
        read = must(ask(alex, api(level, number, report)), "reading a report")
        fields = {"templateKey": "then-and-now", "name": "Made by Sam", "shownMetricKeys": read["shownMetricKeys"],
                  "thenAndNow": {"thenEndDate": day(datetime.date.today().isoformat(), -30), "thenLengthDays": 14}}
        edit = {"name": "Renamed by Sam", "shownMetricKeys": read["shownMetricKeys"],
                "concurrencyToken": read["concurrencyToken"]}
        stored(at, level, number, "Stored before")
        send_gql("Sam", sam, "CreateReport", unit=unit(level, number), report=fields)
        send_rest("Sam", sam, "POST", api(level, number), fields)
        stored(at, level, number)
        send_gql("Sam", sam, "EditReport", unit=unit(level, number), id=report, edit=edit)
        send_rest("Sam", sam, "PUT", api(level, number, report), edit)
        stored(at, level, number)
        send_gql("Sam", sam, "DeleteReport", unit=unit(level, number), id=report)
        send_rest("Sam", sam, "DELETE", api(level, number, report))
        stored(at, level, number)
        return report

    say(f"\n== 3. Sam tries to create, edit and delete on {named(at, *readable)}, which Sam may only read")
    tries(*readable)
    say(f"\n== 4. The same on {named(at, *closed)}, which Sam may not read")
    tries(*closed)
    at.let_write("Sam", *other)
    say(f"\n== 5. Alex makes Sam an Admin of a different unit, {named(at, *other)}. The same on {named(at, *closed)} again")
    report = tries(*closed)
    say(f"  Sam names the unit Sam is Admin of, with the id of the other unit's report {report}:")
    send_gql("Sam", sam, "DeleteReport", unit=unit(*other), id=report)
    stored(at, *closed)


# --------------------------------------------------------------------------------------------------------------- reasons

def topic_reasons(app):
    at = Prepared(app)
    holds(at)
    alex, sam = at.keys["Alex"], at.keys["Sam"]
    target, _, _ = plain_units(at)
    empty = at.without_reports
    offered = templates_of(alex, *target)["templates"]
    metric = next(t for t in offered if t["templateKey"] == "then-and-now")["metrics"][0]["key"]
    today = datetime.date.today().isoformat()

    def fields(name="A report", end=None, days=14, metrics=None, template="then-and-now"):
        return {"templateKey": template, "name": name, "shownMetricKeys": [metric] if metrics is None else metrics,
                "thenAndNow": {"thenEndDate": end or day(today, -30), "thenLengthDays": days}}

    def both(level, number, body):
        send_gql("Alex", alex, "CreateReport", unit=unit(level, number), report=body)
        send_rest("Alex", alex, "POST", api(level, number), body)

    say(f"\n######## 1. A start before the kept history, on {named(at, *target)}")
    earliest = templates_of(alex, *target)["earliestStart"]
    say(f"The unit keeps history from {earliest} (earliestStart). Today is {today}.")
    for what, end in (("Then starts one day before that day", day(earliest, 12)), ("Then starts on that very day", day(earliest, 13))):
        say(f"\n  {what}: 14 days of Then ending {end}")
        browser(alex, "create-report", path=path_of(*target), thenEndsOn=end, thenDays=14, name=what)
        both(*target, fields(name=f"{what}, by request", end=end))
        stored(at, *target)
    later = day(earliest, 30)
    days_kept = (datetime.date.today() - datetime.date.fromisoformat(later)).days
    say(f"\n  The wizard offers a day, and before Create is pressed the unit's kept history gets shorter (from {days_kept} "
        "days back only, changed directly in the database):")
    before = app.sql('SELECT "DoneItemsCutoffDays" FROM "Units" WHERE "LevelId"=? AND "Id"=?', target)[0][0]
    browser(alex, "create-report", path=path_of(*target), thenEndsOn=day(earliest, 13), thenDays=14, name="Too early by now",
            database=app.database, meanwhile={"what": "meanwhile", "key": alex, "method": "SQL", "path":
                                              f'UPDATE "Units" SET "DoneItemsCutoffDays"={days_kept} WHERE "LevelId"={target[0]} AND "Id"={target[1]}'})
    app.sql('UPDATE "Units" SET "DoneItemsCutoffDays"=? WHERE "LevelId"=? AND "Id"=?', (before, *target))

    say("\n######## 2. Unusable input")
    for what, details in (("an empty name", {"name": ""}), ("a name of 300 characters", {"name": "n" * 300}),
                          ("Then of 5 days", {"name": "Short", "thenDays": 5})):
        say(f"\n  In the wizard, {what}:")
        browser(alex, "create-report", path=path_of(*target), **details)
    for what, body in (("an empty name", fields(name="")), ("a name of 300 characters", fields(name="n" * 300)),
                       ("Then of 5 days", fields(days=5)), ("Then of 2000 days", fields(days=2000)),
                       ("Then ending tomorrow", fields(end=day(today, 1))), ("no metric", fields(metrics=[])),
                       ("a metric that does not exist", fields(metrics=["no-such-metric"])),
                       ("the same metric twice", fields(metrics=[metric, metric])),
                       ("no dates at all", {"templateKey": "then-and-now", "name": "x", "shownMetricKeys": [metric]})):
        say(f"\n  Over the API, {what}:")
        both(*target, body)
    stored(at, *target)

    say("\n######## 3. A type this version does not know")
    say("The wizard offers only the types the server names, so no other type can be chosen there.")
    say(f"    types the server names for this unit: {[t['templateKey'] for t in offered]}")
    both(*target, fields(name="Of an unknown type", template="of-a-newer-version"))
    newest, level, number = None, None, None
    for held_level, held_number in at.every_unit():
        for report in reports_of(alex, held_level, held_number):
            if report["templateKey"] == "of-a-newer-version":
                newest, level, number = report["id"], held_level, held_number
    say(f"  A stored report of such a type, report {newest} on {named(at, level, number)}:")
    send_gql("Alex", alex, "Report", level=level, number=number, id=newest)
    browser(alex, "look", wait=5000, pages=[{"label": "that report's page", "path": path_of(level, number, newest)}])

    say("\n######## 4. Two people edit the same report")
    at.let_write("Sam", *target)
    report = new_report(alex, *target, "As both found it")["id"]
    read = must(ask(alex, api(*target, report)), "reading a report")
    first_edit = {"name": "Saved first by Alex", "shownMetricKeys": read["shownMetricKeys"],
                  "concurrencyToken": read["concurrencyToken"]}
    say(f"Sam is now an Admin of {named(at, *target)}. Sam has the edit dialog open on report {report}; Alex saves first.")
    browser(sam, "two-edits", path=path_of(*target, report), name="Typed second by Sam",
            meanwhile={"what": "Alex saves over REST", "key": alex, "method": "PUT", "path": api(*target, report), "body": first_edit})
    stored(at, *target)
    say("\n  The same over the API: Sam still has the version from before Alex saved.")
    stale = dict(first_edit, name="Sam again")
    send_gql("Sam", sam, "EditReport", unit=unit(*target), id=report, edit=stale)
    send_rest("Sam", sam, "PUT", api(*target, report), stale)
    send_gql("Sam, the same once more,", sam, "EditReport", unit=unit(*target), id=report, edit=stale)
    stored(at, *target)

    say("\n######## 5. The limit of the free version")
    app.stop()
    app.sql('DELETE FROM "LicenseInformation"')
    app.start(sign_in=False)
    say("The licence was taken out of the database and the server started again with sign-in off: signing in needs Premium "
        f"itself, so without a licence everybody may do everything and nobody signs in. {named(at, *empty)} has no report.")
    alex = None
    send_gql("Alex", alex, "UnitReports", level=empty[0], number=empty[1])
    say("\n  Alex opens the wizard while the unit has no report; somebody else creates one before Alex presses Create:")
    browser(alex, "create-report", path=path_of(*empty), name="One too many",
            meanwhile={"what": "somebody else creates a report", "key": alex, "method": "POST", "path": api(*empty),
                       "body": fields(name="The one the free version allows")})
    stored(at, *empty)
    say("\n  The page opened afresh:")
    browser(alex, "look", wait=2000, pages=[{"label": "the Reports tab", "path": path_of(*empty)}])
    send_gql("Alex", alex, "UnitReports", level=empty[0], number=empty[1])
    both(*empty, fields(name="One more"))
    stored(at, *empty)


# ----------------------------------------------------------------------------------------------------------------- notes

def topic_notes(app):
    at = Prepared(app)
    holds(at)
    alex, sam = at.keys["Alex"], at.keys["Sam"]
    target, _, _ = plain_units(at)
    report = new_report(alex, *target, "A report with notes")["id"]
    base = api(*target, report, "/notes")
    where = {"unit": unit(*target), "reportId": report}

    def listed():
        held = must(ask(alex, base), "reading the notes")
        say(f"    stored now (read by Alex over REST): {[(n['id'], n['text'][:60], n.get('authorDisplayName')) for n in held]}")

    def add(text):
        return must(ask(alex, base, "POST", {"text": text}), "adding a note")["id"]

    say(f"Report {report} on {named(at, *target)}. Sam may only read that unit at first.")
    by_edit, by_delete = add("Gone before Edit is saved"), add("Gone before Delete")
    say("\n######## 1. Alex, on the page")
    browser(alex, "notes", path=path_of(*target, report), gone=[
        {"text": "Gone before Edit is saved", "press": "Edit",
         "meanwhile": {"what": "deleted", "key": alex, "method": "DELETE", "path": f"{base}/{by_edit}"}},
        {"text": "Gone before Delete", "press": "Delete",
         "meanwhile": {"what": "deleted", "key": alex, "method": "DELETE", "path": f"{base}/{by_delete}"}}])
    listed()

    say("\n######## 2. Alex, over GraphQL and over REST")
    say("REST's answer to a save says canModify false also for the writer's own note, as it did before this change.")
    added = json.loads(send_gql("Alex", alex, "AddReportNote", **where, text="Added over GraphQL")["body"])["data"]["addReportNote"]["note"]["id"]
    by_rest = json.loads(send_rest("Alex", alex, "POST", base, {"text": "Added over REST"})["body"])["id"]
    listed()
    send_gql("Alex", alex, "EditReportNote", **where, noteId=added, text="Changed over GraphQL")
    send_rest("Alex", alex, "PUT", f"{base}/{by_rest}", {"text": "Changed over REST"})
    listed()
    for what, text in (("empty", ""), ("only blanks", "   "), ("2000 characters", "a" * 2000), ("2001 characters", "b" * 2001)):
        say(f"\n  A note that is {what}: add, then change")
        send_gql("Alex", alex, "AddReportNote", **where, text=text)
        send_rest("Alex", alex, "POST", base, {"text": text})
        send_gql("Alex", alex, "EditReportNote", **where, noteId=added, text=text)
        send_rest("Alex", alex, "PUT", f"{base}/{by_rest}", {"text": text})
        listed()
    say("\n  Delete, then change and delete the note that is already gone")
    send_gql("Alex", alex, "DeleteReportNote", **where, noteId=added)
    send_rest("Alex", alex, "DELETE", f"{base}/{by_rest}")
    send_gql("Alex", alex, "EditReportNote", **where, noteId=added, text="Too late")
    send_rest("Alex", alex, "PUT", f"{base}/{by_rest}", {"text": "Too late"})
    send_gql("Alex", alex, "DeleteReportNote", **where, noteId=added)
    send_rest("Alex", alex, "DELETE", f"{base}/{by_rest}")
    listed()

    theirs = add("A note of Alex")

    def sam_tries():
        send_gql("Sam", sam, "ReportNotes", level=target[0], number=target[1], id=report)
        send_gql("Sam", sam, "AddReportNote", **where, text="From Sam")
        send_rest("Sam", sam, "POST", base, {"text": "From Sam"})
        send_gql("Sam", sam, "EditReportNote", **where, noteId=theirs, text="Sam changes Alex's note")
        send_rest("Sam", sam, "PUT", f"{base}/{theirs}", {"text": "Sam changes Alex's note"})
        send_gql("Sam", sam, "DeleteReportNote", **where, noteId=theirs)
        send_rest("Sam", sam, "DELETE", f"{base}/{theirs}")
        listed()

    at.let_sam_read(*target)
    say("\n######## 3. Sam, who may only read")
    browser(sam, "notes", path=path_of(*target, report), gone=[])
    sam_tries()
    at.let_write("Sam", *target)
    say("\n######## 4. Sam as an Admin of the unit, with a note written by somebody else (Alex)")
    browser(sam, "look", wait=1000, pages=[{"label": "the report", "path": path_of(*target, report)}])
    say("  The notes of Sam's page, after Sam adds one of Sam's own:")
    browser(sam, "notes", path=path_of(*target, report), gone=[])
    sam_tries()


# ----------------------------------------------------------------------------------------------------------- all-reports

def topic_all_reports(app):
    at = Prepared(app, people={"Alex": "person-alex", "Sam": "person-sam", "Nora": "person-nora"})
    holds(at)
    say("Nora is signed in and has no right on anything.")
    leaf, middle, _ = plain_units(at)

    def person(who, what):
        key = at.keys[who]
        say(f"\n######## {who}: {what}")
        send_gql(who, key, "AllReports")
        send_gql(who, key, "ReportCreationOptions")
        send_rest(who, key, "GET", "/api/latest/reports")
        send_rest(who, key, "GET", "/api/latest/reports/creation-options")
        say("  In the browser:")
        browser(key, "look", wait=2000, pages=[{"label": "the page of all reports", "path": "/reports"}])
        browser(key, "owners-step")

    person("Alex", "may do everything")
    at.let_sam_read(*leaf)
    at.let_sam_read(*middle)
    person("Sam", f"may only read {named(at, *leaf)} and {named(at, *middle)}")
    at.let_write("Sam", *middle)
    person("Sam", f"may read {named(at, *leaf)} and is Admin of {named(at, *middle)}")
    person("Nora", "no right on anything")


# ------------------------------------------------------------------------------------------------------------------ runs

EXTRA = 51


def extra_units(app):
    number = app.sql('SELECT min("Id") FROM "Units" WHERE "LevelId"=1')[0][0]
    for extra in range(EXTRA):
        app.copy_unit(1, number, 2000 + extra, f"Extra unit {extra + 1:02d}")


def in_short(answer):
    body = json.loads(answer["body"])
    payload = next(iter(body["data"].values())) if body.get("data") else None
    if not payload:
        return f"status {answer['status']}, body {answer['body'][:600]}"
    outcomes = payload["outcomes"]
    done = sum(1 for o in outcomes if o.get("removed") or o.get("reportId") and "number" in o)
    ends = [json.dumps(o) for o in outcomes[:2] + outcomes[-1:]]
    return (f"status {answer['status']}, refusal of the whole run {payload['refusal']}, {len(outcomes)} outcomes, "
            f"{done} created or removed; first two and last: {ends if outcomes else []}")


def topic_runs(app):
    at = Prepared(app)
    holds(at)
    alex, sam = at.keys["Alex"], at.keys["Sam"]
    first, second, third = plain_units(at)
    ordered = [first, second, third]
    names = [at.units[level][number] for level, number in ordered]
    today = datetime.date.today().isoformat()
    metric = next(t for t in templates_of(alex, *first)["templates"] if t["templateKey"] == "then-and-now")["metrics"][0]["key"]

    def fields(name):
        return {"templateKey": "then-and-now", "name": name, "shownMetricKeys": [metric],
                "thenAndNow": {"thenEndDate": day(today, -30), "thenLengthDays": 14}}

    def all_stored():
        for level, number in ordered:
            stored(at, level, number)

    say(f"Three units are used, in this order: {'; '.join(named(at, *u) for u in ordered)}.")
    for u in (first, third):
        at.let_write("Sam", *u)
    at.let_sam_read(*second)
    say("\n######## 1. Over GraphQL: Sam is Admin of the first and third, may only read the second")
    asked = [unit(*u) for u in (first, second, third)] + [unit(1, MISSING)]
    send_gql("Sam", sam, "CreateReports", units=asked, report=fields("Run over GraphQL"))
    all_stored()
    send_rest("Sam", sam, "POST", "/api/latest/reports/bulk",
              {**fields("Run over REST"), "owners": [{"ownerLevel": u["level"], "ownerId": u["number"]} for u in asked]})
    all_stored()

    say("\n######## 2. On the page: Sam is Admin of all three; the right on the second is taken away before Create is pressed")
    at.let_write("Sam", *second)
    browser(sam, "bulk-create", name="Run on the page", units=names,
            meanwhile={"what": "Alex takes away Sam's Admin right on the second unit", "key": alex, "method": "DELETE",
                       "path": at.member_path(*second)})
    all_stored()

    say("\n######## 3. Removing several. Four reports, one on the first unit, two that will be gone or not allowed, one on the third")

    def four(tag):
        made = [new_report(alex, *first, f"{tag} A stays first")["id"], new_report(alex, *first, f"{tag} B gone")["id"],
                new_report(alex, *second, f"{tag} C not Sam's")["id"], new_report(alex, *third, f"{tag} D last")["id"]]
        say(f"    reports {dict(zip(['A', 'B', 'C', 'D'], made))} created by Alex")
        return made

    made = four("GraphQL")
    at.let_sam_read(*second)
    must(ask(alex, api(*first, made[1]), "DELETE"), "deleting a report")
    say("  B was deleted by Alex. Sam may only read C's unit. Sam asks to remove A, B, C, D:")
    send_gql("Sam", sam, "DeleteReports", ids=made)
    all_stored()
    made = four("Page")
    at.let_write("Sam", *second)
    say("  On the page Sam ticks all four; before Sam confirms, B is deleted and Sam's Admin right on C's unit is taken away:")
    browser(sam, "bulk-remove", pick=[f"Page {tail}" for tail in ("A stays first", "B gone", "C not Sam's", "D last")],
            meanwhile=[{"what": "Alex deletes B", "key": alex, "method": "DELETE", "path": api(*first, made[1])},
                       {"what": "Alex takes away Sam's right on C's unit", "key": alex, "method": "DELETE",
                        "path": at.member_path(*second)}])
    all_stored()

    say(f"\n######## 4. The largest run and one more. {EXTRA} further units, 'Extra unit 01' to 'Extra unit {EXTRA}', on level 1")
    app.stop()
    extra_units(app)
    app.start(sign_in=True)
    many = [unit(1, 2000 + extra) for extra in range(EXTRA)]
    for count in (50, 51):
        answer = gql(alex, "CreateReports", units=many[:count], report=fields(f"Run of {count}"))
        say(f"    Alex, GraphQL CreateReports for {count} units: {in_short(answer)}")
        total = app.sql('SELECT count(*) FROM "Reports" WHERE "Name"=?', (f"Run of {count}",))[0][0]
        say(f"    reports named 'Run of {count}' stored now: {total}")
    by_rest = ask(alex, "/api/latest/reports/bulk", "POST",
                  {**fields("REST run of 51"), "owners": [{"ownerLevel": 1, "ownerId": u["number"]} for u in many]})
    show(f"REST bulk for {EXTRA} units", by_rest)
    ids = [row[0] for row in app.sql('SELECT "Id" FROM "Reports" WHERE "Name"=? ORDER BY "Id"', ("Run of 50",))]
    for asked_ids in (ids + [MISSING], ids):
        answer = gql(alex, "DeleteReports", ids=asked_ids)
        say(f"    Alex, GraphQL DeleteReports for {len(asked_ids)} ids: {in_short(answer)}")
        total = app.sql('SELECT count(*) FROM "Reports" WHERE "Name"=?', ("Run of 50",))[0][0]
        say(f"    reports named 'Run of 50' stored now: {total}")
    show("REST bulk-removal of 51 ids", ask(alex, "/api/latest/reports/bulk-removal", "POST", {"reportIds": [*range(1, 52)]}))
    say("  On the page, the wizard's unit step after its 'Select all' buttons were pressed:")
    browser(alex, "bulk-create", name="Many", units=[], selectAll=True, lookOnly=True)

    say("\n######## 5. Without a Premium licence")
    keep = new_report(alex, *at.without_reports, "Kept for removal")["id"]
    app.stop()
    app.sql('DELETE FROM "LicenseInformation"')
    app.start(sign_in=False)
    say("The licence was taken out of the database and the server started again with sign-in off: signing in needs Premium "
        "itself, so without a licence everybody may do everything and nobody signs in.")
    alex = None
    send_gql("Alex", alex, "CreateReports", units=[unit(*first), unit(*third)], report=fields("Without licence"))
    send_rest("Alex", alex, "POST", "/api/latest/reports/bulk",
              {**fields("Without licence"), "owners": [{"ownerLevel": first[0], "ownerId": first[1]}]})
    say(f"    reports named 'Without licence' stored now: {app.sql('SELECT count(*) FROM Reports WHERE Name=?', ('Without licence',))[0][0]}")
    say("  On the page:")
    browser(alex, "bulk-create", name="Without licence", units=[])
    send_gql("Alex", alex, "DeleteReports", ids=[keep, MISSING])


# ------------------------------------------------------------------------------------------------------ slow and failing

def disturbed(app, at, part, path, what):
    versions, serve = both_pages(app, at)
    say(f"{what}, opened by Alex in a real browser. Only the request for this part is held back or made to fail; 'requests "
        "sent' counts those requests. Both versions of the pages talk to the same current server, each in its own way.")
    for name, pages in versions:
        serve(pages)
        say(f"\n######## {name}")
        browser(at.keys["Alex"], "disturb", part=part, path=path)


def topic_slow_report(app):
    at = Prepared(app)
    holds(at)
    target, _, _ = plain_units(at)
    report = new_report(at.keys["Alex"], *target, "Read slowly", all_metrics=True)["id"]
    disturbed(app, at, "report", path_of(*target, report), f"The page of report {report} on {named(at, *target)}")


def topic_slow_notes(app):
    at = Prepared(app)
    holds(at)
    target, _, _ = plain_units(at)
    report = new_report(at.keys["Alex"], *target, "With one note")["id"]
    must(ask(at.keys["Alex"], api(*target, report, "/notes"), "POST", {"text": "The one note of this report"}), "adding a note")
    disturbed(app, at, "notes", path_of(*target, report), f"The notes, opened, of report {report} on {named(at, *target)}")


def topic_slow_all_reports(app):
    at = Prepared(app)
    holds(at)
    disturbed(app, at, "all", "/reports", "The page of all reports")


def topic_final_answers(app):
    at = Prepared(app)
    holds(at)
    alex, sam = at.keys["Alex"], at.keys["Sam"]
    target, closed, _ = plain_units(at)
    at.let_sam_read(*target)
    first = new_report(alex, *target, "Slow to arrive")["id"]
    second = new_report(alex, *target, "Opened meanwhile")["id"]
    newer = app.sql('SELECT "Id" FROM "Reports" WHERE "TemplateKey"=?', ("of-a-newer-version",))[0][0]
    of_newer = next((level, number) for level, number in at.every_unit()
                    if any(report["id"] == newer for report in reports_of(alex, level, number)))
    say(f"Sam may only read {named(at, *target)}.")
    pages = [("Sam, a report that does not exist", sam, path_of(*target, MISSING)),
             ("Sam, a unit Sam may not read", sam, path_of(*closed, reports_of(alex, *closed)[0]["id"])),
             ("Alex, a report of a type only a newer version knows", alex, path_of(*of_newer, newer)),
             ("Alex, a unit that does not exist", alex, path_of(target[0], MISSING, first))]
    versions, serve = both_pages(app, at)
    for name, built in versions:
        serve(built)
        say(f"\n######## {name}")
        say("== Refusals that asking again cannot change, looked at 8 seconds after the page was opened")
        for label, key, path in pages:
            browser(key, "look", wait=8000, pages=[{"label": label, "path": path}])
        say("== A slow answer for one report arrives after the reader moved on to another (Alex). The reader moves on "
            "without the page being loaded anew, as with the browser's Back and Forward buttons.")
        browser(alex, "moved-on", held={"id": first, "name": "Slow to arrive", "path": path_of(*target, first)},
                other={"id": second, "name": "Opened meanwhile", "path": path_of(*target, second)})


# ------------------------------------------------------------------------------------------------------------------ rest

def level_neutral(text):
    text = re.sub(r"[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}", "<generated id>", text)
    text = re.sub(r"\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d(\.\d+)?(Z|\+\d\d:\d\d)?", "<time>", text)
    return re.sub(r'"traceId":"[^"]*"', '"traceId":"<trace>"', text)


def every_address(at, people, families):
    """Calls every REST address of reports once, in the same order, and returns what each answered."""
    alex, sam = people
    today = datetime.date.today().isoformat()
    calls = []

    def call(label, key, method, path, body=None):
        answer = ask(key, path, method, body)
        calls.append((f"{label}: {method} {path}", answer["status"], answer["body"]))
        return answer

    for family, base in families:
        templates = json.loads(call(family, alex, "GET", f"{base}/templates")["body"])
        metric = templates["templates"][0]["metrics"][0]["key"]
        fields = {"templateKey": "then-and-now", "name": f"By REST, {family}", "shownMetricKeys": [metric],
                  "thenAndNow": {"thenEndDate": day(today, -30), "thenLengthDays": 14}}
        call(family, alex, "GET", base)
        made = json.loads(call(family, alex, "POST", base, fields)["body"])
        report = f"{base}/{made['id']}"
        call(family, alex, "GET", report)
        call(family, alex, "PUT", report, {"name": "Renamed", "shownMetricKeys": [metric],
                                           "concurrencyToken": made["concurrencyToken"]})
        call(family, alex, "GET", f"{report}/notes")
        note = json.loads(call(family, alex, "POST", f"{report}/notes", {"text": "A note"})["body"])["id"]
        call(family, alex, "PUT", f"{report}/notes/{note}", {"text": "A changed note"})
        call(family, alex, "DELETE", f"{report}/notes/{note}")
        call(family, alex, "DELETE", report)
        call(f"{family}, refused", alex, "GET", f"{base}/{MISSING}")
        call(f"{family}, refused", alex, "POST", base, {**fields, "name": ""})
        call(f"{family}, refused", sam, "GET", base)
        call(f"{family}, refused", sam, "POST", base, fields)
    across = "/api/latest/reports"
    call("across units", alex, "GET", across)
    call("across units", alex, "GET", f"{across}/creation-options")
    made = call("across units", alex, "POST", f"{across}/bulk", {
        "templateKey": "then-and-now", "name": "For several", "shownMetricKeys": ["throughput"],
        "thenAndNow": {"thenEndDate": day(today, -30), "thenLengthDays": 14},
        "owners": [{"ownerKind": "Team", "ownerId": next(iter(at.units[1]))}, {"ownerLevel": 1, "ownerId": MISSING}]})
    ids = [o.get("reportId") for o in json.loads(made["body"]).get("outcomes", []) if o.get("reportId")]
    call("across units", alex, "POST", f"{across}/bulk-removal", {"reportIds": ids + [MISSING]})
    call("across units, refused", sam, "GET", across)
    call("across units, refused", alex, "POST", f"{across}/bulk-removal", {"reportIds": []})
    return calls


def described(at):
    """The report operations of the description the running server publishes, with whether each is marked deprecated."""
    published = must(ask(at.keys["Alex"], "/swagger/v1/swagger.json"), "reading the published description")
    return {f"{method.upper()} {path}": bool(operation.get("deprecated"))
            for path, operations in published["paths"].items() if "/reports" in path
            for method, operation in operations.items()}


def topic_rest(app):
    say(f"(building the server of commit {BEFORE}, from before this change)")
    source = f"{app.folder}/before-backend"
    tl.export(BEFORE, source, "Lighthouse.Backend")
    tl.build(f"{source}/Lighthouse.Backend", from_nothing=True)
    at = Prepared(app)
    holds(at)
    leaf, upper, deep = plain_units(at)
    families = [("team address", f"/api/latest/teams/{leaf[1]}/reports"),
                ("portfolio address", f"/api/latest/portfolios/{upper[1]}/reports"),
                ("level and number address", tl.rest_path(*deep))]
    app.stop()
    snapshot = f"{app.folder}/snapshot"
    os.mkdir(snapshot)
    for name in glob.glob(f"{app.database}*"):
        shutil.copy(name, snapshot)
    results, descriptions = [], []
    for binaries in (f"{source}/Lighthouse.Backend/Lighthouse.Backend/bin/Debug/net11.0/linux-x64", tl.APP):
        app.stop()
        for name in glob.glob(f"{app.database}*"):
            os.remove(name)
        for name in os.listdir(snapshot):
            shutil.copy(f"{snapshot}/{name}", app.folder)
        app.binaries = binaries
        app.start(sign_in=True)
        results.append(every_address(at, (at.keys["Alex"], at.keys["Sam"]), families))
        descriptions.append(described(at))
    say(f"Each version started from a copy of the same database. 'Before' is commit {BEFORE}, 'now' the checked-out code. "
        "Generated ids (GUIDs), times of day and trace ids are replaced by placeholders before comparing; report and note "
        "numbers are left as they are. Sam has no right on any unit. Every address is the /api/latest one. A body over 500 "
        "characters is cut in this print and compared whole.")
    differing = 0
    for (what, status_before, body_before), (_, status_now, body_now) in zip(*results):
        first, second = level_neutral(body_before), level_neutral(body_now)
        differing += (status_before, first) != (status_now, second)
        say(f"\n  {what}")
        cut = lambda text: (text[:500] + f"... ({len(text)} characters)") if len(text) > 500 else text or "(empty)"
        if (status_before, first) == (status_now, second):
            say(f"    before and now: status {status_now}, the same body: {cut(second)}")
        else:
            say(f"    before: status {status_before}, body {cut(first)}")
            say(f"    now   : status {status_now}, body {cut(second)}")
            say("    differing parts: " + str([line for line in difflib.unified_diff(
                first.replace(",", ",\n").splitlines(), second.replace(",", ",\n").splitlines(), lineterm="", n=0)][2:12]))
    say(f"\n{len(results[0])} requests to each version; requests whose status or body differ: {differing}")
    say("\n== Deprecated or not, in the description each running server publishes at /swagger/v1/swagger.json")
    before, now = descriptions
    say(f"report operations described: before {len(before)}, now {len(now)}; marked deprecated: before "
        f"{sum(before.values())}, now {sum(now.values())}")
    for operation in sorted(set(before) | set(now)):
        say(f"  {operation}: before {before.get(operation)}, now {now.get(operation)}")


TOPICS = {"report": topic_report, "refusals": topic_refusals, "reasons": topic_reasons, "notes": topic_notes,
          "all-reports": topic_all_reports, "runs": topic_runs, "slow-report": topic_slow_report,
          "slow-notes": topic_slow_notes, "slow-all-reports": topic_slow_all_reports,
          "final-answers": topic_final_answers, "rest": topic_rest}
tl.run_topic(TOPICS, TOPIC, __doc__)
