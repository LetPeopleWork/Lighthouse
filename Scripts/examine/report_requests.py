"""What the examine commands that work with reports share: sending what the pages send, naming units and reports, and
creating a report. The throwaway Lighthouse itself is in throwaway_lighthouse.py, which a command configures first.
"""
import datetime
import functools
import glob
import json
import re

import throwaway_lighthouse as tl
from throwaway_lighthouse import ask, must, show


def say(text=""):
    """Prints a line, writing a long run of one letter short so that the rest of the line stays readable."""
    tl_say(re.sub(r"(.)\1{59,}", lambda run: f"{run[1] * 10}...({len(run[0])} times '{run[1]}')", text))


tl_say, tl.say = tl.say, say


@functools.cache
def pages_documents():
    """The GraphQL operations exactly as the pages send them, read from their sources."""
    texts = []
    for name in sorted(glob.glob(f"{tl.REPO}/Lighthouse.Frontend/src/modules/reports/*.ts")):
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


def gql(key, operation, **variables):
    return ask(key, "/api/graphql", "POST",
               {"query": pages_documents()[operation], "operationName": operation, "variables": variables})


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
