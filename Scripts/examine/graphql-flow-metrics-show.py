"""Asks a real, throwaway Lighthouse for the flow metrics of units over GraphQL and prints what a caller gets back.

Usage: graphql-flow-metrics-show <topic>
  numbers       the metrics of one unit on each of three levels, the REST answer and the GraphQL answer below each other
  refusals      a unit the caller may not read beside a number no unit has, whole answers compared; somebody who may read
                everything asks for a number no unit has; no sign-in; a range that starts after its end
  other-levels  metrics that not every level has, beside a range in which nothing happened, on every level
  compression   which answers come compressed: flow metrics alone, together with other fields, and changes

It builds the checked-out version, runs it the way a release runs, on its own port with its own database, and removes
everything at the end. It prints what was sent and what came back, and judges nothing.
"""
import datetime
import json
import sys

from throwaway_lighthouse import MISSING, Prepared, ask, configure, run_topic, say, show, show_differences

REPO = sys.argv[1]
TOPIC = sys.argv[2] if len(sys.argv) > 2 else ""
configure(REPO, 5295, "graphql-flow-metrics-show")

TODAY = datetime.date.today()
TO = TODAY.isoformat()
FROM = (TODAY - datetime.timedelta(days=29)).isoformat()
COMPARISON = "comparison { direction currentValue previousValue percentageDelta }"
LIMITS = "status average upperNaturalProcessLimit lowerNaturalProcessLimit points { xValue yValue }"

# What is asked, over GraphQL and at the REST address that answers the same question.
OF_A_RANGE = {
    "throughput": ("throughput { total days { itemIds } }", "throughput"),
    "throughput compared": (f"throughputComparison {{ total dailyAverage {COMPARISON} }}", "throughputInfo"),
    "arrivals": ("arrivals { total days { itemIds } }", "arrivals"),
    "WIP over time": ("workInProgress { total days { itemIds } }", "wipOverTime"),
    "WIP compared": (f"wipComparison {{ count {COMPARISON} }}", "wipOverviewInfo"),
    "Total Work Item Age compared": (f"totalWorkItemAgeComparison {{ count {COMPARISON} }}", "totalWorkItemAgeInfo"),
    "predictability": ("predictability { score percentiles { percentile value } }", "multiitemforecastpredictabilityscore"),
    "Cycle Time percentiles": ("cycleTimes { percentiles { percentile value } }", "cycleTimePercentiles"),
    "share within the SLE": ("withinSle { verdict closedCount withinCount slePercentile sleDays sharePercent }", "withinSleInfo"),
    "process behaviour of throughput": (f"processBehaviour(metric: THROUGHPUT) {{ {LIMITS} }}", "throughput/pbc"),
    "process behaviour of Cycle Time": (f"processBehaviour(metric: CYCLE_TIME) {{ {LIMITS} }}", "cycleTime/pbc"),
}
OF_A_DAY = {
    "items in progress": ("itemsInProgress { id name workItemAge }", "wip"),
    "Total Work Item Age": ("totalWorkItemAge", "totalWorkItemAge"),
}


def of_range(level, number, fields, start=FROM, end=TO):
    return f'{{ unit(level: {level}, number: {number}) {{ flowMetrics(from: "{start}", to: "{end}") {{ {fields} }} }} }}'


def of_day(level, number, fields, day=TO):
    return f'{{ unit(level: {level}, number: {number}) {{ flowMetricsOn(day: "{day}") {{ {fields} }} }} }}'


def graphql(key, text, headers=None):
    return ask(key, "/api/graphql", "POST", {"query": text}, headers)


def metrics_path(level, number, address):
    return f"/api/latest/{'teams' if level == 1 else 'portfolios'}/{number}/metrics/{address}"


def in_short(value):
    """An answer without what fills the screen: an item is shown as its id, name and Work Item Age."""
    if isinstance(value, list):
        return [in_short(entry) for entry in value]
    if isinstance(value, dict):
        if "id" in value and "name" in value:
            return " ".join(str(value[name]) for name in ("id", "name", "workItemAge") if name in value)
        return {name: in_short(entry) for name, entry in value.items()}
    return value


def show_short(what, answer, *path):
    try:
        body = json.loads(answer["body"])
        for name in path:
            body = body[name]
    except (ValueError, KeyError, TypeError):
        show(what, answer)
        return
    say(f"    {what}: status {answer['status']}, {json.dumps(in_short(body), ensure_ascii=False)}")


def one_unit_per_level(at):
    """On the levels above level 1, a number that only one unit has: the REST address there does not say which level is meant."""
    shared = {number for _, number in at.shared}
    return [(1, min(at.units[1]))] + [(level, min(set(at.units[level]) - shared)) for level in (2, 3)]


def describe(at):
    say("The units of the instance, from the product's own demo data:")
    for level, number in at.every_unit():
        say(f"  level {level}, number {number}: {at.units[level][number]}")


def topic_numbers(app):
    at = Prepared(app, reports=False)
    alex = at.keys["Alex"]
    say(f"Asked by Alex, who may read everything, for {FROM} to {TO}, both days included; a day is {TO}.")
    say("Items are shown as id, name and Work Item Age.")
    for level, number in one_unit_per_level(at):
        say(f"\n== Level {level}, number {number} ({at.units[level][number]})")
        for asked, build, parent, dates in (
                (OF_A_RANGE, of_range, "flowMetrics", f"startDate={FROM}&endDate={TO}"),
                (OF_A_DAY, of_day, "flowMetricsOn", f"asOfDate={TO}")):
            for what, (fields, address) in asked.items():
                say(f"  {what}")
                show_short("REST   ", ask(alex, f"{metrics_path(level, number, address)}?{dates}"))
                show_short("GraphQL", graphql(alex, build(level, number, fields)), "data", "unit", parent)


def topic_refusals(app):
    at = Prepared(app, reports=False)
    describe(at)
    allowed = one_unit_per_level(at)[0]
    at.let_sam_read(*allowed)
    sam, alex = at.keys["Sam"], at.keys["Alex"]
    say(f"\nSam may read only level {allowed[0]} number {allowed[1]}. Alex may read everything.")
    questions = {"a range": lambda level, number: of_range(level, number, "throughput { total } arrivals { total }"),
                 "a day": lambda level, number: of_day(level, number, "totalWorkItemAge itemsInProgress { id name }")}
    for what, question in questions.items():
        say(f"\n== Questions about {what}, for example {question(*allowed)}")
        show("Sam, the unit Sam may read", graphql(sam, question(*allowed)))
        for level in (1, 2, 3):
            stored = next(number for number in at.units[level] if (level, number) != allowed)
            answers = [graphql(sam, question(level, number)) for number in (stored, MISSING)]
            show(f"Sam, level {level}, number {stored}, a stored unit", answers[0])
            show(f"Sam, level {level}, number {MISSING}, no such unit", answers[1])
            say("  these two answers compared:")
            show_differences(*answers)
            show(f"Alex, level {level}, number {MISSING}, no such unit", graphql(alex, question(level, MISSING)))
        show("without sign-in", graphql(None, question(*allowed)))
    say(f"\n== A range that starts after its end ({TO} to {FROM}), asked by Alex, who may read the units")
    for level, number in one_unit_per_level(at):
        for name in ("throughput { total }", "arrivals { total }", "cycleTimes { percentiles { value } }",
                     "withinSle { closedCount }"):
            show(f"level {level}, number {number}, {name}", graphql(alex, of_range(level, number, name, TO, FROM)))
    show(f"for comparison, from {TO} to {TO}", graphql(alex, of_range(*allowed, "throughput { total }", TO, TO)))


def topic_other_levels(app):
    at = Prepared(app, reports=False)
    alex = at.keys["Alex"]
    asked = {
        "the size chart": f"processBehaviour(metric: FEATURE_SIZE) {{ {LIMITS} }}",
        "the size chart over time": "processBehaviourOverTime(metric: FEATURE_SIZE) { recordedAt average }",
        "throughput over time": "processBehaviourOverTime(metric: THROUGHPUT) { recordedAt average }",
        "closed items": "cycleTimes { items { id name } percentiles { value } }",
    }
    say("Asked by Alex, who may read everything. The size of items is charted only on the levels above level 1.")
    for level, number in one_unit_per_level(at):
        say(f"\n== Level {level}, number {number} ({at.units[level][number]})")
        for when, start, end in ((f"{FROM} to {TO}", FROM, TO),
                                 ("a range long before the first item", "1999-01-01", "1999-01-30")):
            say(f"  {when}")
            for what, fields in asked.items():
                show_short(what, graphql(alex, of_range(level, number, fields, start, end)), "data", "unit", "flowMetrics")


def topic_compression(app):
    at = Prepared(app)
    alex = at.keys["Alex"]
    level, number = next(unit for unit in one_unit_per_level(at) if unit != at.without_reports)
    unit = f"unit(level: {level}, number: {number})"
    metrics = f'flowMetrics(from: "{FROM}", to: "{TO}") {{ throughput {{ total items {{ id name state }} }} }}'
    day = f'flowMetricsOn(day: "{TO}") {{ itemsInProgress {{ id name state }} }}'
    reports = "reports { reports { id name } }"
    listed = json.loads(graphql(alex, f"{{ {unit} {{ {reports} }} }}")["body"])["data"]["unit"]["reports"]["reports"]
    unit_key = f"unit: {{ level: {level}, number: {number} }}"
    questions = {
        "flow metrics of a range": f"{{ {unit} {{ {metrics} }} }}",
        "flow metrics of a day": f"{{ {unit} {{ {day} }} }}",
        "flow metrics of a range and a day": f"{{ {unit} {{ {metrics} {day} }} }}",
        "the reports of the unit alone": f"{{ {unit} {{ {reports} }} }}",
        "flow metrics together with the reports of the unit": f"{{ {unit} {{ {metrics} {reports} }} }}",
        "flow metrics together with the list of all reports": f"{{ {unit} {{ {metrics} }} reports {{ __typename }} }}",
        "a change that is carried out: a report is deleted":
            f"mutation {{ deleteReport({unit_key}, id: REPORT) {{ __typename }} }}",
        "a change of something that is not there":
            f"mutation {{ deleteReport({unit_key}, id: {MISSING}) {{ __typename }} }}",
    }
    say("Each request is sent by Alex, who may do everything, three times: accepting gzip, accepting br, and accepting no "
        "compression. An answer without the header content-encoding was not compressed. The body is printed for the third "
        "request only. REPORT stands for a stored report, another one in each request.")
    for what, text in questions.items():
        say(f"\n  {what}\n    {text}")
        for accepted, report in zip(("gzip", "br", "identity"), listed):
            answer = graphql(alex, text.replace("REPORT", str(report["id"])), {"Accept-Encoding": accepted})
            body = f", {len(answer['body'])} characters: {answer['body'][:160]}" if accepted == "identity" else ""
            say(f"    accepting {accepted}: status {answer['status']}, "
                f"content-encoding {answer['headers'].get('content-encoding', '(none)')}{body}")


run_topic({"numbers": topic_numbers, "refusals": topic_refusals, "other-levels": topic_other_levels,
           "compression": topic_compression}, TOPIC, __doc__)
