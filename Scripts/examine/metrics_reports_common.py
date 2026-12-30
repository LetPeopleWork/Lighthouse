"""What the topics of metrics-reports-show share: driving the browser, preparing the instance, and reading and writing reports."""
import json

import throwaway_lighthouse as tl
from report_requests import day, gql, named, path_of, say, unit
from throwaway_lighthouse import Prepared


def in_the_browser(at, *steps, people=None):
    stopped = tl.in_a_browser("metrics-reports-screen.mjs", None, "steps",
                              env={"EXAMINE_DATABASE": at.app.database, "TMPDIR": at.app.folder},
                              people=at.keys if people is None else people, steps=steps)
    if stopped:
        raise SystemExit("THE TOPIC WAS NOT FINISHED: a step in the browser found nothing or could not be done; see the lines above.")


def text(line):
    return ["say", {"text": line}]


def heading(line):
    return text(f"\n######## {line}")


def prepared(app):
    at = Prepared(app, reports=False)
    for table in ("WorkItems", "Features"):
        if not app.sql(f'SELECT count(*) FROM "{table}"')[0][0]:
            raise SystemExit(f"NOTHING FOUND: the demo data left {table} empty, so no chart could show anything")
    say("The instance: the product's own demo data for three levels. Sign-in is on and a Premium licence is stored unless the "
        "text says otherwise. Alex may do everything (system administrator). Sam may do only what is said below. No report "
        "exists at first.")
    return at


def about_the_pdf():
    say("How the PDF is read: 'the PDF' is a real PDF file, made by the browser from the print page of the report on A4 and read "
        "page by page; '|' starts each of its lines. The sizes are those of the PDF's own pages. What is drawn on a page was "
        "measured on a picture of that page, and the height of a drawing in the page the PDF was made from. The Export PDF "
        "button hands the same page to the browser's print dialog. That dialog cannot be used here, so it is counted how often "
        "it was asked for, and the text it was given is compared with the print page.")


def print_path(*reports):
    if len(reports) == 1:
        level, number, report = reports[0]
        return f"/print/levels/{level}/units/{number}/reports/{report}"
    return "/print/reports?reports=" + ",".join("-".join(map(str, one)) for one in reports)


def metrics_report(name, charts, days=30, **more):
    return {"templateKey": "metrics", "name": name, "shownMetricKeys": [],
            "metrics": {"daysBack": days, "sections": [{"chart": chart} for chart in charts]}, **more}


def then_and_now(name, **more):
    return {"templateKey": "then-and-now", "name": name, "shownMetricKeys": ["cycle-time", "wip"],
            "thenAndNow": {"thenEndDate": day(tl.now()[:10], -30), "thenLengthDays": 30}, **more}


def create(at, where, report):
    answer = gql(at.keys["Alex"], "CreateReport", unit=unit(*where), report=report)
    made = (json.loads(answer["body"]).get("data") or {}).get("createReport") or {}
    if not made.get("report"):
        raise SystemExit(f"preparing the instance failed, creating a report: {answer['body']}")
    return made["report"]["id"]


def read_report(at, where, report):
    answer = gql(at.keys["Alex"], "Report", level=where[0], number=where[1], id=report)
    return json.loads(answer["body"])["data"]["unit"]["report"]["report"]


def raw_row(app, report):
    found = app.sql('SELECT "Name", "TemplateKey", "ShownMetricKeysJson", "TemplatePayloadJson" FROM "Reports" WHERE "Id"=?', (report,))
    return found[0] if found else None


def show_row(app, report, what="stored in the database"):
    held = raw_row(app, report)
    if held is None:
        raise SystemExit(f"NOTHING FOUND: no row is stored for report {report}")
    say(f"    {what}, report {report}: name {held[0]!r}, type {held[1]!r}, metrics shown {held[2]}, content {held[3]}")


def to_the_sections(where, days=None):
    return [["open the wizard", {"path": path_of(*where)}], ["choose the type", {"title": "Metrics"}], ["next"],
            *([["type the days", {"days": days}]] if days is not None else []), ["next"]]
