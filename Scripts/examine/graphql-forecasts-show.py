"""Asks a real, throwaway Lighthouse for forecasts and for new forecasts, and prints what a user sees and what a caller
gets back.

Usage: graphql-forecasts-show <topic>
  same-results      manual, new item, backtest and reality check forecast of one unit, over REST and over GraphQL, each
                    asked twice so that the spread between two random runs shows
  picked-day        the same day sent to REST with several times of day and time zones, beside the day sent to GraphQL
  refusals          the four forecasts asked without the right to read the unit, for a stored number and for a number no
                    unit has, whole answers compared; somebody who may read everything asks for a missing number
  other-levels      the four forecasts on every level, also on the levels that have none
  backtest-reasons  backtest dates that do not fit, the reason over REST beside the reason over GraphQL
  too-little-data   the four forecasts of a unit with no history, over REST and GraphQL
  new-forecast      asking for a new forecast on every level and over REST, twice in a row, and without the right or for a
                    missing unit; what appears in the refresh history and in the dates of the stored forecasts
  check-in-the-log  reality checks over REST and GraphQL and the lines the server writes for them in its log
  deprecated        which forecast addresses the API description of the running server marks as deprecated
  many-at-once      one request that asks for one to nine forecasts at once
  page-requests     every request the Forecast tab sends and the headings it shows, in three time zones, also near midnight
  page-late         an earlier answer held back until after a newer one, for each of the four forecasts
  page-failures     each forecast failing after it succeeded: lost connection, server error, refusal
  page-readers      the Forecast tab of a unit with no history, of a level without forecasts, of a missing unit and for
                    somebody who may not read the unit
  page-late-check   a reality check held back until after a newer one that was run with another choice of the filter
  page-update       saving the quick settings of a unit: the requests, whether the forecasts became newer, and the pages
                    of the units above before and after
  page-before       the pages from before the forecasts moved to GraphQL beside the current ones, on the same server: each
                    kind of failure, backtest dates that do not fit, and a unit with no history. Takes a few minutes

It builds the checked-out version, runs it the way a release runs, on its own port with its own database, and removes
everything at the end. It prints what was sent and what came back, and judges nothing.
"""
import datetime
import json
import subprocess
import sys
import time

import throwaway_lighthouse as tl
from throwaway_lighthouse import MISSING, Prepared, ask, configure, in_a_browser, run_topic, say, show, show_differences

REPO = sys.argv[1]
TOPIC = sys.argv[2] if len(sys.argv) > 2 else ""
configure(REPO, 5298, "graphql-forecasts-show")

TODAY = datetime.date.today()
NO_HISTORY = 990
# The commit before the first one of the change that moved the forecasts to GraphQL.
BEFORE = "03ffa25e8"
A_FILTER = {"version": 1, "mode": "and", "conditions": [{"fieldKey": "workitem.type", "operator": "equals", "value": "Bug"}]}


def day(offset):
    return (TODAY + datetime.timedelta(days=offset)).isoformat()


def graphql(key, text):
    return ask(key, "/api/graphql", "POST", {"query": text})


def of_unit(level, number, field):
    return f"{{ unit(level: {level}, number: {number}) {{ {field} }} }}"


def update_of(level, number):
    return f"mutation {{ updateForecasts(unit: {{ level: {level}, number: {number} }}) {{ requested }} }}"


FIGURES = {
    "manual forecast": "dates { percentile expectedDate beyondHorizon } itemCounts { percentile count } likelihood "
                       "filterApplied hasSufficientData",
    "new item forecast": "itemCounts { percentile count }",
    "backtest": "backtest { percentiles { percentile count } actualThroughput filterApplied } refusal { reason }",
    "reality check": "anchorDate denominator { runsAttempted runsEvaluated scoresEvaluated } soundWindow { soundWindowDays "
                     "determination } levelCoverage { confidenceLevel heldCount reading } cells { horizonDays "
                     "samplingWindowDays sufficiency { isSufficient reason } forecast { probability value } actualCompleted "
                     "outcome }",
}


def manual_field(items=20, target=None):
    given = [] if items is None else [f"remainingItems: {items}"]
    given += [] if target is None else [f'targetDate: "{target}"']
    arguments = f"({', '.join(given)})" if given else ""
    return f"manualForecast{arguments} {{ {FIGURES['manual forecast']} }}"


def new_item_field():
    return (f'newItemForecast(historyFrom: "{day(-30)}", historyTo: "{day(0)}", targetDate: "{day(30)}", '
            f'itemTypes: ["User Story", "Bug"]) {{ {FIGURES["new item forecast"]} }}')


def backtest_field(start=-60, end=-30, history_from=-150, history_to=-60):
    return (f'backtest(input: {{ startDate: "{day(start)}", endDate: "{day(end)}", historicalStartDate: "{day(history_from)}", '
            f'historicalEndDate: "{day(history_to)}" }}) {{ {FIGURES["backtest"]} }}')


def reality_field(choice=None):
    arguments = f"(filter: {choice})" if choice else ""
    return f"realityCheck{arguments} {{ {FIGURES['reality check']} }}"


def backtest_body(start=-60, end=-30, history_from=-150, history_to=-60):
    return {"startDate": day(start), "endDate": day(end), "historicalStartDate": day(history_from),
            "historicalEndDate": day(history_to)}


# For each of the four forecasts: the GraphQL field, the REST address and the body REST is sent.
def questions():
    return {
        "manual forecast": (manual_field(target=day(30)), "manual", {"remainingItems": 20, "targetDate": day(30)}),
        "new item forecast": (new_item_field(), "itemprediction",
                              {"startDate": day(-30), "endDate": day(0), "targetDate": day(30),
                               "workItemTypes": ["User Story", "Bug"]}),
        "backtest": (backtest_field(), "backtest", backtest_body()),
        "reality check": (reality_field(), "reality-check", {}),
    }


def rest(key, address, number, body=None):
    return ask(key, f"/api/latest/forecast/{address}/{number}", "POST", body)


def in_short(value, key=""):
    """A long list of the reality check is cut to its length and its first two entries."""
    if isinstance(value, list) and key in ("cells", "scoredPeriods") and len(value) > 2:
        return {"entries": len(value), "first two": [in_short(entry) for entry in value[:2]]}
    if isinstance(value, list):
        return [in_short(entry) for entry in value]
    if isinstance(value, dict):
        return {name: in_short(entry, name) for name, entry in value.items()}
    return value


def show_short(what, answer):
    try:
        body = json.loads(answer["body"])
    except ValueError:
        show(what, answer)
        return
    if isinstance(body, dict) and body.get("data") and body["data"].get("unit") and "errors" not in body:
        body = body["data"]["unit"]
    say(f"    {what}: status {answer['status']}, {json.dumps(in_short(body), ensure_ascii=False)[:1500]}")


def unshared(at, level):
    """A number that only one unit has: the REST address of a level above level 1 does not say which level is meant."""
    shared = {number for _, number in at.shared}
    return min(set(at.units[level]) - shared - {NO_HISTORY})


def leaf_unit(at):
    return min(set(at.units[1]) - {NO_HISTORY})


def give_the_items_a_day_of_creation(stopped):
    stopped.sql('UPDATE "WorkItems" SET "CreatedDate"="StartedDate" WHERE "CreatedDate" IS NULL')


def prepared(app, also=lambda stopped: None):
    def arrange(stopped):
        give_the_items_a_day_of_creation(stopped)
        also(stopped)

    at = Prepared(app, reports=False, before_sign_in=arrange)
    say("The instance: the product's own demo data for three levels. Days are counted from today, " + day(0) + ".")
    say("The demo work items have no day of creation, which the new item forecast counts. This command gave each one the day it was started.")
    for level, number in at.every_unit():
        say(f"  level {level}, number {number}: {at.units[level][number]}")
    return at


def with_a_unit_without_history(app):
    return prepared(app, also=lambda stopped: stopped.copy_unit(
        1, min(row[0] for row in stopped.sql('SELECT "Id" FROM "Units" WHERE "LevelId"=1')), NO_HISTORY, "No history"))


def topic_same_results(app):
    at = prepared(app)
    alex, number = at.keys["Alex"], leaf_unit(at)
    say(f"\nAsked by Alex, who may read everything, for level 1, number {number}. Each question twice each way.")
    for what, (field, address, body) in questions().items():
        say(f"\n== {what}\n    GraphQL: {of_unit(1, number, field)[:220]}...\n    REST: POST forecast/{address}/{number} {body}")
        for run in (1, 2):
            show_short(f"REST run {run}   ", rest(alex, address, number, body))
            show_short(f"GraphQL run {run}", graphql(alex, of_unit(1, number, field)))


def topic_picked_day(app):
    at = prepared(app)
    alex, number = at.keys["Alex"], leaf_unit(at)
    picked = day(21)
    say(f"\nThe picked day is {picked}. REST is sent it as it may arrive from a browser; GraphQL takes a day only.")
    for sent in (picked, f"{picked}T00:00:00", f"{picked}T23:59:59", f"{picked}T23:30:00+02:00",
                 f"{picked}T00:30:00-08:00", f"{picked}T12:00:00Z"):
        say(f"\n== manual forecast, REST targetDate {sent}, no remaining items")
        show_short("REST   ", rest(alex, "manual", number, {"targetDate": sent}))
        show_short("REST with 20 items   ", rest(alex, "manual", number, {"targetDate": sent, "remainingItems": 20}))
    say(f"\n== GraphQL targetDate {picked}")
    show_short("GraphQL   ", graphql(alex, of_unit(1, number, manual_field(items=None, target=picked))))
    show_short("GraphQL with 20 items   ", graphql(alex, of_unit(1, number, manual_field(target=picked))))
    say("\n== GraphQL sent a day with a time")
    show_short("GraphQL", graphql(alex, of_unit(1, number, manual_field(target=f"{picked}T23:30:00"))))
    say("\n== new item forecast: REST with times of day, GraphQL with days")
    for start, end, target in ((day(-30), day(0), picked), (f"{day(-30)}T23:00:00", f"{day(0)}T01:00:00", f"{picked}T23:30:00")):
        show_short(f"REST {start} to {end}, target {target}", rest(alex, "itemprediction", number, {
            "startDate": start, "endDate": end, "targetDate": target, "workItemTypes": ["User Story", "Bug"]}))
    show_short("GraphQL", graphql(alex, of_unit(1, number, new_item_field().replace(day(30), picked))))


def topic_refusals(app):
    at = prepared(app)
    alex, sam, number = at.keys["Alex"], at.keys["Sam"], leaf_unit(at)
    other = max(set(at.units[1]) - {NO_HISTORY, number})
    at.let_sam_read(1, other)
    say(f"\nSam may read only level 1, number {other}. Level 1, number {number} exists; number {MISSING} does not.")
    for what, (field, address, body) in questions().items():
        say(f"\n== {what}")
        show_short("Sam, a unit Sam may read", graphql(sam, of_unit(1, other, field)))
        for name, send in (("GraphQL", lambda key, unit: graphql(key, of_unit(1, unit, field))),
                           ("REST", lambda key, unit: rest(key, address, unit, body))):
            answers = [send(sam, unit) for unit in (number, MISSING)]
            show(f"{name}, Sam, stored unit {number}", answers[0])
            show(f"{name}, Sam, missing number {MISSING}", answers[1])
            show_differences(*answers)
            show(f"{name}, Alex, missing number {MISSING}", send(alex, MISSING))
        show("GraphQL without sign-in", graphql(None, of_unit(1, number, field)))


def topic_other_levels(app):
    at = prepared(app)
    alex = at.keys["Alex"]
    for level, number in [(1, leaf_unit(at))] + [(level, unshared(at, level)) for level in (2, 3)]:
        say(f"\n== Level {level}, number {number} ({at.units[level][number]})")
        for what, (field, address, body) in questions().items():
            say(f"  {what}")
            show_short("GraphQL", graphql(alex, of_unit(level, number, field)))
            show_short("REST (knows units of level 1 only)", rest(alex, address, number, body))


def topic_backtest_reasons(app):
    at = prepared(app)
    alex, number = at.keys["Alex"], leaf_unit(at)
    for what, dates in {
            "start 13 days ago": (-13, 1, -100, -13),
            "start 14 days ago, end 14 days later": (-14, 0, -100, -14),
            "end 13 days after start": (-40, -27, -100, -40),
            "history ends after the start": (-60, -30, -150, -59),
            "history starts on the day it ends": (-60, -30, -60, -60),
            "history starts after it ends": (-60, -30, -70, -80),
            "start in the future and everything wrong": (5, 6, 10, 9),
    }.items():
        say(f"\n== {what}: {backtest_body(*dates)}")
        show_short("REST   ", rest(alex, "backtest", number, backtest_body(*dates)))
        show_short("GraphQL", graphql(alex, of_unit(1, number, backtest_field(*dates))))


def topic_too_little_data(app):
    at = with_a_unit_without_history(app)
    alex = at.keys["Alex"]
    say(f"\nLevel 1, number {NO_HISTORY} has no work items at all. For comparison, number {leaf_unit(at)} has history.")
    for number in (NO_HISTORY, leaf_unit(at)):
        say(f"\n== number {number}")
        for what, (field, address, body) in questions().items():
            say(f"  {what}")
            show_short("REST   ", rest(alex, address, number, body))
            show_short("GraphQL", graphql(alex, of_unit(1, number, field)))
    say("\n== a backtest whose history lies before the first item, unit with history")
    show_short("REST   ", rest(alex, "backtest", leaf_unit(at), backtest_body(-60, -30, -4000, -3900)))
    show_short("GraphQL", graphql(alex, of_unit(1, leaf_unit(at), backtest_field(-60, -30, -4000, -3900))))


def refresh_history(key):
    answer = ask(key, "/api/latest/systeminfo/refreshlog")
    try:
        entries = json.loads(answer["body"])
        return [entry for entry in entries if str(entry.get("type")).lower() in ("forecast", "2")]
    except (ValueError, AttributeError):
        show("the refresh history could not be read", answer)
        return []


def when_quiet(key):
    """The forecast entries of the refresh history, once no new one has appeared for five seconds."""
    seen, unchanged = refresh_history(key), 0
    for _ in range(90):
        time.sleep(1)
        now = refresh_history(key)
        unchanged = unchanged + 1 if len(now) == len(seen) else 0
        seen = now
        if unchanged == 5:
            break
    return seen


def stored_forecasts(key):
    """For each upper unit the earliest and latest time at which a shown Feature forecast was made."""
    answer = ask(key, "/api/latest/features")
    made = {}
    try:
        for feature in json.loads(answer["body"]):
            for unit in feature.get("projects", []):
                made.setdefault(f"{unit['id']} {unit['name']}", []).append(feature["lastUpdated"])
    except (ValueError, KeyError, TypeError):
        show("the Features could not be read", answer)
    return {unit: (min(times), max(times)) for unit, times in sorted(made.items())}


def show_stored(key, when):
    say(f"    stored forecasts of Features {when} (upper unit: oldest, newest; 0001-01-01 = the Feature list gives no date):")
    for unit, (oldest, newest) in stored_forecasts(key).items():
        say(f"      {unit}: {oldest}, {newest}")


def asked(key, what, send, *answered_by):
    before = {entry["id"] for entry in when_quiet(key)}
    say(f"\n== {what}")
    show_stored(key, "before")
    answers = []
    for who in answered_by:
        sent = datetime.datetime.now(datetime.timezone.utc)
        answers.append((f"{who} (asked at {sent:%H:%M:%S.%f})", send()))
    for who, answer in answers:
        show(who, answer)
    new = [entry for entry in when_quiet(key) if entry["id"] not in before]
    say(f"    new forecast entries in the refresh history: {len(new)}")
    for entry in new:
        say("      " + ", ".join(f"{name}={entry.get(name)}" for name in
                                  ("entityName", "entityId", "executedAt", "success", "skipped", "cancelled", "itemCount")))
    show_stored(key, "after")
    asked_for = {str(entry.get("entityId")) for entry in new}
    for unit, (oldest, _) in stored_forecasts(key).items():
        if unit.split(" ")[0] in asked_for and not oldest.startswith("0001"):
            made = datetime.datetime.fromisoformat(oldest[:26].rstrip("Z") + "+00:00")
            say(f"    {unit}: every stored forecast was made after the last request was sent: {'yes' if made > sent else 'NO'}")


def topic_new_forecast(app):
    at = prepared(app)
    alex, sam = at.keys["Alex"], at.keys["Sam"]
    units = [(1, leaf_unit(at)), (2, unshared(at, 2)), (3, unshared(at, 3))]
    for level, number in units:
        asked(alex, f"Alex asks over GraphQL for level {level}, number {number}: {update_of(level, number)}",
              lambda: graphql(alex, update_of(level, number)), "answer")
    asked(alex, "the same again at once, twice in a row, nothing changed (level 1)",
          lambda: graphql(alex, update_of(*units[0])), "first answer", "second answer")
    asked(alex, "the same again after the last one had ended, nothing changed (level 1)",
          lambda: graphql(alex, update_of(*units[0])), "answer")
    asked(alex, f"REST, level 1: POST forecast/update-portfolios-for-team/{units[0][1]}",
          lambda: ask(alex, f"/api/latest/forecast/update-portfolios-for-team/{units[0][1]}", "POST"), "answer")
    asked(alex, "the same over REST at once, twice in a row, nothing changed (level 1)",
          lambda: ask(alex, f"/api/latest/forecast/update-portfolios-for-team/{units[0][1]}", "POST"), "first answer", "second answer")
    asked(alex, f"REST, level above: POST forecast/update/{units[1][1]}",
          lambda: ask(alex, f"/api/latest/forecast/update/{units[1][1]}", "POST"), "answer")
    for level, number in units[:2]:
        at.let_sam_read(level, number)
    say("\nSam may now read, and not change, the units above on level 1 and 2.")
    for level, number in units[:2]:
        asked(alex, f"Sam asks over GraphQL for level {level}, number {number}",
              lambda: graphql(sam, update_of(level, number)), "answer")
    asked(alex, "Sam asks over REST for the same two units",
          lambda: ask(sam, f"/api/latest/forecast/update-portfolios-for-team/{units[0][1]}", "POST"), "level 1")
    asked(alex, "Sam, REST, upper unit", lambda: ask(sam, f"/api/latest/forecast/update/{units[1][1]}", "POST"), "answer")
    asked(alex, f"Sam asks for level 3, number {units[2][1]}, which Sam may not even read",
          lambda: graphql(sam, update_of(*units[2])), "answer")
    for level in (1, 2, 3):
        asked(alex, f"Alex asks for level {level}, number {MISSING}, which no unit has",
              lambda: graphql(alex, update_of(level, MISSING)), "answer")
    asked(alex, "REST, missing numbers", lambda: ask(alex, f"/api/latest/forecast/update/{MISSING}", "POST"), "upper unit")
    show("REST, missing leaf unit", ask(alex, f"/api/latest/forecast/update-portfolios-for-team/{MISSING}", "POST"))


def topic_check_in_the_log(app):
    at = prepared(app)
    alex, number = at.keys["Alex"], leaf_unit(at)
    lines = lambda: [line for line in app.log().splitlines() if "Reality check" in line]
    sent = [("REST, no choice", lambda: rest(alex, "reality-check", number, {})),
            ("REST, filter on", lambda: rest(alex, "reality-check", number, {"applyFilterOverride": True})),
            ("REST, filter off", lambda: rest(alex, "reality-check", number, {"applyFilterOverride": False})),
            ("GraphQL, no choice", lambda: graphql(alex, of_unit(1, number, reality_field()))),
            ("GraphQL, filter ON", lambda: graphql(alex, of_unit(1, number, reality_field("ON")))),
            ("GraphQL, filter OFF", lambda: graphql(alex, of_unit(1, number, reality_field("OFF"))))]
    for what, send in sent:
        before = len(lines())
        answer = send()
        time.sleep(1)
        say(f"\n  {what}: status {answer['status']}; log lines added:")
        for line in lines()[before:]:
            say(f"    {line}")


def topic_deprecated(app):
    at = prepared(app)
    answer = ask(at.keys["Alex"], "/swagger/v1/swagger.json")
    if answer["status"] == 200 and '"paths"' in answer["body"]:
        say("\nFrom the running server, GET /swagger/v1/swagger.json:")
        paths = json.loads(answer["body"])["paths"]
    else:
        say(f"\nThe running server answered {answer['status']} for /swagger/v1/swagger.json; "
            "from the checked-in Lighthouse.Backend/openapi/v1.json instead:")
        with open(f"{REPO}/Lighthouse.Backend/openapi/v1.json", encoding="utf-8") as file:
            paths = json.load(file)["paths"]
    before = json.loads(subprocess.run(["git", "-C", REPO, "show", f"{BEFORE}:Lighthouse.Backend/openapi/v1.json"], check=True,
                                       capture_output=True, text=True).stdout)["paths"]
    marks = [{(verb.upper(), path) for path, verbs in description.items() for verb, held in verbs.items()
              if isinstance(held, dict) and held.get("deprecated")} for description in (before, paths)]
    say(f"  Of all addresses, marked since commit {BEFORE}, from before the forecasts moved to GraphQL:")
    for verb, path in sorted(marks[1] - marks[0]):
        say(f"    {verb} {path}")
    say(f"  No longer marked: {sorted(marks[0] - marks[1]) or 'none'}")
    say("  Every address with the word forecast in it:")
    for path, verbs in sorted(paths.items()):
        if "forecast" in path.lower():
            for verb, held in verbs.items():
                say(f"  {'deprecated    ' if held.get('deprecated') else 'NOT deprecated'} {verb.upper()} {path}")


def topic_many_at_once(app):
    at = prepared(app)
    alex, number = at.keys["Alex"], leaf_unit(at)
    for count in (1, 2, 4, 5, 9):
        fields = " ".join(f"f{index}: {manual_field(items=index + 1)}" for index in range(count))
        answer = graphql(alex, of_unit(1, number, fields))
        say(f"\n  one request with {count} manual forecasts: status {answer['status']}, {len(answer['body'])} characters: "
            f"{answer['body'][:300]}")
    four = " ".join(field for field, _, _ in questions().values())
    answer = graphql(alex, of_unit(1, number, four))
    say(f"\n  one request with the four kinds of forecast: status {answer['status']}: {answer['body'][:300]}")


def screen(at, scenario, who="Alex", **details):
    in_a_browser("forecast-page-requests.mjs", at.keys[who], scenario, **details)


def page_topic(scenario):
    def run(app):
        at = prepared(app)
        screen(at, scenario, unit=leaf_unit(at))

    return run


def topic_page_readers(app):
    at = with_a_unit_without_history(app)
    number = leaf_unit(at)
    say(f"\n-- Alex: a unit with no history, a level without forecasts, a missing unit")
    screen(at, "readers", units=[(1, NO_HISTORY), (2, unshared(at, 2)), (1, MISSING)])
    say(f"\n-- Sam, who may not read level 1, number {number}")
    screen(at, "readers", who="Sam", units=[(1, number), (1, MISSING)])
    at.let_sam_read(1, number)
    say(f"\n-- Sam, who may now read it and not change it")
    screen(at, "readers", who="Sam", units=[(1, number)])


def topic_page_update(app):
    at = prepared(app)
    alex = at.keys["Alex"]
    above = sorted(set(at.units[2]) - set(at.units[1]))
    for level, number in ((1, leaf_unit(at)), (2, unshared(at, 2))):
        before = {entry["id"] for entry in when_quiet(alex)}
        say(f"\n== Level {level}, number {number} ({at.units[level][number]})")
        show_stored(alex, "before")
        say("    the pages of the units on level 2 before:")
        screen(at, "features", units=above)
        screen(at, "update", level=level, unit=number)
        new = [entry for entry in when_quiet(alex) if entry["id"] not in before]
        say(f"    new forecast entries in the refresh history: {[entry.get('entityName') for entry in new]}")
        show_stored(alex, "after")
        say("    the pages of the units on level 2 after:")
        screen(at, "features", units=above)


def topic_page_late_check(app):
    def give_every_leaf_unit_a_filter(stopped):
        for table in ("Units", "LeafCapacities"):
            where = ' WHERE "LevelId"=1' if table == "Units" else ""
            stopped.sql(f'UPDATE "{table}" SET "ForecastFilterRuleSetJson"=?{where}', (json.dumps(A_FILTER),))

    at = prepared(app, also=give_every_leaf_unit_a_filter)
    say("\nEvery unit on level 1 has a forecast filter that leaves out items of the type Bug.")
    screen(at, "late-check", unit=leaf_unit(at))


def outcomes_of(at):
    seen = subprocess.run(["node", f"{REPO}/Scripts/examine/forecast-page-requests.mjs", REPO, tl.URL, "outcomes"], text=True,
                          capture_output=True, env=dict(tl.os.environ, EXAMINE_KEY=at.keys["Alex"], EXAMINE_DETAILS=json.dumps(
                              {"unit": leaf_unit(at), "noHistory": NO_HISTORY})))
    if seen.returncode:
        raise SystemExit(f"the browser stopped: {seen.stdout[-600:]} {seen.stderr[-1500:]}")
    found = [json.loads(line.removeprefix("OUTCOME ")) for line in seen.stdout.splitlines() if line.startswith("OUTCOME ")]
    return {entry["name"]: entry["text"] for entry in found}


def topic_page_before(app):
    at = with_a_unit_without_history(app)
    say(f"\n(building the pages of commit {BEFORE}, from before the forecasts moved to GraphQL)")
    earlier = tl.pages_of(BEFORE, app.folder)
    now = outcomes_of(at)
    app.stop()
    app.use_pages(earlier)
    app.start(sign_in=True)
    before = outcomes_of(at)
    say(f"{len(before)} outcomes on the earlier pages, {len(now)} on the current ones, same server, same data. "
        "The refusal is what the server says to each: 404 over REST, not-allowed over GraphQL.")
    for name in dict.fromkeys([*before, *now]):
        old, new = before.get(name, "(not seen)"), now.get(name, "(not seen)")
        say(f"\n== {name}: {'THE SAME' if old == new else 'DIFFERENT'}")
        if old == new:
            say(f"    both: {old}")
        else:
            say(f"    earlier pages: {old}\n    current pages: {new}")


run_topic({"same-results": topic_same_results, "picked-day": topic_picked_day, "refusals": topic_refusals,
           "other-levels": topic_other_levels, "backtest-reasons": topic_backtest_reasons,
           "too-little-data": topic_too_little_data, "new-forecast": topic_new_forecast,
           "check-in-the-log": topic_check_in_the_log, "deprecated": topic_deprecated,
           "many-at-once": topic_many_at_once, "page-requests": page_topic("requests"), "page-late": page_topic("late"),
           "page-failures": page_topic("failures"), "page-readers": topic_page_readers,
           "page-late-check": topic_page_late_check, "page-before": topic_page_before, "page-update": topic_page_update}, TOPIC, __doc__)
