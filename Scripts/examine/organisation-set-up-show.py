"""Shows what a real, throwaway Lighthouse does with the organisation's set-up over GraphQL, over REST and in the app.

Usage: organisation-set-up-show <topic>
  words             a word is changed and read back over GraphQL, REST and on several pages by an admin and by a person
                    without rights; then the read of the words is refused and the same pages are opened
  words-refused     a word, a blackout day, a recurring rule and a level name changed by an admin without Premium and by
                    a person with Premium who is no admin
  calendar          blackout days and recurring rules read, added, changed and removed by several people
  calendar-in-charts  throughput and a forecast of demo data as a blackout day and a recurring rule are added, changed
                    and removed
  freshness-and-switches  data freshness per level, starting a refresh, every switch turned over, with and without Premium
  levels            a level added, renamed and removed, then the refusals
  item-types        a type added to and removed from a level of a connection
  item-types-trouble  types changed by someone else meanwhile; the units of a type cannot be loaded
  mapping-copy      one connection's mapping previewed and copied onto another, and every way a copy is refused
  defaults          a level's defaults saved with invalid entries beside valid ones, then a valid save
  rest              the REST addresses: each answer beside the one the version before gave to the same call (kept in
                    organisation-set-up-rest-before.json), agreement with the app and GraphQL, and their deprecated mark

It builds the checked-out version, runs it the way a release runs, on its own port with its own database, and removes
everything at the end. No real tracker is reached. It prints what was sent and what came back, and judges nothing.
"""
import datetime
import json
import os
import re
import sys
import threading
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from urllib.parse import quote

from throwaway_lighthouse import MISSING, Lighthouse, Prepared, ask, configure, in_a_browser, run_topic, say, with_page_objects

REPO = sys.argv[1]
TOPIC = sys.argv[2] if len(sys.argv) > 2 else ""
configure(REPO, 5341, "organisation-set-up-show")
os.environ["Lighthouse__BaseUrl"] = "http://localhost:5341"

API = "/api/latest"
# Kept after the run, unlike the instance.
PICTURES = os.path.join(os.environ.get("TMPDIR", "/tmp"), "organisation-set-up-show")
REFUSAL = "{ refusal { reason message } }"
WORDS = "{ terminology { key value defaultValue namesALevel } }"
CALENDAR = ("{ blackoutPeriods { id start end description } "
            "recurringBlackoutRules { id weekdays intervalWeeks start end description summary } }")
LEVELS = "{ levels { level ordinal unitSingular unitPlural itemSingular itemPlural unitCount mappedOn } }"
FRESH = "{ dataFreshness { level maxAgeMinutes } optionalFeatures { key enabled isPremium isPreview } }"
MAPPING = ("query Mapping($id: Int!) { connectionMapping(connectionId: $id) { usesItemTypes version levels { level unitCount "
           "types { name onBothLevels } defaultsVersion offeredDefaults defaults { parentSources { kind additionalFieldId } "
           "estimation { additionalFieldId unit useNonNumericEstimation estimationCategoryValues } dependencyField "
           "sizeEstimateField featureOwnerField } } } }")


def change(name, **variables):
    kinds = {"terms": "[TermInput!]!", "id": "Int!", "start": "LocalDate!", "end": "LocalDate", "description": "String!",
             "weekdays": "[DayOfWeek!]!", "intervalWeeks": "Int!", "level": "Int!", "key": "String!", "enabled": "Boolean!",
             "maxAgeMinutes": "Int!", "unitSingular": "String!", "unitPlural": "String!", "itemSingular": "String!",
             "itemPlural": "String!", "connectionId": "Int!", "type": "String!", "version": "String!",
             "edit": "LevelDefaultsEdit!"}
    if "BlackoutPeriod" in name and "end" in variables:
        kinds["end"] = "LocalDate!"
    head = ", ".join(f"${key}: {kinds[key]}" for key in variables)
    args = ", ".join(f"{key}: ${key}" for key in variables)
    query = f"mutation Change{f'({head})' if head else ''} {{ {name}{f'({args})' if args else ''} {REFUSAL} }}"
    return name, query, variables


def day(offset):
    return (datetime.date.today() + datetime.timedelta(days=offset)).isoformat()


class Instance:
    def __init__(self, app, premium=True):
        self.app = app
        # Nothing outside this machine is to be reached by the server. Set only now: the build before this may need the network.
        os.environ["HTTPS_PROXY"] = os.environ["https_proxy"] = "http://127.0.0.1:1"
        os.environ["NO_PROXY"] = os.environ["no_proxy"] = "localhost,127.0.0.1"
        os.environ["EXAMINE_DATABASE"] = app.database
        self.at = Prepared(app, reports=False)
        self.alex, self.sam = self.at.keys["Alex"], self.at.keys["Sam"]
        say("The instance: the product's own demo data for three levels, sign-in on, Alex is System Admin, Sam has no rights. "
            "Premium licence imported.")
        for level, held in self.at.units.items():
            say(f"  level {level}: {held}")

    def without_premium(self):
        for (table,) in self.app.sql("SELECT name FROM sqlite_master WHERE type='table' AND name LIKE 'License%'"):
            self.app.sql(f'DELETE FROM "{table}"')
        self.app.stop()
        self.app.start(sign_in=False)
        self.alex = None
        say("\nThe stored licence was removed: no Premium from here on. Sign-in needs Premium, so it is off and whoever asks is admin.")

    def rest(self, key, path, method="GET", body=None, who="", show=True, cut=900):
        answer = ask(key, f"{API}{path}", method, body)
        if show:
            sent = f" sent {json.dumps(body)[:300]}" if body is not None else ""
            say(f"  REST {who}{method} {path}{sent}\n    -> {answer['status']}: {answer['body'][:cut] or '(empty)'}")
        try:
            answer["data"] = json.loads(answer["body"])
        except ValueError:
            answer["data"] = None
        return answer

    def gql(self, key, query, variables=None, who="", show=True, cut=900, what=""):
        answer = ask(key, "/api/graphql", "POST", {"query": query, "variables": variables or {}})
        if show:
            said = what or query.split("(")[0].split("{")[0].strip() or query[:60]
            sent = f" {json.dumps(variables)[:400]}" if variables else ""
            say(f"  GraphQL {who}{said}{sent}\n    -> {answer['status']}: {answer['body'][:cut]}")
        try:
            answer["data"] = json.loads(answer["body"]).get("data")
        except ValueError:
            answer["data"] = None
        return answer

    def do(self, key, operation, who=""):
        name, query, variables = operation
        return self.gql(key, query, variables, who=who, what=name)

    def screen(self, *steps, person="alex"):
        key = self.alex if person == "alex" else self.sam
        say(f"  (in the browser, as {'the admin' if person == 'alex' else 'Sam, no rights'})")
        in_a_browser("organisation-set-up-screen.mjs", None, "steps", steps=steps, person=key, env=with_page_objects(self.app))

    def word_list(self, word):
        """The whole list of words as it is stored, with one term changed."""
        terms = self.gql(self.alex, WORDS, show=False)["data"]["terminology"]
        return [{"key": t["key"], "value": word.get(t["defaultValue"], t["value"])} for t in terms if not t["namesALevel"]]

    def stored_words(self):
        return [(t["key"], t["value"]) for t in self.gql(self.alex, WORDS, show=False)["data"]["terminology"] if t["value"]]

    def levels(self, show=True):
        return self.gql(self.alex, LEVELS, show=show, cut=1600)["data"]["levels"]

    def calendar(self, who=""):
        return self.calendar_for(self.alex, who)

    def calendar_for(self, key, who):
        """No key means that nobody is signed in."""
        return self.gql(key, CALENDAR, who=who, what="read of the calendar", cut=1200)["data"]

    def connections(self):
        return self.gql(self.alex, "{ connectionChoices { id name tracker } }", show=False)["data"]["connectionChoices"]

    def mapping(self, number, show=True, cut=1800):
        return self.gql(self.alex, MAPPING, {"id": number}, show=show, cut=cut, what="connectionMapping")["data"]["connectionMapping"]


def goto(path): return ["goto", {"path": path}]
def look(what, cut=2500): return ["look", {"what": what, "cut": cut}]


STRUCTURE = "/settings/organization/terminology"
CALENDAR_PAGE = "/settings/organization/calendar"
REFRESH_PAGE = "/settings/organization/refresh-ordering"
MAPPING_PAGE = "/settings/organization/connection-mapping"


def pages(it, words):
    unit = min(it.at.units[1])
    said = ["mentions", {"words": words}]
    steps = []
    for what, path in (("the overview", "/"), ("a unit page", f"/levels/1/units/{unit}"),
                       ("that unit's metrics", f"/levels/1/units/{unit}/metrics"),
                       ("that unit's settings", f"/levels/1/units/{unit}/settings"),
                       ("Structure & terms", STRUCTURE), ("the connections' item types", MAPPING_PAGE)):
        steps += [goto(path), ["wait", {"seconds": 2}], look(what, 700), said]
    return steps


def topic_words(app):
    it = Instance(app)
    say("\n== 1. The words before")
    it.gql(it.alex, WORDS, cut=1500)
    say("\n== 2. The admin changes 'Blocked' to 'Stuck' in the app, then reloads")
    it.screen(goto(STRUCTURE), ["changeWord", {"seeded": "Blocked", "word": "Stuck"}], ["reload"], look("Structure & terms after a reload", 1800))
    say("\n== 3. And 'Cycle Time' to 'Lap Time' over GraphQL (words that name a level are renamed with the level, not here)")
    it.do(it.alex, change("saveTerminology", terms=it.word_list({"Cycle Time": "Lap Time"})))
    for key, who in ((it.alex, "as the admin: "), (it.sam, "as Sam: ")):
        it.gql(key, WORDS, who=who, cut=1500)
        it.rest(key, "/terminology/all", who=who, cut=1500)
    words = ["Blocked", "Stuck", "Cycle Time", "Lap Time"]
    dialog = ["itemsDialog", {"widget": "blocked", "words": words}]
    metrics = goto(f"/levels/1/units/{min(it.at.units[1])}/metrics")
    it.screen(*pages(it, words), metrics, dialog)
    say("  Sam gets the right to view one unit, and no other right")
    it.at.let_sam_read(1, min(it.at.units[1]))
    it.screen(*pages(it, words), metrics, dialog, person="sam")
    say("\n== 4. The read of the words is refused (every request naming the terminology answers 500)")
    it.screen(["disturb", {"word": "erminology"}], *pages(it, words))


def change_attempts(it, key, who):
    say(f"\n== {who}: a word, a blackout day, a recurring rule, a level name")
    before = (it.stored_words(), it.calendar(who="stored before, "), it.levels(show=False))
    level = before[2][0]
    it.do(key, change("saveTerminology", terms=it.word_list({"Blocked": "Refused word"})))
    it.rest(key, "/terminology", "PUT", it.word_list({"Blocked": "Refused word"}), cut=400)
    it.do(key, change("createBlackoutPeriod", start=day(3), end=day(4), description="Refused day"))
    it.rest(key, "/blackout-periods", "POST", {"start": day(3), "end": day(4), "description": "Refused day"})
    it.do(key, change("createRecurringBlackoutRule", weekdays=["FRIDAY"], intervalWeeks=1, start=day(1), description="Refused rule"))
    it.rest(key, "/recurring-blackout-rules", "POST", {"weekdays": ["Friday"], "intervalWeeks": 1, "start": day(1), "description": "Refused rule"})
    names = {"unitSingular": "Refused", "unitPlural": "Refuseds", "itemSingular": "Thing", "itemPlural": "Things"}
    it.do(key, change("renameLevel", level=level["level"], **names))
    it.rest(key, f"/levels/{level['level']}/names", "PUT", names)
    say(f"  stored words now: {it.stored_words()}")
    it.calendar(who="stored after, ")
    it.levels()


def refusal_screens(it, person):
    it.screen(goto(STRUCTURE), look("Structure & terms", 1500), ["changeWord", {"seeded": "Blocked", "word": "Refused word"}],
              look("after trying to save a word", 900), goto(CALENDAR_PAGE), look("Calendar", 1200),
              ["addBlackout", {"name": "Refused day", "start": day(3), "end": day(4)}], look("after trying to add a day", 900),
              goto(CALENDAR_PAGE),
              ["addRule", {"weekdays": ["Friday"], "intervalWeeks": 1, "startDate": day(1), "description": "Refused rule"}],
              look("after trying to add a recurring rule", 900), goto(STRUCTURE),
              ["renameLevel", {"ordinal": 1, "names": names("Refused", "Thing")}],
              look("after trying to rename a level", 900), person=person)
    say(f"  stored words now: {it.stored_words()}")
    it.calendar(who="stored now, ")
    it.levels()


def topic_words_refused(app):
    it = Instance(app)
    change_attempts(it, it.sam, "(b) Sam, Premium, no admin")
    refusal_screens(it, "sam")
    it.without_premium()
    change_attempts(it, None, "(a) the admin, no Premium")
    refusal_screens(it, "alex")


def topic_calendar(app):
    it = Instance(app)
    say("\n== 1. The admin adds a day and a rule in the app")
    it.screen(goto(CALENDAR_PAGE), look("Calendar before", 1200),
              ["addBlackout", {"name": "Company day", "start": day(-3), "end": day(-2)}],
              ["addRule", {"weekdays": ["Friday"], "intervalWeeks": 2, "startDate": day(-30), "description": "Every other Friday"}],
              ["reload"], look("Calendar after a reload", 1500))

    def readers(label):
        say(f"\n== {label}: read over GraphQL and REST")
        for key, who in ((it.alex, "admin: "), (it.sam, "Sam: "), (None, "nobody signed in: ")):
            it.calendar_for(key, who)
            it.rest(key, "/blackout-periods", who=who)
            it.rest(key, "/recurring-blackout-rules", who=who)

    readers("2. With Premium")
    say("  The other reads of the set-up, nobody signed in")
    for query in (WORDS, LEVELS, "{ connectionChoices { id name tracker } }"):
        it.gql(None, query, who="nobody signed in: ")
    it.screen(goto(CALENDAR_PAGE), look("Calendar", 1200), person="sam")
    stored = it.calendar(who="now, ")
    period, rule = stored["blackoutPeriods"][-1]["id"], stored["recurringBlackoutRules"][-1]["id"]
    operations = [
        change("createBlackoutPeriod", start=day(10), end=day(11), description="Added over GraphQL"),
        change("editBlackoutPeriod", id=period, start=day(-4), end=day(-2), description="Company days, longer"),
        change("editRecurringBlackoutRule", id=rule, weekdays=["MONDAY"], intervalWeeks=1, start=day(-10), end=day(40), description="Mondays"),
        change("editBlackoutPeriod", id=MISSING, start=day(1), end=day(1), description="No such period"),
        change("createBlackoutPeriod", start=day(9), end=day(8), description="Ends before it starts"),
        change("deleteRecurringBlackoutRule", id=rule), change("deleteBlackoutPeriod", id=period)]
    for key, who in ((it.sam, "Sam: "), (None, "nobody signed in: "), (it.alex, "admin: ")):
        say(f"\n== 3. Changes by {who}")
        for operation in operations:
            it.do(key, operation, who)
        it.calendar(who="stored afterwards, ")
    say("\n== 4. A change and a delete in the app, then a reload")
    it.screen(["goto", {"path": CALENDAR_PAGE}], ["deleteEntry", {"description": "Added over GraphQL"}], ["reload"], look("Calendar after a reload", 1200))
    it.calendar(who="stored, ")
    it.do(it.alex, change("createBlackoutPeriod", start=day(-3), end=day(-2), description="Stays for the next readers"))
    it.without_premium()
    readers("5. Without Premium")
    it.screen(goto(CALENDAR_PAGE), look("Calendar without Premium", 1200))


def topic_calendar_in_charts(app):
    it = Instance(app)
    unit = min(it.at.units[1])
    os.makedirs(PICTURES, exist_ok=True)

    def numbers(label):
        say(f"\n== {label}")
        chart = it.rest(it.alex, f"/teams/{unit}/metrics/throughput?startDate={day(-30)}&endDate={day(0)}", show=False)
        data = chart["data"] or {}
        short = {key: value for key, value in data.items() if key != "workItemsPerUnitOfTime"}
        per_day = data.get("workItemsPerUnitOfTime") or {}
        say(f"  throughput of unit {unit}, the 31 days the page shows, status {chart['status']}: {json.dumps(short)[:700]}")
        say(f"    items per day (day index: count): { {key: len(value) for key, value in per_day.items()} }")
        it.rest(it.alex, f"/forecast/manual/{unit}", "POST", {"remainingItems": 20, "targetDate": day(45)}, cut=1500)
        steps = [goto(f"/levels/1/units/{unit}/metrics")]
        for category in ("flow-metrics", "predictability"):
            picture = f"{PICTURES}/metrics-{label[0]}-{category}.png"
            steps.append(["markedDays", {"category": category, "picture": picture}])
        it.screen(*steps)

    numbers("1. Before")
    it.do(it.alex, change("createBlackoutPeriod", start=day(-9), end=day(-7), description="Three days"))
    it.do(it.alex, change("createRecurringBlackoutRule", weekdays=["TUESDAY"], intervalWeeks=1, start=day(-60), description="Tuesdays"))
    numbers("2. With a blackout period and a weekly rule")
    stored = it.calendar()
    for period in stored["blackoutPeriods"]:
        it.do(it.alex, change("editBlackoutPeriod", id=period["id"], start=day(-20), end=day(-16), description="Five other days"))
    for rule in stored["recurringBlackoutRules"]:
        it.do(it.alex, change("editRecurringBlackoutRule", id=rule["id"], weekdays=["WEDNESDAY", "THURSDAY"], intervalWeeks=1,
                              start=day(-60), description="Wednesdays and Thursdays"))
    it.calendar(who="stored now, ")
    numbers("3. Both changed: the period is five other days, the rule now names two other weekdays")
    for period in stored["blackoutPeriods"]:
        it.do(it.alex, change("deleteBlackoutPeriod", id=period["id"]))
    for rule in stored["recurringBlackoutRules"]:
        it.do(it.alex, change("deleteRecurringBlackoutRule", id=rule["id"]))
    numbers("4. Both removed again")


def topic_freshness_and_switches(app):
    it = Instance(app)
    say("\n== 1. Data freshness and the switches before")
    it.gql(it.alex, FRESH, cut=2500)
    it.screen(goto(REFRESH_PAGE), look("Refresh & ordering", 1800), ["freshness", {"level": 2, "minutes": 777}], ["reload"],
              look("after a reload", 1800))
    it.gql(it.alex, FRESH, cut=500)
    it.rest(it.alex, "/appsettings/DataFreshness")
    say("\n== 2. A person who may not")
    for operation in (change("setDataFreshness", level=1, maxAgeMinutes=5), change("setOptionalFeature", key="FeatureOrdering", enabled=True),
                      change("refreshEveryUnit")):
        it.do(it.sam, operation, "Sam: ")
    it.rest(it.sam, "/levels/refresh", "POST", who="Sam: ")
    it.screen(goto(REFRESH_PAGE), look("Refresh & ordering", 900), person="sam")
    say("\n== 3. A refresh of every unit, started from that page")
    it.screen(goto(REFRESH_PAGE), ["updateAll"], look("after Update All", 900))
    it.do(it.alex, change("refreshEveryUnit"), "again over GraphQL: ")
    say("\n== 4. Every switch turned over in the app, then reloaded")
    keys = [f["key"] for f in it.gql(it.alex, FRESH, show=False)["data"]["optionalFeatures"]]

    def turn(label):
        it.screen(goto(REFRESH_PAGE), ["switches"], *[["pressSwitch", {"key": key}] for key in keys if key != "UsageData"], ["reload"], ["switches"],
                  look(f"{label}, after a reload", 1800))
        it.gql(it.alex, FRESH, cut=2000)
        it.rest(it.alex, "/optionalfeatures", cut=2000)
        it.rest(it.alex, "/appsettings/FeatureOrdering")

    turn("with Premium")
    it.without_premium()
    turn("without Premium")
    for key in keys:
        current = it.gql(None, FRESH, show=False)["data"]["optionalFeatures"]
        enabled = next(f["enabled"] for f in current if f["key"] == key)
        it.do(None, change("setOptionalFeature", key=key, enabled=not enabled), "without Premium: ")
    it.do(None, change("setDataFreshness", level=1, maxAgeMinutes=33), "without Premium: ")
    it.gql(None, FRESH, cut=2000)


def names(unit, item):
    return {"unitSingular": unit, "unitPlural": f"{unit}s", "itemSingular": item, "itemPlural": f"{item}s"}


def topic_levels(app):
    it = Instance(app)

    unit = min(it.at.units[1])
    it.at.let_sam_read(1, unit)
    say(f"The admin gave Sam the right to read the unit {unit} on level 1, so that Sam has pages to look at.")

    def seen(label):
        say(f"\n  -- {label}")
        words = sorted({word for level in it.levels() for word in (level["unitSingular"], level["itemSingular"])})
        for person in ("alex", "sam"):
            it.screen(*pages(it, words), person=person)

    def delete_units_of(level):
        for unit in it.rest(it.alex, f"/levels/{level}/units", show=False)["data"]:
            it.rest(it.alex, f"/levels/{level}/units/{unit['id']}", "DELETE")

    say("\n== 1. Refusals with three levels: a level that is not the top, a top level that holds units, Sam")
    levels = it.levels()
    ordered = sorted(levels, key=lambda level: level["ordinal"])
    top, middle = ordered[-1]["level"], ordered[1]["level"]
    it.do(it.alex, change("removeLevel", level=middle))
    it.do(it.alex, change("removeLevel", level=ordered[0]["level"]))
    it.do(it.alex, change("removeLevel", level=top))
    it.do(it.sam, change("removeLevel", level=top), "Sam: ")
    it.do(it.sam, change("addLevel", **names("Tribe", "Goal")), "Sam: ")
    it.do(it.sam, change("renameLevel", level=top, **names("Tribe", "Goal")), "Sam: ")
    it.levels()
    say("\n== 2. The units of the top level are deleted; the empty top level is removed in the app")
    delete_units_of(top)
    it.screen(goto(STRUCTURE), look("Structure & terms", 1100), ["removeLevel"], ["reload"], look("after a reload", 1100))
    seen("after removing")
    say("\n== 3. A level added in the app")
    it.screen(goto(STRUCTURE), ["addLevel", names("Tribe", "Goal")])
    seen("after adding")
    say("\n== 4. It is renamed in the app")
    it.screen(goto(STRUCTURE), ["renameLevel", {"ordinal": 3, "names": names("Guild", "Aim")}])
    seen("after renaming")
    say("\n== 5. Without Premium: the third level is removed and added again")
    top = max(it.levels(show=False), key=lambda level: level["ordinal"])["level"]
    it.without_premium()
    it.do(None, change("removeLevel", level=top), "without Premium: ")
    it.levels()
    it.do(None, change("addLevel", **names("Tribe", "Goal")), "without Premium: ")
    it.rest(None, "/levels", "POST", names("Tribe", "Goal"), who="without Premium: ")
    it.levels()
    it.screen(goto(STRUCTURE), look("Structure & terms without Premium", 1200))


def a_used_type(it):
    """A connection of the demo data, its leaf level, a type on it and the level's word."""
    for connection in it.connections():
        mapping = it.mapping(connection["id"], show=False)
        for level in mapping["levels"]:
            if mapping["usesItemTypes"] and level["types"] and level["unitCount"]:
                word = next(l["unitSingular"] for l in it.levels(show=False) if l["level"] == level["level"])
                return connection, level["level"], level["types"][0]["name"], word
    raise SystemExit("no connection of the demo data has a level with units and item types")


def readers(it, number, level, kind):
    query = "query Readers($c: Int!, $l: Int!, $t: String!) { mappingReaders(connectionId: $c, level: $l, type: $t) { level number name } }"
    it.gql(it.alex, query, {"c": number, "l": level, "t": kind}, what="mappingReaders")


def topic_item_types(app):
    it = Instance(app)
    connection, level, used, word = a_used_type(it)
    number, name = connection["id"], connection["name"]
    say(f"\n== Connection '{name}' (number {number}), level {level} ('{word}'), a type it has: {used}")
    it.mapping(number)
    say("\n== 1. A type added in the app, then a reload")
    it.screen(goto(MAPPING_PAGE), ["addType", {"connection": name, "unit": word, "type": "Chore"}], ["reload"],
              ["mappingOf", {"connection": name}], look("after a reload", 1800))
    it.mapping(number)
    say(f"\n== 2. Removing '{used}': the dialog, Cancel")
    readers(it, number, level, used)
    it.screen(goto(MAPPING_PAGE), ["mappingOf", {"connection": name}], ["removeType", {"type": used}], look("the remove dialog", 600),
              ["cancel"], look("after Cancel", 1200))
    it.mapping(number, cut=700)
    say("\n== 3. The same, confirmed, then a reload")
    it.screen(goto(MAPPING_PAGE), ["mappingOf", {"connection": name}], ["removeType", {"type": used}], ["confirm"], ["reload"],
              ["mappingOf", {"connection": name}], look("after a reload", 1800))
    it.mapping(number)
    readers(it, number, level, used)
    say("\n== 4. A connection just created (CSV, made over REST), then one of Jira")
    for tracker in ("Csv", "Jira"):
        supported = it.rest(it.alex, "/worktrackingsystemconnections/supported", show=False)["data"]
        template = next(t for t in supported if t["workTrackingSystem"] == tracker)
        options = [{"key": o["key"], "isSecret": o.get("isSecret", False), "isOptional": o.get("isOptional", False),
                    "value": o.get("value") or ("" if o.get("isOptional") else "http://127.0.0.1:1")} for o in template.get("options") or []]
        made = it.rest(it.alex, "/worktrackingsystemconnections", "POST",
                       {"id": 0, "name": f"New {tracker}", "workTrackingSystem": tracker, "options": options,
                        "authenticationMethodKey": template.get("authenticationMethodKey")}, cut=200)
        if made["status"] not in (200, 201):
            continue
        new = made["data"]["id"]
        mapping = it.mapping(new)
        it.do(it.alex, change("addItemType", connectionId=new, level=level, type="Story", version=mapping["version"]))
        it.do(it.sam, change("addItemType", connectionId=new, level=level, type="Bug", version=mapping["version"]), "Sam: ")
        if mapping["usesItemTypes"]:
            it.screen(goto(MAPPING_PAGE), ["mappingOf", {"connection": f"New {tracker}"}], look("the new connection", 1500),
                      ["removeType", {"type": "Story"}], look("the remove dialog", 600), ["confirm"], ["reload"],
                      ["mappingOf", {"connection": f"New {tracker}"}], look("after a reload", 1500))
        it.mapping(new)


def topic_item_types_trouble(app):
    it = Instance(app)
    connection, level, used, word = a_used_type(it)
    number, name = connection["id"], connection["name"]
    version = it.mapping(number)["version"]
    say(f"\n== 1. The page is opened; someone else adds 'Chore' over GraphQL; then the admin adds 'Spike' on the open page")
    query = change("addItemType", connectionId=number, level=level, type="Chore", version=version)
    it.screen(goto(MAPPING_PAGE), ["mappingOf", {"connection": name}],
              ["somebodyElse", {"what": "someone else adds Chore", "key": it.alex, "method": "POST", "path": "/api/graphql",
                                "body": {"query": query[1], "variables": query[2]}}],
              ["addType", {"connection": name, "unit": word, "type": "Spike"}], look("after saving", 1800), ["reload"],
              ["mappingOf", {"connection": name}], look("after a reload", 1500))
    it.mapping(number)
    say("\n== 2. The same over GraphQL and REST with the old version")
    it.do(it.alex, change("addItemType", connectionId=number, level=level, type="Late", version=version))
    it.rest(it.alex, f"/connection-mappings/{number}/levels/{level}/types", "POST", {"type": "Late", "version": version})
    say(f"\n== 3. The units that read '{used}' cannot be loaded; then Retry; then the removal")
    it.screen(goto(MAPPING_PAGE), ["mappingOf", {"connection": name}], ["disturb", {"word": "mappingReaders"}],
              ["removeType", {"type": used}], ["wait", {"seconds": 8}], look("the dialog, units refused", 600), ["mend"], ["retry"],
              look("after Retry", 600), ["confirm"], ["reload"], ["mappingOf", {"connection": name}], look("after a reload", 1500))
    it.mapping(number)


def topic_defaults(app):
    it = Instance(app)
    connection, level, _, word = a_used_type(it)
    number, name = connection["id"], connection["name"]
    upper = level + 1
    fields = it.gql(it.alex, "query C($id: Int!) { connection(id: $id) { additionalFields { id displayName } } }", {"id": number})
    fields = fields["data"]["connection"]["additionalFields"]
    good = fields[0]["id"] if fields else None

    def stored(which):
        return next(l for l in it.mapping(number, cut=2500)["levels"] if l["level"] == which)

    say(f"\n== 1. Level {upper} of '{name}': invalid entries beside a valid one (additional field {good})")
    version = stored(upper)["defaultsVersion"]
    invalid = {"startUpdates": False, "version": version,
               "parentSources": [{"kind": "ADDITIONAL_FIELD", "additionalFieldId": MISSING}],
               "estimation": {"additionalFieldId": good, "useNonNumericEstimation": False, "estimationCategoryValues": [], "unit": "points"},
               "dependencyField": MISSING, "sizeEstimateField": MISSING, "featureOwnerField": MISSING}
    it.do(it.alex, change("saveLevelDefaults", connectionId=number, level=upper, edit=invalid))
    it.rest(it.alex, f"/connection-mappings/{number}/levels/{upper}/defaults", "PUT",
            {"version": version, "dependencyFieldDefinitionId": MISSING, "sizeEstimateFieldDefinitionId": MISSING,
             "featureOwnerFieldDefinitionId": MISSING}, cut=1500)
    stored(upper)
    say(f"\n== 2. On screen, level {level} ('{word}'): an estimation field chosen, removed by someone else, then Save")
    extra = it.gql(it.alex, "mutation F($c: Int!, $e: AdditionalFieldsEdit!) { saveAdditionalFields(connectionId: $c, edit: $e) "
                   "{ fields { id displayName } version refusal { reason message } } }",
                   {"c": number, "e": {"version": connection_version(it, number), "startUpdates": False,
                                       "fields": [{"id": f["id"], "displayName": f["displayName"], "reference": f["reference"]}
                                                  for f in own_fields(it, number)] + [{"displayName": "Short lived", "reference": "Custom.Short"}]}})
    made = ((extra["data"] or {}).get("saveAdditionalFields") or {}).get("fields")
    if made:
        short = next(f["id"] for f in made if f["displayName"] == "Short lived")
        it.screen(goto(MAPPING_PAGE), ["mappingOf", {"connection": name}],
                  ["chooseEstimation", {"unit": word, "field": "Short lived", "as": "points"}],
                  ["somebodyElse", {"what": "the field is removed in the database", "method": "SQL",
                                    "path": f'DELETE FROM "AdditionalFieldDefinition" WHERE "Id"={short}'}],
                  ["saveDefault", {"unit": word}], ["wait", {"seconds": 1}], ["answerDefaultQuestion"], ["wait", {"seconds": 4}], ["defaultsBlock", {"unit": word}],
                  ["reload"], ["mappingOf", {"connection": name}], ["defaultsBlock", {"unit": word}])
        stored(level)
    say("\n== 3. A valid save on screen, then a reload")
    if good:
        it.screen(goto(MAPPING_PAGE), ["mappingOf", {"connection": name}],
                  ["chooseEstimation", {"unit": word, "field": fields[0]["displayName"], "as": "days"}],
                  ["saveDefault", {"unit": word}], ["wait", {"seconds": 1}], ["answerDefaultQuestion"], ["wait", {"seconds": 2}], ["defaultsBlock", {"unit": word}])
    valid = {"startUpdates": False, "version": stored(upper)["defaultsVersion"],
             "estimation": {"additionalFieldId": good, "useNonNumericEstimation": False, "estimationCategoryValues": [], "unit": "points"}}
    it.do(it.alex, change("saveLevelDefaults", connectionId=number, level=upper, edit=valid), "valid: ")
    stored(upper)
    it.screen(goto(MAPPING_PAGE), ["mappingOf", {"connection": name}], ["reload"], ["mappingOf", {"connection": name}], look("after a reload", 2500))


def connection_version(it, number):
    return it.gql(it.alex, "query C($id: Int!) { connection(id: $id) { version } }", {"id": number}, show=False)["data"]["connection"]["version"]


def own_fields(it, number):
    query = "query C($id: Int!) { connection(id: $id) { additionalFields { id displayName reference isPredefined } } }"
    return [f for f in it.gql(it.alex, query, {"id": number}, show=False)["data"]["connection"]["additionalFields"] if not f["isPredefined"]]


REST_BEFORE = os.path.join(os.path.dirname(os.path.abspath(__file__)), "organisation-set-up-rest-before.json")
BEFORE_COMMIT = "c9fcfa99c6"
LEFT_OUT = ("ids (every field named id or ending in Id, except levelId, which is the number of a level), versions, "
            "concurrency tokens, trace ids, and dates and times (written as <date>)")

# The field that now does what an address does. Neither the deprecation mark nor the API description names it, so this
# list was written by hand by whoever built this command. None: the part has no GraphQL field for that address.
REPLACED_BY = {
    "GET /terminology/all": "query terminology",
    "PUT /terminology": "mutation saveTerminology",
    "GET /optionalfeatures": "query optionalFeatures",
    "GET /optionalfeatures/{}": "query optionalFeatures (pick the entry by its key)",
    "POST /optionalfeatures/{}": "mutation setOptionalFeature",
    "GET /appsettings/datafreshness": "query dataFreshness",
    "PUT /appsettings/datafreshness": "mutation setDataFreshness",
    "GET /appsettings/featureordering": "query optionalFeatures, as the switch FeatureOrdering",
    "PUT /appsettings/featureordering": "mutation setOptionalFeature, with the key FeatureOrdering",
    "GET /blackout-periods": "query blackoutPeriods",
    "POST /blackout-periods": "mutation createBlackoutPeriod",
    "PUT /blackout-periods/{}": "mutation editBlackoutPeriod",
    "DELETE /blackout-periods/{}": "mutation deleteBlackoutPeriod",
    "GET /recurring-blackout-rules": "query recurringBlackoutRules",
    "POST /recurring-blackout-rules": "mutation createRecurringBlackoutRule",
    "PUT /recurring-blackout-rules/{}": "mutation editRecurringBlackoutRule",
    "DELETE /recurring-blackout-rules/{}": "mutation deleteRecurringBlackoutRule",
    "GET /levels": "query levels",
    "GET /levels/mapped-on": "query levels (its field mappedOn)",
    "POST /levels": "mutation addLevel",
    "PUT /levels/{}/names": "mutation renameLevel",
    "DELETE /levels/{}": "mutation removeLevel",
    "POST /levels/refresh": "mutation refreshEveryUnit",
    "GET /levels/upgrade-notes": "query upgradeNotes",
    "POST /levels/upgrade-notes/dismissals": "mutation dismissUpgradeNote",
    "GET /connection-mappings/{}": "query connectionMapping",
    "GET /connection-mappings/proposals": "query itemTypeProposals",
    "PUT /connection-mappings/{}/starting-types": "mutation setStartingTypes",
    "GET /connection-mappings/{}/levels/{}/readers": "query mappingReaders",
    "POST /connection-mappings/{}/levels/{}/types": "mutation addItemType",
    "POST /connection-mappings/{}/levels/{}/removals": "mutation removeItemType",
    "PUT /connection-mappings/{}/levels/{}/defaults": "mutation saveLevelDefaults",
    "GET /connection-mappings/{}/copy-preview": "query mappingCopyPreview",
    "POST /connection-mappings/{}/copies": "mutation copyMapping",
}


def without_what_changes_by_itself(value):
    if isinstance(value, dict):
        return {key: without_what_changes_by_itself(held) for key, held in value.items()
                if not (key == "id" or (key.endswith("Id") and key != "levelId") or key.lower().endswith("version")
                        or key in ("traceId", "concurrencyToken"))}
    if isinstance(value, list):
        return [without_what_changes_by_itself(held) for held in value]
    if isinstance(value, str):
        return re.sub(r"\d{4}-\d{2}-\d{2}(T[\d:.]+(Z|[+-]\d\d:\d\d)?)?", "<date>", value)
    return value


def rest_answers(it):
    """The same REST calls, in the same order, for three kinds of caller. Nothing here asks GraphQL, so that a version
    without it can be asked the same."""
    def get(path):
        return json.loads(ask(it.alex, f"{API}{path}")["body"])

    for connection in get("/worktrackingsystemconnections"):
        mapping = get(f"/connection-mappings/{connection['id']}")
        used = [(level["level"], level["types"][0]["name"]) for level in mapping["levels"] if level["types"] and level["unitCount"]]
        if mapping["usesItemTypes"] and used:
            break
    else:
        raise SystemExit("no connection of the demo data has a level with units and item types")
    number, (level, kind) = connection["id"], used[0]
    blocked = next(term["key"] for term in get("/terminology/all") if term["defaultValue"] == "Blocked")
    reads = ("/terminology/all", "/optionalfeatures", "/optionalfeatures/FeatureOrdering", "/appsettings/DataFreshness",
             "/appsettings/FeatureOrdering", "/blackout-periods", "/recurring-blackout-rules", "/levels", "/levels/mapped-on",
             "/levels/upgrade-notes", f"/connection-mappings/{number}", "/connection-mappings/proposals",
             f"/connection-mappings/{number}/levels/{level}/readers?type={quote(kind)}",
             f"/connection-mappings/{number}/copy-preview?from={number}")
    answers = []

    def note(who, key, phase, path, method="GET", body=None):
        answer = ask(key, f"{API}{path}", method, body)
        try:
            told = json.loads(answer["body"])
        except ValueError:
            told = answer["body"]
        named = path.replace(f"/connection-mappings/{number}", "/connection-mappings/{connection}")
        named = named.replace(f"from={number}", "from={connection}").replace(str(MISSING), "{none such}")
        answers.append({"call": f"{who} | {phase} | {method} {named}", "status": answer["status"],
                        "body": without_what_changes_by_itself(told)})

    def ask_all(key, who):
        version = json.loads(ask(it.alex, f"{API}/connection-mappings/{number}")["body"]).get("version", "")
        rule = {"weekdays": ["Monday"], "intervalWeeks": 1, "start": day(1), "description": "REST rule"}
        period = {"start": day(2), "end": day(2), "description": "REST day"}
        writes = [("/terminology", "PUT", [{"key": blocked, "value": "Parcel"}]),
                  ("/optionalfeatures/FeatureOrdering", "POST", {"key": "FeatureOrdering", "enabled": False}),
                  ("/appsettings/DataFreshness", "PUT", {"levelId": 1, "maxAgeMinutes": 120}),
                  ("/appsettings/FeatureOrdering", "PUT", {}),
                  ("/blackout-periods", "POST", period), (f"/blackout-periods/{MISSING}", "PUT", period),
                  (f"/blackout-periods/{MISSING}", "DELETE", None),
                  ("/recurring-blackout-rules", "POST", rule), (f"/recurring-blackout-rules/{MISSING}", "PUT", rule),
                  (f"/recurring-blackout-rules/{MISSING}", "DELETE", None),
                  ("/levels", "POST", names("Tribe", "Goal")), (f"/levels/{level}/names", "PUT", names("Squad", "Task")),
                  (f"/levels/{level}", "DELETE", None), ("/levels/refresh", "POST", None),
                  ("/levels/upgrade-notes/dismissals", "POST", {}),
                  (f"/connection-mappings/{number}/starting-types", "PUT", {"levels": []}),
                  (f"/connection-mappings/{number}/levels/{level}/types", "POST", {"type": "Chore", "version": version}),
                  (f"/connection-mappings/{number}/levels/{level}/removals", "POST", {"type": "NoSuchType", "version": version}),
                  (f"/connection-mappings/{number}/levels/{level}/defaults", "PUT", {}),
                  (f"/connection-mappings/{number}/copies", "POST",
                   {"from": number, "targetVersion": version, "sourceVersion": version, "confirmedUnits": []})]
        for path in reads:
            note(who, key, "read", path)
        for path, method, body in writes:
            note(who, key, "write", path, method, body)
        for path in reads:
            note(who, key, "read after the writes", path)

    ask_all(it.sam, "Sam, no rights, with Premium")
    ask_all(it.alex, "the admin, with Premium")
    it.without_premium()
    ask_all(None, "without Premium, sign-in off (there is no person without rights then)")
    return answers


def record_rest_before(app):
    it = Instance(app)
    recorded = rest_answers(it)
    note = (f"What the REST addresses of the organisation's set-up answered before they got GraphQL fields: commit {BEFORE_COMMIT}, "
            "run on a throwaway instance with the demo data. Read by 'organisation-set-up-show rest'. Recorded by running this "
            f"command's script against a build of that commit: organisation-set-up-show.py <checkout of {BEFORE_COMMIT}> "
            f"record-rest-before. Left out: {LEFT_OUT}.")
    lines = ",\n".join(json.dumps(answer, ensure_ascii=False, separators=(",", ":")) for answer in recorded)
    with open(REST_BEFORE, "w") as kept:
        kept.write(f'{{"note":{json.dumps(note)},\n"calls":[\n{lines}\n]}}\n')
    say(f"recorded {len(recorded)} calls in {os.path.basename(REST_BEFORE)}")


def compare_with_before(it):
    with open(REST_BEFORE) as kept:
        before = {answer["call"]: answer for answer in json.load(kept)["calls"]}
    say(f"\n== 1. Every REST call of this part, beside the answer of commit {BEFORE_COMMIT} (before the GraphQL fields) to the "
        f"same call.\n   Left out of the comparison: {LEFT_OUT}.")
    differing = []
    answers = rest_answers(it)
    for now_told in answers:
        then_told = before.pop(now_told["call"], None)
        text = json.dumps(now_told["body"], ensure_ascii=False)
        if then_told == now_told:
            say(f"  {now_told['call']} -> {now_told['status']} {text[:160]}\n    same as before")
            continue
        differing.append(now_told["call"])
        was = "(the call was not recorded)" if then_told is None else \
            f"{then_told['status']} {json.dumps(then_told['body'], ensure_ascii=False)}"
        say(f"  {now_told['call']}\n    NOT the same as before\n    before: {was}\n    now:    {now_told['status']} {text}")
    say(f"\n  {len(answers)} calls made; {len(differing)} not the same as before: {differing or 'none'}")
    say(f"  recorded before and not made now: {list(before) or 'none'}")


def published_marks(it):
    say("\n== 3. The published API description: every address of this part, its deprecated mark, and the GraphQL field that now "
        "does the same.\n   Neither the mark nor the description names that field: the pairing is a list written into this "
        "command. Whether the field is in the running schema is asked of the server.")
    described = json.loads(ask(None, "/swagger/v1/swagger.json")["body"])
    def in_the_schema(kind, name):
        # The server does not describe its schema here. A field asked for without a selection is never run, and the answer
        # says whether there is a field of that name.
        answer = it.gql(it.alex, f"{kind} {{ {name} }}", show=False)
        return "does not exist" not in answer["body"]

    say(f"  (asked for a made-up field, the server says there is one: {in_the_schema('query', 'noSuchFieldAnywhere')})")
    parts = ("terminology", "optionalfeatures", "appsettings", "blackout", "/levels", "connection-mappings")
    unmarked = []
    for path, operations in sorted(described["paths"].items()):
        lower = path.lower()
        if not any(part in lower for part in parts) or "/units" in lower:
            continue
        for method, operation in operations.items():
            address = f"{method.upper()} " + re.sub(r"\{[^}]*\}", "{}", re.sub(r"^/api/(v1|latest|\{version\})", "", lower))
            if address not in REPLACED_BY:
                field = "not in this command's list"
            elif REPLACED_BY[address] is None:
                field = "no GraphQL field of its own"
            else:
                there = in_the_schema(*REPLACED_BY[address].replace(",", "").split()[:2])
                field = f"{REPLACED_BY[address]} [{'in' if there else 'NOT in'} the schema]"
            deprecated = operation.get("deprecated", False)
            if not deprecated:
                unmarked.append(f"{method.upper()} {path}")
            say(f"  {method.upper():6} {path}: deprecated={deprecated}; replaced by: {field}")
    say(f"  addresses of this part that are NOT marked deprecated: {unmarked or 'none'}")


def topic_rest(app):
    compare_with_before(Instance(app))
    app.remove()
    second = Lighthouse()
    try:
        it = Instance(second)
        number = a_used_type(it)[0]["id"]
        say("\n== 2. Changes made in the app, then the same read over REST and GraphQL (a new instance)")
        it.screen(goto(STRUCTURE), ["changeWord", {"seeded": "Blocked", "word": "Parcel"}], goto(CALENDAR_PAGE),
                  ["addBlackout", {"name": "From the app", "start": day(5), "end": day(6)}], goto(REFRESH_PAGE),
                  ["freshness", {"level": 1, "minutes": 456}])
        for path, query in (("/terminology/all", WORDS), ("/blackout-periods", CALENDAR), ("/recurring-blackout-rules", CALENDAR),
                            ("/appsettings/DataFreshness", FRESH), ("/optionalfeatures", FRESH), ("/levels", LEVELS)):
            it.rest(it.alex, path, cut=700)
            it.gql(it.alex, query, cut=900)
        it.rest(it.alex, f"/connection-mappings/{number}", cut=1500)
        it.mapping(number, cut=1500)
        published_marks(it)
    finally:
        second.remove()


class Asked(BaseHTTPRequestHandler):
    """Stands where the Jira connections point, and records what it is asked."""
    seen = []

    def do_GET(self):
        Asked.seen.append(f"{self.command} {self.path}")
        self.send_response(404)
        self.end_headers()

    do_POST = do_GET

    def log_message(self, *_):
        pass


PREVIEW = ("query Preview($c: Int!, $f: Int!) { mappingCopyPreview(connectionId: $c, from: $f) { preview { targetVersion "
           "sourceVersion levels { level unitCount types { name } } removed { level type } stopReading { level number name types } "
           "leftWithNone { level number name } alreadyTheSame } refusal { reason message } } }")
COPY = ("mutation Copy($c: Int!, $f: Int!, $t: String!, $s: String!, $u: [UnitKey!]!) { copyMapping(connectionId: $c, from: $f, "
        "targetVersion: $t, sourceVersion: $s, confirmedUnits: $u) { refusal { reason message } } }")


def topic_mapping_copy(app):
    it = Instance(app)
    server = ThreadingHTTPServer(("127.0.0.1", 5342), Asked)
    threading.Thread(target=server.serve_forever, daemon=True).start()
    supported = it.rest(it.alex, "/worktrackingsystemconnections/supported", show=False)["data"]

    def make(tracker, name):
        template = next(t for t in supported if t["workTrackingSystem"] == tracker)
        options = [{"key": o["key"], "isSecret": o.get("isSecret", False), "isOptional": o.get("isOptional", False),
                    "value": o.get("value") or ("" if o.get("isOptional") else "http://127.0.0.1:5342")}
                   for o in template.get("options") or []]
        made = ask(it.alex, f"{API}/worktrackingsystemconnections", "POST",
                   {"id": 0, "name": name, "workTrackingSystem": tracker, "options": options,
                    "authenticationMethodKey": template.get("authenticationMethodKey")})
        say(f"  connection '{name}' ({tracker}) made over REST: status {made['status']}")
        return json.loads(made["body"])["id"]

    source, target, other = make("Jira", "Jira source"), make("Jira", "Jira target"), make("Csv", "Another kind")
    for number, kind in ((source, "Story"), (source, "Spike"), (target, "Chore")):
        it.do(it.alex, change("addItemType", connectionId=number, level=1, type=kind, version=it.mapping(number, show=False)["version"]))
    source_types = [t["name"] for l in it.mapping(source, show=False)["levels"] if l["level"] == 1 for t in l["types"]]
    unit, name = min(it.at.units[1].items())
    it.app.sql('UPDATE "Units" SET "WorkTrackingSystemConnectionId"=?, "WorkItemTypes"=? WHERE "Id"=? AND "LevelId"=1',
               (target, json.dumps(["Chore", "Story"]), unit))
    say(f"In the database, the unit '{name}' was put on 'Jira target' and set to read Chore and Story. The source's level 1 "
        f"has {source_types}.")

    def reads_now():
        return it.app.sql('SELECT "WorkItemTypes" FROM "Units" WHERE "Id"=? AND "LevelId"=1', (unit,))[0][0]

    say("\n== 1. The three mappings before")
    for number in (source, target, other):
        it.mapping(number)
    before = it.mapping(target, show=False)

    def unchanged():
        same = it.mapping(target, show=False) == before
        say(f"  stored mapping of 'Jira target', compared with before: {'the same' if same else 'DIFFERENT'}; "
            f"'{name}' reads {reads_now()}")

    say("\n== 2. The dialog: what it offers, and its preview")
    it.screen(goto(MAPPING_PAGE), ["copyOpen", {"connection": "Jira target"}], ["copyFrom", {"source": "Jira source"}],
              ["wait", {"seconds": 2}], ["copyRead"])
    preview = it.gql(it.alex, PREVIEW, {"c": target, "f": source}, cut=1800)["data"]["mappingCopyPreview"]["preview"]
    it.rest(it.alex, f"/connection-mappings/{target}/copy-preview?from={source}", cut=1800)
    unchanged()
    versions = (preview["targetVersion"], preview["sourceVersion"])
    units = [{"level": u["level"], "number": u["number"]} for u in preview["stopReading"]]

    def rest_copy(key, to, frm, used):
        it.rest(key, f"/connection-mappings/{to}/copies", "POST",
                {"from": frm, "targetVersion": used[0], "sourceVersion": used[1],
                 "confirmedUnits": [{"level": u["level"], "id": u["number"]} for u in units]}, cut=600)

    def refused(label, key, to, frm, used):
        say(f"\n  -- {label}")
        it.gql(key, PREVIEW, {"c": to, "f": frm}, cut=600)
        it.rest(key, f"/connection-mappings/{to}/copy-preview?from={frm}", cut=600)
        it.gql(key, COPY, {"c": to, "f": frm, "t": used[0], "s": used[1], "u": units}, cut=600)
        rest_copy(key, to, frm, used)

    say("\n== 3. Refusals, over GraphQL and REST")
    refused("from another kind", it.alex, target, other, versions)
    refused("from itself", it.alex, target, target, (versions[0], versions[0]))
    refused(f"from {MISSING}, which no connection has", it.alex, target, MISSING, versions)
    refused("Sam, no rights", it.sam, target, source, versions)
    unchanged()
    it.screen(goto(MAPPING_PAGE), look("the item types page", 600), person="sam")

    say("\n== 4. An outdated version: the dialog is open, someone else adds a type to the target, then the admin copies")
    added = change("addItemType", connectionId=target, level=1, type="Incident", version=before["version"])
    it.screen(goto(MAPPING_PAGE), ["copyOpen", {"connection": "Jira target"}], ["copyFrom", {"source": "Jira source"}],
              ["wait", {"seconds": 2}], ["copyRead"],
              ["somebodyElse", {"what": "someone else adds Incident", "key": it.alex, "method": "POST", "path": "/api/graphql",
                                "body": {"query": added[1], "variables": added[2]}}],
              ["copyConfirm"])
    it.gql(it.alex, COPY, {"c": target, "f": source, "t": versions[0], "s": versions[1], "u": units}, cut=600)
    rest_copy(it.alex, target, source, versions)
    it.mapping(target)
    say(f"  '{name}' reads {reads_now()}")

    say("\n== 5. The copy on screen, the stored mapping, and after a reload")
    it.screen(goto(MAPPING_PAGE), ["copyOpen", {"connection": "Jira target"}], ["copyFrom", {"source": "Jira source"}],
              ["wait", {"seconds": 2}], ["copyRead"], ["copyConfirm"], look("after the copy", 1500), ["reload"],
              ["mappingOf", {"connection": "Jira target"}], look("after a reload", 1500))
    it.mapping(target)
    it.rest(it.alex, f"/connection-mappings/{target}", cut=1500)
    say(f"  '{name}' reads {reads_now()}")
    say(f"  requests that reached the stand-in: {Asked.seen or 'none'}")
    server.shutdown()


TOPICS = {name[len("topic_"):].replace("_", "-"): topic for name, topic in list(globals().items()) if name.startswith("topic_")}
# Not a topic of an examination: it writes the file the topic rest compares with, from a checkout of the version before.
if TOPIC == "record-rest-before":
    TOPICS[TOPIC] = record_rest_before
run_topic(TOPICS, TOPIC, __doc__)
