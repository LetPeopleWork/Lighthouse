"""Asks a real, throwaway Lighthouse for the flow metrics of units over GraphQL and prints what a caller gets back.

Usage: graphql-flow-metrics-show <topic>
  numbers       the metrics of one unit on each of three levels, the REST answer and the GraphQL answer below each other
  more-numbers  the same for time per state, flow efficiency, blocked items, sizes, estimates, Features in progress and
                worked on, SLE risk and what a forecast can start from
  hidden        lists for somebody who may read a unit but not every item in it, beside somebody who may read all
  deprecated    which REST addresses of the flow metrics the checked-in API description marks as deprecated
  refusals      a unit the caller may not read beside a number no unit has, whole answers compared; somebody who may read
                everything asks for a number no unit has; no sign-in; a range that starts after its end
  other-levels  metrics that not every level has, beside a range in which nothing happened, on every level
  compression   which answers come compressed: flow metrics alone, together with other fields, and changes
  page-requests every request the web app sends while a browser opens each tab and each chart category of a unit

It builds the checked-out version, runs it the way a release runs, on its own port with its own database, and removes
everything at the end. It prints what was sent and what came back, and judges nothing.
"""
import datetime
import json
import sys
import urllib.parse

from throwaway_lighthouse import MISSING, Prepared, ask, configure, in_a_browser, run_topic, say, show, show_differences

REPO = sys.argv[1]
TOPIC = sys.argv[2] if len(sys.argv) > 2 else ""
configure(REPO, 5295, "graphql-flow-metrics-show")

if TOPIC == "deprecated":
    with open(f"{REPO}/Lighthouse.Backend/openapi/v1.json", encoding="utf-8") as file:
        paths = json.load(file)["paths"]
    marked = [(path, verb, answer.get("deprecated", False)) for path, verbs in sorted(paths.items())
              if "/metrics" in path for verb, answer in verbs.items()]
    say("Every address with /metrics in it, from Lighthouse.Backend/openapi/v1.json:")
    for path, verb, deprecated in marked:
        say(f"  {'deprecated    ' if deprecated else 'NOT deprecated'} {verb.upper()} {path}")
    say(f"{sum(1 for entry in marked if entry[2])} of {len(marked)} are marked as deprecated.")
    say("The history of a Delivery (metrics-history) belongs to that Delivery; it is no flow metric of a unit.")
    sys.exit(0)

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
ESTIMATE_POINTS = "dataPoints { workItemIds estimationNumericValue cycleTime }"
MORE_OF_A_RANGE = {
    "time per state": ("timePerState { states { state totalDays itemCount meanDays medianDays } }", "cumulativeStateTime"),
    "items to pick for the time per state": ("timePerStateCandidates { workItemId title }", "cumulativeStateTime/candidates"),
    "flow efficiency": ("flowEfficiency { isConfigured hasDataInScope efficiencyPercent totalDoingDays waitDays }",
                        "flowEfficiencyInfo"),
    "blocked items over time": ("blockedCounts { recordedAt blockedCount }", "blockedCountHistory"),
    "Feature sizes": ("featureSizes { hiddenCount items { id name size } }", "allFeaturesForSizeChart"),
    "Feature size percentiles": ("featureSizes { percentiles { percentile value } }", "sizePercentiles"),
    "Feature size percentiles compared": (f"featureSizes {{ comparison {{ percentiles {{ percentile value }} {COMPARISON} }} }}",
                                          "featureSizePercentilesInfo"),
    "estimate against Cycle Time": (f"estimateAgainstCycleTime {{ status {ESTIMATE_POINTS} }}", "estimationVsCycleTime"),
    "size against estimate": ("sizeAgainstEstimate { status featureEstimations { featureId estimationNumericValue } }",
                              "featureSizeEstimation"),
    "Features worked on compared": (f"featuresWorkedOnComparison {{ count {COMPARISON} }}", "featuresWorkedOnInfo"),
}
MORE_OF_A_DAY = {
    "blocked items": ("blockedItems { id name }", "blockedItemsAtDate"),
    "Features in progress": ("featuresInProgress { hiddenCount items { id name size } }", "featuresInProgress"),
}
OF_NOW = {
    "SLE risk": ("sleRisk { referenceId risk }", "sleRisk"),
    "what a forecast can start from": ("forecastInputCandidates { currentWipCount backlogCount "
                                       "features { id name remainingWork } }", "forecastInputCandidates"),
}
OF_A_DAY = {
    "items in progress": ("itemsInProgress { id name workItemAge }", "wip"),
    "Total Work Item Age": ("totalWorkItemAge", "totalWorkItemAge"),
}


def of_range(level, number, fields, start=FROM, end=TO):
    return f'{{ unit(level: {level}, number: {number}) {{ flowMetrics(from: "{start}", to: "{end}") {{ {fields} }} }} }}'


def of_day(level, number, fields, day=TO):
    return f'{{ unit(level: {level}, number: {number}) {{ flowMetricsOn(day: "{day}") {{ {fields} }} }} }}'


def of_now(level, number, fields):
    return f"{{ unit(level: {level}, number: {number}) {{ {fields} }} }}"


def graphql(key, text, headers=None):
    return ask(key, "/api/graphql", "POST", {"query": text}, headers)


def metrics_path(level, number, address):
    return f"/api/latest/{'teams' if level == 1 else 'portfolios'}/{number}/metrics/{address}"


def in_short(value):
    """An answer without what fills the screen: an item is shown as its id, name and the numbers asked for."""
    if isinstance(value, list):
        return [in_short(entry) for entry in value]
    if isinstance(value, dict):
        if "id" in value and "name" in value:
            return " ".join(str(value[name]) for name in ("id", "name", "workItemAge", "size", "remainingWork") if name in value)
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


def topic_more_numbers(app):
    at = Prepared(app, reports=False)
    alex = at.keys["Alex"]
    say(f"Asked by Alex, who may read everything, for {FROM} to {TO}, both days included; a day is {TO}.")
    say("Items are shown as id, name and the numbers that belong to them. Not every level has every metric: GraphQL then "
        "answers null, and REST has no such address (status 404). The REST lists carry more fields per item.")
    dates = f"startDate={FROM}&endDate={TO}"
    for level, number in one_unit_per_level(at):
        say(f"\n== Level {level}, number {number} ({at.units[level][number]})")

        def rest(address, query=""):
            show_short("REST   ", ask(alex, f"{metrics_path(level, number, address)}{query}"))

        for what, (fields, address) in MORE_OF_A_RANGE.items():
            say(f"  {what}")
            rest(address, f"?{dates}")
            show_short("GraphQL", graphql(alex, of_range(level, number, fields)), "data", "unit", "flowMetrics")
        states = json.loads(graphql(alex, of_range(level, number, "timePerState { states { state itemCount } }"))["body"])
        state = max(states["data"]["unit"]["flowMetrics"]["timePerState"]["states"], key=lambda entry: entry["itemCount"])
        say(f"  the items behind the state {state['state']}")
        rest("cumulativeStateTime/items", f"?{dates}&state={urllib.parse.quote(state['state'])}")
        fields = f"timeInState(state: {json.dumps(state['state'])}) {{ items {{ item {{ id name }} days }} }}"
        show_short("GraphQL", graphql(alex, of_range(level, number, fields)), "data", "unit", "flowMetrics")
        for what, (fields, address) in MORE_OF_A_DAY.items():
            say(f"  {what}")
            rest(address, f"?asOfDate={TO}&date={TO}")
            show_short("GraphQL", graphql(alex, of_day(level, number, fields)), "data", "unit", "flowMetricsOn")
        for what, (fields, address) in OF_NOW.items():
            say(f"  {what}")
            rest(address)
            show_short("GraphQL", graphql(alex, of_now(level, number, fields)), "data", "unit")


def topic_hidden(app):
    at = Prepared(app, reports=False)
    describe(at)
    allowed = one_unit_per_level(at)
    for unit in allowed[:2]:
        at.let_sam_read(*unit)
    say(f"\nSam may read only {' and '.join(f'level {level} number {number}' for level, number in allowed[:2])}. "
        "Alex may read everything. A Feature can be opened by somebody who may read a unit it belongs to.")
    lists = {
        "Features in progress": lambda level, number: of_day(level, number, MORE_OF_A_DAY["Features in progress"][0]),
        "Feature sizes": lambda level, number: of_range(level, number, MORE_OF_A_RANGE["Feature sizes"][0]),
    }
    for level, number in allowed[:2]:
        say(f"\n== Level {level}, number {number} ({at.units[level][number]})")
        for what, question in lists.items():
            say(f"  {what}")
            for who in ("Alex", "Sam"):
                show_short(who, graphql(at.keys[who], question(level, number)), "data", "unit")


def topic_refusals(app):
    at = Prepared(app, reports=False)
    describe(at)
    allowed = one_unit_per_level(at)[0]
    at.let_sam_read(*allowed)
    sam, alex = at.keys["Sam"], at.keys["Alex"]
    say(f"\nSam may read only level {allowed[0]} number {allowed[1]}. Alex may read everything.")
    questions = {"a range": lambda level, number: of_range(level, number, "throughput { total } arrivals { total }"),
                 "a day": lambda level, number: of_day(level, number, "totalWorkItemAge itemsInProgress { id name }"),
                 "a range, the later metrics": lambda level, number: of_range(
                     level, number, " ".join(fields for fields, _ in MORE_OF_A_RANGE.values() if "comparison {" not in fields)),
                 "a day, the later metrics": lambda level, number: of_day(
                     level, number, " ".join(fields for fields, _ in MORE_OF_A_DAY.values())),
                 "the present": lambda level, number: of_now(level, number, " ".join(fields for fields, _ in OF_NOW.values()))}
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
                     "withinSle { closedCount }", "timePerState { states { state } }", "flowEfficiency { waitDays }",
                     "blockedCounts { blockedCount }", "estimateAgainstCycleTime { status }"):
            show(f"level {level}, number {number}, {name}", graphql(alex, of_range(level, number, name, TO, FROM)))
    say("\n== The time in one state, without naming the state")
    for level, number in one_unit_per_level(at):
        for state in ('""', '"  "'):
            show(f"level {level}, number {number}, state {state}", graphql(alex, of_range(
                level, number, f"timeInState(state: {state}) {{ items {{ days }} }}")))
    show(f"for comparison, from {TO} to {TO}", graphql(alex, of_range(*allowed, "throughput { total }", TO, TO)))


def topic_other_levels(app):
    at = Prepared(app, reports=False)
    alex = at.keys["Alex"]
    asked = {
        "the size chart": f"processBehaviour(metric: FEATURE_SIZE) {{ {LIMITS} }}",
        "the size chart over time": "processBehaviourOverTime(metric: FEATURE_SIZE) { recordedAt average }",
        "throughput over time": "processBehaviourOverTime(metric: THROUGHPUT) { recordedAt average }",
        "closed items": "cycleTimes { items { id name } percentiles { value } }",
        "Feature sizes": "featureSizes { hiddenCount items { id name size } }",
        "size against estimate": "sizeAgainstEstimate { status featureEstimations { featureId } }",
        "Features worked on compared": "featuresWorkedOnComparison { count }",
        "blocked items over time": "blockedCounts { blockedCount }",
        "items to pick for the time per state": "timePerStateCandidates { workItemId }",
    }
    say("Asked by Alex, who may read everything. Some metrics exist only on level 1, some only above it.")
    for level, number in one_unit_per_level(at):
        say(f"\n== Level {level}, number {number} ({at.units[level][number]})")
        for when, start, end in ((f"{FROM} to {TO}", FROM, TO),
                                 ("a range long before the first item", "1999-01-01", "1999-01-30")):
            say(f"  {when}")
            for what, fields in asked.items():
                show_short(what, graphql(alex, of_range(level, number, fields, start, end)), "data", "unit", "flowMetrics")
        for when, day in ((TO, TO), ("a day long before the first item", "1999-01-30")):
            say(f"  {when}")
            show_short("Features in progress", graphql(alex, of_day(level, number, MORE_OF_A_DAY["Features in progress"][0], day)),
                       "data", "unit", "flowMetricsOn")
        say("  now")
        for what, (fields, _) in OF_NOW.items():
            show_short(what, graphql(alex, of_now(level, number, fields)), "data", "unit")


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


def topic_page_requests(app):
    at = Prepared(app, reports=False)
    shared = set(at.shared)
    units = [next({"level": level, "number": number, "name": name} for number, name in held.items()
                  if (level, number) not in shared) for level, held in at.units.items()]
    say("Alex, who may do everything, opens a unit on each level in a browser: every tab, every category of the Metrics tab, "
        "and a backtest where the page offers one. Below each step stands every request the pages sent to the API; for "
        "/api/graphql the names of the questions follow in brackets.")
    in_a_browser("flow-metrics-page-requests.mjs", at.keys["Alex"], "page-requests", units=units)


run_topic({"numbers": topic_numbers, "more-numbers": topic_more_numbers, "hidden": topic_hidden,
           "refusals": topic_refusals, "other-levels": topic_other_levels,
           "compression": topic_compression, "page-requests": topic_page_requests}, TOPIC, __doc__)
