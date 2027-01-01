"""What the examine commands about Kanban as Code share: made-up cards whose numbers are worked out by hand, and a throwaway
Lighthouse that is asked, refreshed and looked at. The screens go through the page objects of the E2E tests.
"""
import datetime
import json
import os
import re
import time

import throwaway_lighthouse as tl
from card_host import card, workflow
from throwaway_lighthouse import ask, in_a_browser, must, say

NAME = "Kanban as Code (Folder or git)"
STORIES, FEATURES, GOALS = "stories/workflow.md", "features/workflow.md", "goals/workflow.md"
STORY_STATES = ("backlog, Backlog, todo", "next, Next, todo", "parked, Parked, todo", "build, Build, doing", "review, Review, doing", "done, Done, done")
LISTED = {"toDoStates": ["Backlog", "Next"], "doingStates": ["Build", "Review"], "doneStates": ["Done"]}
CONNECTIONS = "/api/latest/worktrackingsystemconnections"
TODAY = datetime.datetime.now(datetime.timezone.utc).date()

TRACKERS = "query Trackers { trackers { tracker name } }"
CHECK = "mutation CheckConnection($connection: ConnectionToCheck!) { checkConnection(connection: $connection) { code message } }"
CREATE = ("mutation CreateConnection($connection: NewConnection!) { createConnection(connection: $connection) "
          "{ connection { id name } refusal { reason message } } }")
EDIT = ("mutation EditConnection($id: Int!, $edit: ConnectionEdit!) { editConnection(id: $id, edit: $edit) "
        "{ connection { id name } refusal { reason message } } }")
ONE = "query Connection($id: Int!) { connection(id: $id) { id name version signIn { method } options { key value secretState } } }"
TEST = "mutation TestConnection($id: Int!) { testConnection(id: $id) { state message } }"
BOARDS = "query Boards($id: Int!) { connection(id: $id) { boards { boards { id name } refusal { message } } } }"
NUMBERS = """query Numbers($level: Int!, $unit: Int!, $from: LocalDate!, $to: LocalDate!) { unit(level: $level, number: $unit) {
  flowMetrics(from: $from, to: $to) { throughput { total days { itemIds } items { id referenceId } } arrivals { total }
    workInProgress { days { itemIds } } cycleTimes { items { referenceId startedDay closedDay cycleTime } percentiles { percentile value } } }
  flowMetricsOn(day: $to) { totalWorkItemAge itemsInProgress { referenceId state startedDay workItemAge } } } }"""


def ago(days, at="10:00:00"):
    return f"{day_ago(days)}T{at}Z"


def day_ago(days):
    return (TODAY - datetime.timedelta(days=days)).isoformat()


def moves(*steps):
    """The moves of a card, each given as (state, how many days ago)."""
    return [(state, ago(days)) for state, days in steps]


def stories(**cards):
    """A workflow file with these cards below it; SHOP_1 stands for the card SHOP-1."""
    return {STORIES: workflow("SHOP", *STORY_STATES), **{story(name): text for name, text in cards.items()}}


def story(name):
    return f"stories/cards/{name.replace('_', '-')}.md"


# The numbers by hand: when the card started, when it closed, its Cycle Time and its age, each with the working. They are
# written down here and never calculated, so that they can be held against what the app says.
WORKED_OUT = (
    ("SHOP-1", "Pay by card", (("backlog", 20), ("build", 12), ("review", 9), ("done", 8)),
     "started 12 days ago, closed 8 days ago: 12 - 8 + 1 (both days count)", 12, 8, 5, None),
    ("SHOP-2", "Show the total", (("backlog", 20), ("build", 5), ("done", 5)),
     "started and closed on one day: 5 - 5 + 1", 5, 5, 1, None),
    ("SHOP-3", "Pay by invoice", (("backlog", 20), ("build", 15), ("done", 10), ("build", 4)),
     "reopened 4 days ago. Coming back from a done state does not start it again, so it started 15 days ago and is in progress: 15 + 1", 15, None, None, 16),
    ("SHOP-4", "Remember the address", (("backlog", 20), ("build", 14), ("done", 11), ("build", 6), ("done", 3)),
     "reopened and finished again. Started the first time, closed the last time: 14 - 3 + 1", 14, 3, 12, None),
    ("SHOP-5", "Search by name", (("backlog", 20), ("build", 9), ("next", 7), ("build", 2)),
     "went back to a to-do state and started again 2 days ago; the last start counts: 2 + 1", 2, None, None, 3),
    ("SHOP-6", "Sort by price", (("backlog", 20), ("build", 9), ("review", 6)),
     "moving on to another doing state changes no date: 9 + 1", 9, None, None, 10),
    ("SHOP-7", "Gift wrapping", (("backlog", 20), ("next", 3)),
     "never started", None, None, None, None),
    ("SHOP-8", "Open the shop", (("backlog", 430), ("build", 420), ("done", 400)),
     "closed 400 days ago, outside the 30 days looked at: 420 - 400 + 1", 420, 400, 21, None),
)
HAND = {
    "throughput of the last 30 days": ("3", "SHOP-1, SHOP-2 and SHOP-4. SHOP-3 was reopened and is not done; SHOP-8 closed too long ago"),
    "closed on which day": (f"{day_ago(8)}: SHOP-1, {day_ago(5)}: SHOP-2, {day_ago(3)}: SHOP-4", "8, 5 and 3 days ago, one each"),
    "in progress today": ("3", "SHOP-3, SHOP-5 and SHOP-6"),
    "ages added up": ("29", "16 + 3 + 10"),
}


def worked_out_cards():
    return {number.replace("-", "_"): card(number, title, moves(*steps)) for number, title, steps, *_ in WORKED_OUT}

BROKEN_WORKFLOW = workflow("SHOP", *STORY_STATES).replace("name: Next, category: todo", "name: Next")


def option(key, value, secret=False, optional=False):
    return {"key": key, "value": value, "isSecret": secret, "isOptional": optional}


class Cards:
    """A Lighthouse that reads cards, beside a git host if there is one. Everything it answers and shows is kept, so it can be searched later."""

    def __init__(self, app, topic, host=None):
        self.app, self.host, self.names = app, host, {}
        self.captured = f"{app.folder}/captured.txt"
        self.temporary = f"{app.folder}/temporary"
        self.picture_folder = f"{tl.REPO}/Scripts/examine/bin/pictures/{tl.NAME}/{topic}"
        os.mkdir(self.temporary)
        # Nothing outside this machine is reached, and of the git host only the certificate of this run is trusted.
        app.settings = {"TMPDIR": self.temporary, "HTTPS_PROXY": "http://127.0.0.1:1", "https_proxy": "http://127.0.0.1:1",
                        "NO_PROXY": "localhost,127.0.0.1,.localhost", "no_proxy": "localhost,127.0.0.1,.localhost",
                        "Lighthouse__TimeZone": "Etc/UTC", "UsageData__CollectorBaseUrl": "http://127.0.0.1:9"}
        if host:
            app.settings |= {"SSL_CERT_FILE": host.certificate, "SSL_CERT_DIR": f"{host.folder}/none"}
        self.offer(True)
        tl.import_licence()
        say("The instance: a new, empty Lighthouse with sign-in off and a Premium licence, run as a release runs, with "
            f"Preview__KanbanAsCode=true. Today is {TODAY} (UTC).{f' Beside it a git host of this command at {host.https}.' if host else ''}")

    def offer(self, offered):
        """(Re)starts Lighthouse with the tracker offered or not. What it kept in memory is gone then."""
        self.app.stop()
        self.app.settings.pop("Preview__KanbanAsCode", None)
        if offered:
            self.app.settings["Preview__KanbanAsCode"] = "true"
        self.app.start(sign_in=False)

    # --- Asking Lighthouse ---

    def keep(self, text):
        with open(self.captured, "a") as captured:
            captured.write(text + "\n")

    def rest(self, path, method="GET", body=None):
        answer = ask(None, path, method, body)
        self.keep(answer["body"])
        return answer

    def gql(self, query, **variables):
        answer = self.rest("/api/graphql", "POST", {"query": query, "variables": variables})
        data = json.loads(answer["body"]).get("data")
        if data is None:
            raise SystemExit(f"GraphQL refused a question of this command, so the topic cannot go on: {answer['body'][:600]}")
        return data

    def screen(self, *steps):
        stopped = in_a_browser("graphql-connections-screen.mjs", None, "steps", steps=steps, person=None, noun="Workflow",
                               captured=self.captured, pictures=self.picture_folder, env=tl.with_page_objects(self.app))
        if stopped:
            raise SystemExit("THE TOPIC WAS NOT FINISHED: the browser stopped, see above.")

    def lists(self, *units):
        """The lists of items of units above the lowest level, as a person reads them."""
        stopped = in_a_browser("items-below-screen.mjs", None, "steps", people={}, pictures=self.picture_folder, firstPicture=1, env=tl.with_page_objects(self.app),
                               steps=[step for unit in units for step in (["say", {"text": f"  screen, the list of items of {unit}:"}],
                                                                          ["read the list", {"unit": unit, "isLeaf": False}])])
        if stopped:
            raise SystemExit("THE TOPIC WAS NOT FINISHED: the browser stopped, see above.")

    # --- Connections ---

    def sign_in(self, address, branch="", token=None):
        return {"signInMethod": "kanbanascode.token" if token else "kanbanascode.open",
                "options": [option("Repository Url", address), option("Branch", branch, optional=True)]
                + ([option("Access Token", token, secret=True)] if token else [])}

    def connect(self, address, name="Shop backlog", branch="", token=None):
        made = self.create(name, address, **self.sign_in(address, branch, token))
        say(f"  A connection '{name}' to {address}{f', branch {branch}' if branch else ''} was created, {'with' if token else 'without'} an access token.")
        return made

    def create(self, name, place, **entered):
        made = self.gql(CREATE, connection={"tracker": "KANBAN_AS_CODE", "name": name, **entered})["createConnection"]
        if not made["connection"]:
            raise SystemExit(f"the connection to {place} was not created: {made}")
        return made["connection"]["id"]

    def check(self, **entered):
        verdict = self.gql(CHECK, connection={"tracker": "KANBAN_AS_CODE", **entered})["checkConnection"]
        return f"{verdict['code']}: {verdict['message'] or '(no message)'}"

    # --- Units ---

    def add_level(self, one, several, item, items):
        names = {"unitSingular": one, "unitPlural": several, "itemSingular": item, "itemPlural": items}
        must(ask(None, "/api/latest/levels", "POST", names), f"adding the level {several}")
        return max(held["level"] for held in must(ask(None, "/api/latest/levels"), "reading the levels"))

    def unit_body(self, name, connection, path, states, level, types=()):
        body = {"id": 0, "name": name, "dataRetrievalValue": path, "workItemTypes": list(types), **states, "workTrackingSystemConnectionId": connection,
                "serviceLevelExpectationProbability": 0, "serviceLevelExpectationRange": 0, "systemWIPLimit": 0, "stalenessThresholdDays": 0,
                "blockedStalenessThresholdDays": 0, "doneItemsCutoffDays": 365}
        if level == 1:
            return {**body, "throughputHistory": 30, "featureWIP": 1, "useFixedDatesForThroughput": False}
        return {**body, "usePercentileToCalculateDefaultAmountOfWorkItems": False, "defaultWorkItemPercentile": 85, "percentileHistoryInDays": 90,
                "defaultAmountOfWorkItemsPerFeature": 10, "infersDefaultFeatureSize": False}

    def add_unit(self, name, connection, path=STORIES, states=None, level=1, **more):
        states = states or LISTED
        types = more.pop("types", ())
        unit = must(ask(None, f"/api/latest/levels/{level}/units", "POST", {**self.unit_body(name, connection, path, states, level, types), **more}), f"creating {name}")["id"]
        self.names[(level, unit)] = name
        listed = "; ".join(f"{kind[:-6]}: {', '.join(states[kind])}" for kind in ("toDoStates", "doingStates", "doneStates"))
        say(f"  The unit '{name}' (level {level}) reads {path if '\n' not in path else 'a CSV file'}; states {listed}. It was added through the API.")
        self.wait_for_quiet()
        return unit

    def change_unit(self, unit, level=1, **settings):
        address = f"/api/latest/levels/{level}/units/{unit}"
        held = must(ask(None, f"{address}/settings"), "reading the settings")
        must(ask(None, address, "PUT", {**held, **settings}), "changing the settings")
        self.wait_for_quiet()

    def wait_for_quiet(self):
        idle = 0
        for _ in range(480):
            idle = 0 if must(ask(None, "/api/latest/update/status"), "reading the updates")["hasActiveUpdates"] else idle + 1
            if idle == 5:
                return
            time.sleep(0.25)
        raise SystemExit("the refresh did not end within two minutes")

    def refresh(self, unit, level=1):
        """Refreshes one unit and says what the refresh history then holds about it."""
        name = self.names[(level, unit)]
        newest = self.app.sql('SELECT coalesce(max("Id"), 0) FROM "RefreshLogs"')[0][0]
        must(ask(None, f"/api/latest/levels/{level}/units/{unit}/refresh", "POST"), "starting the refresh")
        for _ in range(360):
            history = json.loads(self.rest("/api/latest/systeminfo/refreshlog")["body"])
            row = next((row for row in history if row["id"] > newest and row["entityName"] == name and row["type"] != "Forecast"), None)
            if row:
                self.wait_for_quiet()
                say(f"  Refresh of '{name}': {'succeeded' if row['success'] else 'FAILED'} in the refresh history, {row['itemCount']} items, {row['durationMs']} ms.")
                return row
            time.sleep(0.25)
        raise SystemExit(f"the refresh history holds no new entry for {name} after 90 seconds")

    # --- What a unit holds ---

    def items(self, unit):
        """The stored items of a unit on the lowest level, from the database."""
        rows = self.app.sql('SELECT "ReferenceId", "Name", "State", "StartedDate", "ClosedDate", "ParentReferenceId", "Type", "Id" FROM "WorkItems" WHERE "TeamId"=?', (unit,))
        known = {}
        for number, name, state, started, closed, parent, kind, key in sorted(rows, key=lambda row: [int(part) if part.isdigit() else part for part in re.split(r"(\d+)", row[0])]):
            counted = self.app.sql('SELECT count(*) FROM "WorkItemStateTransitions" WHERE "WorkItemId"=?', (key,))[0][0]
            known[number] = f"{name} | {state} | started {(started or '-')[:10]} | closed {(closed or '-')[:10]} | {counted} moves"
        return known

    def numbers(self, unit, level=1):
        read = self.gql(NUMBERS, level=level, unit=unit, **{"from": day_ago(29), "to": day_ago(0)})["unit"]
        flow, today = read["flowMetrics"], read["flowMetricsOn"]
        by_id = {item["id"]: item["referenceId"] for item in flow["throughput"]["items"]}
        closed = {day_ago(29 - at): [by_id[key] for key in day["itemIds"]] for at, day in enumerate(flow["throughput"]["days"]) if day["itemIds"]}
        return {"throughput of the last 30 days": str(flow["throughput"]["total"]),
                "closed on which day": ", ".join(f"{day}: {' '.join(sorted(items))}" for day, items in closed.items()) or "none",
                "in progress today": str(len(today["itemsInProgress"])),
                "ages added up": str(today["totalWorkItemAge"]),
                "Cycle Times": {one["referenceId"]: one["cycleTime"] for one in flow["cycleTimes"]["items"]},
                "Cycle Time percentiles": ", ".join(f"{one['percentile']}th {one['value']}" for one in flow["cycleTimes"]["percentiles"]),
                "ages": {one["referenceId"]: one["workItemAge"] for one in today["itemsInProgress"]},
                "in progress on each of the 30 days": " ".join(str(len(one["itemIds"])) for one in flow["workInProgress"]["days"]),
                "items created in the 30 days": str(flow["arrivals"]["total"])}

    def state_of(self, unit):
        return self.items(unit), self.numbers(unit)

    def show_state(self, state, indent="    "):
        items, numbers = state
        for number, text in items.items():
            say(f"{indent}{number} | {text}")
        say(f"{indent}throughput {numbers['throughput of the last 30 days']} in 30 days ({numbers['closed on which day']}); in progress {numbers['in progress today']}; "
            f"Cycle Times {in_words(numbers['Cycle Times'])}; ages {in_words(numbers['ages'])}")

    def show_against(self, before, unit):
        """The items and numbers now, and every line that differs from before."""
        now = self.state_of(unit)
        gone = [number for number in before[0] if number not in now[0]]
        new = [number for number in now[0] if number not in before[0]]
        other = [f"{number} ({before[0][number]} -> {now[0][number]})" for number in now[0] if number in before[0] and before[0][number] != now[0][number]]
        numbers = [f"{name}: {in_words(before[1][name])} -> {in_words(now[1][name])}" for name in now[1] if before[1][name] != now[1][name]]
        say(f"  Items now: {', '.join(now[0]) or 'none'}")
        say(f"    gone: {', '.join(gone) or 'none'}; new: {', '.join(new) or 'none'}; different: {'; '.join(other) or 'none'}")
        say(f"    numbers that differ: {'; '.join(numbers) or 'none'}")
        return now

    def size_of_the_log(self):
        return os.path.getsize(f"{self.app.folder}/app.log")

    def reason_of_the_failure(self, since):
        """Where a failed refresh says why: the log from the given size on, and the Activity panel of the app."""
        with open(f"{self.app.folder}/app.log", "rb") as log:
            log.seek(since)
            lines = log.read().decode(errors="replace").splitlines()
        failed = [at for at, line in enumerate(lines) if "Error processing update task" in line]
        say("    the log says: " + (" / ".join(line[:400] for line in lines[failed[0]:failed[0] + 2]) if failed else "nothing about a failed refresh"))
        self.screen(["activity"])

    def show_requests(self, what="The git host was asked"):
        asked = self.host.describe_requests()
        say(f"  {what}: {len(asked)} request(s)")
        for line in asked:
            say(f"    {line}")
        self.host.forget_requests()

    def workflows_read_over(self, connection):
        boards = self.gql(BOARDS, id=connection)["connection"]["boards"]
        return boards["refusal"]["message"] if boards["refusal"] else ", ".join(board["name"] for board in boards["boards"])


def in_words(numbers):
    if isinstance(numbers, str):
        return numbers
    return ", ".join(f"{number} {value}" for number, value in sorted(numbers.items())) or "none"
