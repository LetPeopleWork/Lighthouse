"""Shows what a real, throwaway Lighthouse does with a git repository that holds its items as cards (Kanban as Code).

Usage: card-repositories-show <topic>
  connect       the form of a new connection step by step: the trackers offered, the fields, without and with a token, without
                and with a named branch, the saved connection
  refused       what the form and the picker say when a repository cannot be used, one line per reason; also a repository in
                git's SHA-256 format and an http address without a token
  workflow      a unit on the lowest level picks a workflow: what is offered, the three groups of states, the unit afterwards
  numbers       that unit after a refresh: dates, Cycle Time, age, throughput and WIP beside the numbers worked out by hand
  changes       a card is deleted, a card moves to a state the unit does not list, and that state is listed
  failures      the server is stopped, refuses, sends half an answer, and the workflow file is broken: items, numbers and the
                refresh history before and after each
  hidden        the setting Preview__KanbanAsCode switched off and on again
  token         which requests carry the access token, redirects, and a search for the token in everything that was written
  levels        units on the second and third level read the same repository: items, parents, what waits for what, progress and forecast
  unreadable    cards with mistakes in them: the refresh history, the other cards, the items stored before
  same-numbers  the same items once as cards and once as a CSV file, the numbers of both side by side
  memory        how much each refresh downloads, and a search of the disk for anything of the repository

It builds the checked-out version, runs it the way a release runs, on its own port with its own database, and removes
everything at the end. The git host is a small local server of this command in front of git itself; no other host is reached.
Every card, name and token is made up. All days are days in UTC. It prints what was done and what was seen, and judges nothing.
"""
import base64
import datetime
import json
import os
import re
import stat
import sys
import time

import throwaway_lighthouse as tl
from card_host import CardHost, card, workflow
from throwaway_lighthouse import ask, in_a_browser, must, say

REPO = sys.argv[1]
TOPIC = sys.argv[2] if len(sys.argv) > 2 else ""
tl.configure(REPO, 5321, "card-repositories-show")
HOST_PORT = 5322  # and the two after it

NAME = "Kanban as Code (Folder or git)"
NO_SIGN_IN, WITH_TOKEN = "HTTPS, no sign-in", "HTTPS with access token"
URL, BRANCH, TOKEN = "Repository URL", "Branch (optional)", "Access token"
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


def option(key, value, secret=False, optional=False):
    return {"key": key, "value": value, "isSecret": secret, "isOptional": optional}


class Cards:
    """A Lighthouse beside a git host. Everything Lighthouse answers and shows is kept, so it can be searched later."""

    def __init__(self, app, host):
        self.app, self.host, self.names, self.pictures = app, host, {}, 0
        self.captured = f"{app.folder}/captured.txt"
        self.temporary = f"{app.folder}/temporary"
        self.picture_folder = f"{REPO}/Scripts/examine/bin/pictures/card-repositories-show/{TOPIC}"
        os.mkdir(self.temporary)
        # Only the certificate of this run is trusted, and nothing outside this machine is reached.
        app.settings = {"SSL_CERT_FILE": host.certificate, "SSL_CERT_DIR": f"{host.folder}/none", "TMPDIR": self.temporary,
                        "HTTPS_PROXY": "http://127.0.0.1:1", "https_proxy": "http://127.0.0.1:1",
                        "NO_PROXY": "localhost,127.0.0.1,.localhost", "no_proxy": "localhost,127.0.0.1,.localhost",
                        "Lighthouse__TimeZone": "Etc/UTC", "UsageData__CollectorBaseUrl": "http://127.0.0.1:9"}
        self.offer(True)
        tl.import_licence()
        say("The instance: a new, empty Lighthouse with sign-in off and a Premium licence, run as a release runs, with "
            f"Preview__KanbanAsCode=true. Today is {TODAY} (UTC). Beside it a git host of this command at {host.https}.")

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
        made = self.gql(CREATE, connection={"tracker": "KANBAN_AS_CODE", "name": name, **self.sign_in(address, branch, token)})["createConnection"]
        if not made["connection"]:
            raise SystemExit(f"the connection to {address} was not created: {made}")
        say(f"  A connection '{name}' to {address}{f', branch {branch}' if branch else ''} was created, {'with' if token else 'without'} an access token.")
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


def topic_connect(at):
    host = at.host
    open_one = host.add("shop", stories(**worked_out_cards()), branch="trunk")
    open_one.switch("kanban", new=True).commit({"boards/workflow.md": workflow("BOARD", "open, Open, doing"), "boards/cards/BOARD-1.md": card("BOARD-1", "On the other branch", moves(("open", 2))),
                                                STORIES: None, **{story(name): None for name in worked_out_cards()}})
    open_one.switch("trunk")
    host.add("private-shop", stories(SHOP_1=card("SHOP-1", "Behind a token", moves(("build", 2)))), needs_token=True)
    say("Two repositories: 'shop' is open to everyone. Its default branch is called 'trunk' and holds stories/workflow.md (key SHOP); its branch 'kanban' "
        "holds only boards/workflow.md (key BOARD). 'private-shop' answers only with an access token.")
    say("\n== 1. The trackers offered, and the fields of the form for each choice of Access")
    at.screen(["fieldsPerSignIn", {"type": NAME}])
    for what, name, repository, branch, token in (("without a token, the branch left empty", "Open, default branch", "shop", "", None),
                                                  ("without a token, with a named branch", "Open, named branch", "shop", "kanban", None),
                                                  ("with a token, the branch left empty", "With a token", "private-shop", "", host.token)):
        say(f"\n== The form filled in {what}, and saved")
        host.forget_requests()
        values = [[URL, f"{host.https}/{repository}"]] + ([[BRANCH, branch]] if branch else []) + ([[TOKEN, token]] if token else [])
        at.screen(["createThroughForm", {"type": NAME, "method": WITH_TOKEN if token else NO_SIGN_IN, "values": values, "name": name}])
        at.show_requests("While the form was used, the git host was asked")
    say("\n== What is stored, and which workflow files each connection reads")
    for connection in json.loads(at.rest(CONNECTIONS)["body"]):
        stored = at.gql(ONE, id=connection["id"])["connection"]
        options = "; ".join(f"{one['key']}: {one['value'] or '(empty)'}{' [secret: ' + one['secretState'] + ']' if one['secretState'] else ''}" for one in stored["options"])
        say(f"  '{stored['name']}' | sign-in {stored['signIn']['method']} | {options}")
        say(f"    workflow files it offers: {at.workflows_read_over(stored['id'])}")


BROKEN_WORKFLOW = workflow("SHOP", *STORY_STATES).replace("name: Next, category: todo", "name: Next")


def topic_refused(at):
    host = at.host
    one_card = {"SHOP_1": card("SHOP-1", "Pay by card", moves(("build", 2)))}
    good = host.add("shop", stories(**one_card))
    host.add("private-shop", stories(**one_card), needs_token=True)
    host.add("no-workflow", {"README.md": "# A shop\n", "workflow.md": "How we work together, in prose.\n"})
    host.add("broken-workflow", {**stories(**one_card), STORIES: BROKEN_WORKFLOW})
    host.add("sha256-shop", stories(**worked_out_cards()), object_format="sha256")
    host.add("mixed", {**stories(**one_card), FEATURES: BROKEN_WORKFLOW.replace("SHOP", "FEAT")})

    def form(what, address, branch="", token=None):
        return ["checkNewConnection", {"what": what, "type": NAME, "method": WITH_TOKEN if token else NO_SIGN_IN,
                                       "values": [[URL, address]] + ([[BRANCH, branch]] if branch else []) + ([[TOKEN, token]] if token else [])}]

    say("\n== 1. The form of a new connection, after pressing Next")
    at.screen(form("a repository that does not exist", f"{host.https}/nothing-here"),
              form("a private repository, no token", f"{host.https}/private-shop"),
              form("a private repository, a wrong token", f"{host.https}/private-shop", token="made-up-wrong-token"),
              form("a repository whose only workflow.md is prose, without key and states", f"{host.https}/no-workflow"),
              form("a workflow file whose state 'next' has no category", f"{host.https}/broken-workflow"),
              form("a branch that does not exist", f"{host.https}/shop", branch="release"),
              form("an address where nothing listens", "https://cards.localhost:1/shop"),
              form("a host name that does not exist", "https://cards.invalid/shop"),
              form("text that is no address", "my repository"),
              form("a user name and password in the address", f"https://somebody:{host.token}@cards.localhost:{HOST_PORT}/shop"))
    host.forget_requests()
    at.screen(form("an http address with a token", host.repositories["private-shop"].http_address, token=host.token))
    at.show_requests("For the http address with a token, the git host was asked")
    at.screen(form("the same kind of http address without a token", good.http_address),
              form("a repository in git's SHA-256 format", f"{host.https}/sha256-shop"))
    say(f"    the newest commit there: {host.repositories['sha256-shop'].git('rev-parse', 'HEAD')}")
    for status, what in ((403, "no permission"), (429, "too many requests"), (500, "an error of the server")):
        host.behaviour = status
        at.screen(form(f"the git host answers {status}, {what}", f"{host.https}/shop"))
    host.behaviour = None

    say("\n== 2. A connection that worked when it was made; then a unit opens the picker (Select Workflow)")
    connection = at.connect(f"{host.https}/shop")
    mixed = at.connect(f"{host.https}/mixed", "One good file, one broken")
    say(f"  a repository with one good and one broken workflow file offers: {at.workflows_read_over(mixed)}")
    unit = at.add_unit("Checkout", connection)

    def picker(what):
        say(f"\n  {what}:")
        at.screen(["goto", {"path": f"/levels/1/units/{unit}/settings"}], ["openBoards", {"tracker": "Kanban as Code"}], ["wait", {"seconds": 2}], ["pickerText"])

    picker("the repository as it was")
    good.commit({STORIES: BROKEN_WORKFLOW})
    picker("the workflow file lost the category of its state 'next'")
    good.commit({STORIES: "Only prose.\n"})
    picker("the workflow file lost its header")
    host.stop()
    picker("the git host is stopped")
    host.start()
    del host.repositories["shop"]
    picker("the repository is gone")
    host.repositories["shop"] = good
    good.commit({STORIES: workflow("SHOP", *STORY_STATES), "src/app.cs": "class App;\n", "README.md": "# A shop\n"})

    say("\n== 3. A path typed by hand, checked the way the settings of a unit check it (POST .../units/validate)")
    for path in (STORIES, "/stories/workflow.md ", "stories/Workflow.md", "features/workflow.md", "README.md", "src/app.cs", ""):
        answer = at.rest("/api/latest/levels/1/units/validate", "POST", at.unit_body("Typed", connection, path, LISTED, 1))
        said = json.loads(answer["body"])
        say(f"  {path!r}: status {answer['status']}, {said.get('message') or said.get('code') or answer['body'][:200]}")

    say("\n== 4. The repository in git's SHA-256 format is read: a connection, a unit, and the cards it then holds")
    connection = at.connect(host.repositories["sha256-shop"].address, "SHA-256 shop")
    say(f"  git calls the format of this repository {host.repositories['sha256-shop'].git('rev-parse', '--show-object-format')}. It holds {len(WORKED_OUT)} cards: {', '.join(number for number, *_ in WORKED_OUT)}")
    say(f"  the picker is offered: {at.workflows_read_over(connection)}")
    unit = at.add_unit("Reads SHA-256", connection)
    at.refresh(unit)
    at.show_state(at.state_of(unit))


def topic_workflow(at):
    at.host.add("shop", {**stories(**worked_out_cards()), FEATURES: workflow("FEAT", "planned, Planned, todo", "open, Open, doing", "closed, Closed, done"),
                         "features/cards/FEAT-1.md": card("FEAT-1", "Checkout", moves(("open", 9))), "docs/workflow.md": "How we work together, in prose.\n"})
    say("The repository holds stories/workflow.md (key SHOP), features/workflow.md (key FEAT) and docs/workflow.md, which is prose. In the file stories/workflow.md the states are, in this order:")
    for state in STORY_STATES:
        say("    id {}, name {}, category {}".format(*state.split(", ")))
    at.connect(f"{at.host.https}/shop")
    say("\n== A unit on the lowest level is added in the app")
    at.screen(["createUnit", {"connection": "Shop backlog", "tracker": "Kanban as Code", "choice": "stories/workflow.md (SHOP)", "name": "Checkout"}])
    at.wait_for_quiet()
    unit = json.loads(at.rest("/api/latest/levels/1/units")["body"])[0]["id"]
    at.names[(1, unit)] = "Checkout"
    say("\n== Its settings, read again")
    at.screen(["goto", {"path": f"/levels/1/units/{unit}/settings"}], ["look", {"what": "the settings of the unit", "whole": True}], ["unitSettings"])
    stored = json.loads(at.rest(f"/api/latest/levels/1/units/{unit}/settings")["body"])
    say("  stored over REST: " + ", ".join(f"{name}={stored[name]!r}" for name in ("dataRetrievalValue", "workItemTypes", "toDoStates", "doingStates", "doneStates")))
    say("\n== The items it holds after the refresh that came with pressing Create")
    at.show_state(at.state_of(unit))
    say("\n== The picker while the workflow files are still loading: from here on the git host holds every answer back for 8 seconds")
    at.host.forget_requests()
    at.host.behaviour = ("hold", 8)
    at.screen(["goto", {"path": f"/levels/1/units/{unit}/settings"}], ["pickerWhileLoading", {"tracker": "Kanban as Code"}])
    at.show_requests()


def topic_numbers(at):
    at.host.add("shop", stories(**worked_out_cards()))
    say("The cards, each with its moves and how many days ago they were:")
    for number, title, steps, *_ in WORKED_OUT:
        say(f"  {number} {title}: " + ", ".join(f"{state} {days}" for state, days in steps))
    unit = at.add_unit("Checkout", at.connect(f"{at.host.https}/shop"))
    at.refresh(unit)
    numbers, items = at.numbers(unit), at.items(unit)
    say("\n== Each card: by hand, and in the app. Build and Review are the doing states, Done is the done state.")
    far = at.gql(NUMBERS, level=1, unit=unit, **{"from": day_ago(450), "to": day_ago(0)})["unit"]["flowMetrics"]["cycleTimes"]["items"]
    cycle_times = {one["referenceId"]: one["cycleTime"] for one in far}
    for number, _, _, working, started, closed, cycle, age in WORKED_OUT:
        say(f"  {number}: {working}")
        say(f"    by hand:    started {day_ago(started) if started is not None else '-'} | closed {day_ago(closed) if closed is not None else '-'} | Cycle Time {cycle or '-'} | age {age or '-'}")
        held = dict(re.findall(r"(started|closed) (\S+)", items.get(number, "")))
        say(f"    in the app: started {held.get('started', '(no item)')} | closed {held.get('closed', '(no item)')} | Cycle Time {cycle_times.get(number, '-')} | age {numbers['ages'].get(number, '-')}")
    say(f"\n== The unit, from {day_ago(29)} to {day_ago(0)}")
    for name, (by_hand, working) in HAND.items():
        say(f"  {name}\n    by hand:    {by_hand}   ({working})\n    in the app: {numbers[name]}")
    say(f"\n  Items the unit holds: {len(items)}, cards in the repository: {len(WORKED_OUT)}. The unit's 'Closed Items Cutoff' is 365 days; SHOP-8 closed 400 days ago.")
    say("\n== The same on the screen: the Metrics page of the unit")
    at.screen(["goto", {"path": f"/levels/1/units/{unit}/metrics"}], ["wait", {"seconds": 4}], ["look", {"what": "Flow Overview of the unit", "whole": True}])


def topic_changes(at):
    shop = at.host.add("shop", stories(**worked_out_cards()))
    unit = at.add_unit("Checkout", at.connect(f"{at.host.https}/shop"))
    at.refresh(unit)
    before = at.state_of(unit)
    at.show_state(before)
    say("\n== 1. The card SHOP-2 is deleted from the repository")
    shop.commit({story("SHOP_2"): None})
    at.refresh(unit)
    before = at.show_against(before, unit)
    say("\n== 2. The card SHOP-6 moves to Parked, a state of the workflow that the unit does not list")
    shop.commit({story("SHOP_6"): card("SHOP-6", "Sort by price", moves(("backlog", 20), ("build", 9), ("review", 6), ("parked", 1)))})
    at.refresh(unit)
    before = at.show_against(before, unit)
    say("\n== 3. The unit now lists Parked as a To Do state")
    at.change_unit(unit, toDoStates=["Backlog", "Next", "Parked"])
    at.refresh(unit)
    before = at.show_against(before, unit)
    say(f"    SHOP-6 in full: {before[0].get('SHOP-6', '(no such item)')}")
    say("    its moves, as Lighthouse stored them:")
    for source, to, when in at.app.sql('SELECT t."FromState", t."ToState", t."TransitionedAt" FROM "WorkItemStateTransitions" t JOIN "WorkItems" w ON w."Id"=t."WorkItemId" '
                                       'WHERE w."ReferenceId"=? ORDER BY t."TransitionedAt"', ("SHOP-6",)):
        say(f"      {when[:16]}  {source or '(new)'} -> {to}")
    say("\n== 4. SHOP-6 goes back to Review")
    shop.commit({story("SHOP_6"): card("SHOP-6", "Sort by price", moves(("backlog", 20), ("build", 9), ("review", 6), ("parked", 1), ("review", 0)))})
    at.refresh(unit)
    at.show_against(before, unit)


def topic_failures(at):
    host = at.host
    shop = host.add("shop", stories(**worked_out_cards()))
    unit = at.add_unit("Checkout", at.connect(f"{host.https}/shop"))
    at.refresh(unit)
    before = at.state_of(unit)
    say("\n== Before: the items and numbers after a good refresh")
    at.show_state(before)
    shop.commit({story("SHOP_2"): None, story("SHOP_9"): card("SHOP-9", "Written after the first refresh", moves(("build", 1)))})
    say("\nAfter that refresh the repository got a new commit: the card SHOP-2 was deleted and SHOP-9 was added. A refresh that worked would show both.")
    host.forget_requests()

    def fails(what, prepare, repair):
        say(f"\n== {what}")
        prepare()
        since = at.size_of_the_log()
        at.refresh(unit)
        at.reason_of_the_failure(since)
        at.show_requests()
        at.show_against(before, unit)
        repair()

    def behave(behaviour):
        host.behaviour = behaviour

    fails("The git host is stopped", host.stop, host.start)
    fails("The git host refuses access (403)", lambda: behave(403), lambda: behave(None))
    fails("The git host has an error (500)", lambda: behave(500), lambda: behave(None))
    fails("The git host sends half of the download and closes the connection", lambda: behave("cut"), lambda: behave(None))
    fails("The workflow file is broken: its state 'next' has no category", lambda: shop.commit({STORIES: BROKEN_WORKFLOW}),
          lambda: shop.commit({STORIES: workflow("SHOP", *STORY_STATES)}))
    say("\n== The refresh history on the screen, with all of this in it")
    at.screen(["refreshHistory", {"unit": "Checkout"}])
    say("\n== Everything is repaired")
    at.refresh(unit)
    at.show_against(before, unit)


def topic_hidden(at):
    host = at.host
    shop = host.add("shop", stories(**worked_out_cards()))
    connection = at.connect(f"{host.https}/shop")
    host.add("private-shop", stories(SHOP_1=card("SHOP-1", "Behind a token", moves(("build", 2)))), needs_token=True)
    with_token = at.connect(f"{host.https}/private-shop", "Private shop", token=host.token)
    unit = at.add_unit("Checkout", connection)
    at.refresh(unit)

    def offered():
        at.screen(["whatTheTrackersAre"])
        say("  GraphQL, the list of trackers: " + ", ".join(one["tracker"] for one in at.gql(TRACKERS)["trackers"]))
        say("  REST, the list of trackers: " + ", ".join(one["workTrackingSystem"] for one in json.loads(at.rest(f"{CONNECTIONS}/supported")["body"])))

    say("\n== 1. With the setting on")
    offered()
    say("\n== 2. Lighthouse was restarted without the setting. What is offered")
    at.offer(False)
    offered()
    say("\n== 3. A new connection of this kind, asked for through the API")
    entered = at.sign_in(f"{host.https}/shop")
    host.forget_requests()
    say(f"  GraphQL, check: {at.check(**entered)}")
    say(f"  GraphQL, create: {at.gql(CREATE, connection={'tracker': 'KANBAN_AS_CODE', 'name': 'Another one', **entered})['createConnection']}")
    body = {"id": 0, "name": "Another one", "workTrackingSystem": "KanbanAsCode", "authenticationMethodKey": entered["signInMethod"], "options": entered["options"], "additionalFieldDefinitions": []}
    for path in (f"{CONNECTIONS}/validate", CONNECTIONS):
        answer = at.rest(path, "POST", body)
        say(f"  REST, POST {path}: status {answer['status']}, {answer['body'][:400]}")
    at.show_requests("For all of that the git host was asked")
    say(f"  connections stored now: {[one['name'] for one in json.loads(at.rest(CONNECTIONS)['body'])]}")
    say("\n== 4. The connection without a token, made before: opened, checked, edited")
    say(f"  GraphQL, the test of the stored connection: {at.gql(TEST, id=connection)['testConnection']}")
    say(f"  GraphQL, the check of its entered values: {at.check(id=connection, **entered)}")
    path = f"/settings/system/connections/{connection}/edit"
    at.screen(["goto", {"path": path}], ["look", {"what": "the edit form of the stored connection"}], ["name", {"value": "Shop backlog, renamed"}], ["save"],
              ["goto", {"path": "/settings/system/connections"}], ["rows"])
    say("\n== 5. The connection with an access token, made before too: opened; its name and branch are changed, and no token is entered")

    def check_it():
        host.forget_requests()
        say(f"  GraphQL, the test of the stored connection: {at.gql(TEST, id=with_token)['testConnection']}")
        at.show_requests()

    check_it()
    path = f"/settings/system/connections/{with_token}/edit"
    at.screen(["goto", {"path": path}], ["look", {"what": "the edit form of the connection with a token", "whole": True}],
              ["name", {"value": "Private shop, renamed"}], ["option", {"label": BRANCH, "value": "main"}], ["look", {"what": "the form before Save"}], ["save"],
              ["goto", {"path": "/settings/system/connections"}], ["rows"], ["goto", {"path": path}], ["look", {"what": "the edit form, opened again"}])
    stored = at.gql(ONE, id=with_token)["connection"]
    say(f"  GraphQL, what is stored: name {stored['name']!r}; " + "; ".join(f"{one['key']}: {one['value'] or '(empty)'}{' [secret: ' + one['secretState'] + ']' if one['secretState'] else ''}" for one in stored["options"]))
    check_it()
    say("\n== 6. The unit of the first connection: the picker, and a refresh after a new card SHOP-9")
    at.screen(["goto", {"path": f"/levels/1/units/{unit}/settings"}], ["openBoards", {"tracker": "Kanban as Code"}], ["wait", {"seconds": 2}], ["pickerText"])
    before = at.state_of(unit)
    shop.commit({story("SHOP_9"): card("SHOP-9", "Written while it was hidden", moves(("build", 1)))})
    at.refresh(unit)
    at.show_against(before, unit)
    say("\n== 7. Restarted with the setting on again")
    at.offer(True)
    offered()
    say(f"  connections stored now: {[one['name'] for one in json.loads(at.rest(CONNECTIONS)['body'])]}")


def topic_token(at):
    host = at.host
    shop = host.add("shop", stories(**worked_out_cards()), needs_token=True)
    answer = at.rest("/api/latest/logs/level", "POST", {"level": "Verbose"})
    say(f"  The log level was set to Verbose, the most talkative one (status {answer['status']}).")
    say(f"Three addresses on this machine: the configured host {host.https}, another host {host.elsewhere}, and plain http at {host.http}.")

    def checked(what, address, token):
        say(f"\n== {what}\n  The check says: {at.check(**at.sign_in(address, token=token))}")
        at.show_requests()

    checked("The right token at the configured https address", shop.address, host.token)
    checked("A wrong token", shop.address, "made-up-wrong-token")
    checked("The right token entered for an http address", shop.http_address, host.token)
    host.behaviour = ("redirect", host.elsewhere)
    checked("The configured host redirects to another host over https", shop.address, host.token)
    host.behaviour = ("redirect", host.http)
    checked("The configured host redirects to http", shop.address, host.token)
    host.behaviour = None

    say("\n== The connection is saved and a unit refreshes through it")
    connection = at.connect(shop.address, token=host.token)
    unit = at.add_unit("Checkout", connection)
    at.refresh(unit)
    at.show_requests()
    for what, behaviour in (("the host redirects to another host", ("redirect", host.elsewhere)), ("the host redirects to http", ("redirect", host.http)),
                            ("the host refuses the token (401)", 401), ("the host breaks off the download", "cut")):
        say(f"\n== A refresh while {what}")
        shop.commit({"notes.txt": f"{what}\n"})
        host.behaviour, since = behaviour, at.size_of_the_log()
        at.refresh(unit)
        at.reason_of_the_failure(since)
        at.show_requests()
    host.behaviour = None
    say("\n== The address of the saved connection is changed to the other host, and no token is entered again")
    version = at.gql(ONE, id=connection)["connection"]["version"]
    moved = at.sign_in(f"{host.elsewhere}/shop", token="x")
    moved["options"][-1]["value"] = ""
    say(f"  GraphQL, check: {at.check(id=connection, **moved)}")
    say(f"  GraphQL, edit: {at.gql(EDIT, id=connection, edit={'name': 'Moved', 'version': version, **moved})['editConnection']}")
    at.show_requests()
    at.screen(["goto", {"path": f"/settings/system/connections/{connection}/edit"}], ["look", {"what": "the edit form"}], ["refreshHistory", {"unit": "Checkout"}])
    at.rest(CONNECTIONS)
    at.rest("/api/latest/logs")
    search_for_the_token(at)


def entries_below(folder, leave_out=()):
    for where, folders, names in os.walk(folder):
        folders[:] = [name for name in folders if os.path.join(where, name) not in leave_out]
        for name in names:
            yield os.path.join(where, name)


def files_below(folder, leave_out=()):
    """Regular files only: the .NET runtime keeps named pipes among its temporary files, and opening one waits for ever."""
    return [path for path in entries_below(folder, leave_out) if stat.S_ISREG(os.lstat(path).st_mode)]


def others_below(folder, leave_out=()):
    """Pipes, sockets and links, which hold no content of their own, by name and kind."""
    kinds = ((stat.S_ISFIFO, "named pipe"), (stat.S_ISSOCK, "socket"), (stat.S_ISLNK, "link"))
    for path in entries_below(folder, leave_out):
        mode = os.lstat(path).st_mode
        if not stat.S_ISREG(mode):
            yield path, next((kind for is_one, kind in kinds if is_one(mode)), "other")


def search_for_the_token(at):
    token = at.host.token
    signs = {"the token as it was entered": token, "the sign-in as it is sent (user name and token in Base64)": base64.b64encode(f"x-access-token:{token}".encode()).decode(),
             "the token alone in Base64": base64.b64encode(token.encode()).decode().rstrip("="), "for comparison, the host name cards.localhost": "cards.localhost"}
    app = at.app
    places = {"every answer over GraphQL and REST, error messages and refresh history included, and every page looked at": [at.captured],
              "the log files": files_below(f"{app.run}/logs"), "what the server printed": [f"{app.folder}/app.log"],
              "the database file": [path for path in files_below(app.folder, (app.run,)) if os.path.basename(path).startswith("lighthouse.db")]}
    say("\n== The search for the token")
    for place, files in places.items():
        text = b"".join(open(path, "rb").read() for path in files)
        say(f"  {place}: {len(files)} file(s), {len(text):,} bytes")
        for sign, value in signs.items():
            say(f"    {sign}: found {text.count(value.encode())} times")


def topic_levels(at):
    host, files = at.host, {}
    files[GOALS] = workflow("GOAL", "idea, Idea, todo", "running, Running, doing", "reached, Reached, done")
    files["goals/cards/GOAL-1.md"] = card("GOAL-1", "Sell online", moves(("running", 40)))
    files[FEATURES] = workflow("FEAT", "planned, Planned, todo", "open, Open, doing", "closed, Closed, done")
    files["features/cards/FEAT-1.md"] = card("FEAT-1", "Checkout", moves(("planned", 30), ("open", 20)), parent="GOAL-1", order=2)
    files["features/cards/FEAT-2.md"] = card("FEAT-2", "Catalogue", moves(("planned", 60), ("open", 50), ("closed", 0)), parent="GOAL-1", order=3)
    files["features/cards/FEAT-3.md"] = card("FEAT-3", "Gift cards", moves(("planned", 30)), parent="GOAL-1", order=1, dependencies="[FEAT-1, FEAT-2]")
    files[STORIES] = workflow("SHOP", *STORY_STATES)

    def add(number, title, steps, parent):
        files[f"stories/cards/SHOP-{number}.md"] = card(f"SHOP-{number}", title, steps, parent=parent)

    # One card is finished on every one of the last 30 days, so every simulated day of a forecast finishes exactly one too.
    for at_day in range(30):
        add(101 + at_day, f"Finished {at_day} days ago", [("build", ago(at_day, "00:00:00")), ("done", ago(at_day, "00:00:01"))], "FEAT-1" if at_day in (3, 4) else "FEAT-2")
    add(1, "Pay by card", moves(("backlog", 5), ("build", 2)), "FEAT-1")
    add(2, "Pay by invoice", moves(("backlog", 5)), "FEAT-1")
    add(3, "Show the total", moves(("backlog", 5)), "FEAT-1")
    add(4, "Buy a gift card", moves(("backlog", 5)), "FEAT-3")
    host.add("shop", files)
    say("One repository with three workflow files, one per level:")
    say("  goals/workflow.md: GOAL-1 'Sell online', in progress")
    say("  features/workflow.md, every card names GOAL-1 as its parent: FEAT-1 'Checkout' in progress, FEAT-2 'Catalogue' closed, FEAT-3 'Gift cards' planned. "
        "FEAT-3 comes first in the order, but its card says 'dependencies: [FEAT-1, FEAT-2]': it waits for those two")
    say("  stories/workflow.md: 30 finished cards, one per day for the last 30 days, two of them name FEAT-1 and 28 name FEAT-2; "
        "SHOP-1 (in progress), SHOP-2 and SHOP-3 (to do) name FEAT-1; SHOP-4 (to do) names FEAT-3")
    connection = at.connect(f"{host.https}/shop")
    top = at.add_level("Program", "Programs", "Goal", "Goals")
    team = at.add_unit("Checkout team", connection)
    product = at.add_unit("Shop", connection, FEATURES, {"toDoStates": ["Planned"], "doingStates": ["Open"], "doneStates": ["Closed"]}, level=2)
    program = at.add_unit("Online business", connection, GOALS, {"toDoStates": ["Idea"], "doingStates": ["Running"], "doneStates": ["Reached"]}, level=top)
    for unit, level in ((team, 1), (product, 2), (program, top), (product, 2), (program, top)):
        at.refresh(unit, level)
    say(f"\nBy hand. The unit on the lowest level finished exactly one card on each of the last 30 days and works on one Feature at a time, so each day finishes one more card.\n"
        f"  FEAT-1: 5 cards, 2 finished, 3 left. FEAT-3 comes before it but waits for it, so its last card is the 3rd from now.\n"
        f"  FEAT-3: 1 card, none finished, 1 left. It waits for FEAT-1, and FEAT-2 is finished already, so its card is the 4th from now.\n"
        f"  Without the waiting it would be the other way round: FEAT-3 done with the 1st card from now, FEAT-1 with the 4th.\n"
        f"  FEAT-2: 28 cards, all finished.\n"
        f"  GOAL-1: 5 + 28 + 1 = 34 cards, 30 finished, 4 left: done with the 4th card from now. Counted in the items one level below it: 3, of which 1 is finished.\n"
        f"  The days after today are {', '.join(f'{number}: {day_ago(-number)}' for number in range(1, 6))}.")
    say("\n== The units above, over REST: each item, its parent, what it waits for, its progress and its forecast")
    for unit, level in ((product, 2), (program, top)):
        say(f"  {at.names[(level, unit)]} (level {level}):")
        listed = json.loads(at.rest(f"/api/latest/levels/{level}/units/{unit}/items")["body"])
        for item in sorted(listed["features"], key=lambda one: one["referenceId"]):
            forecast = ", ".join(f"{one['probability']:g}% {one['expectedDate'][:10]}" for one in item["forecasts"]) or "none"
            waits = ", ".join(f"{one['referenceId']} {one['name']}" + (" (placed below it in the order)" if one["blockerPositionedBelow"] else "")
                              + (f" (not taken into account: {one['notHonouredReason']})" if one["notHonouredReason"] else "") for one in item["dependsOn"]) or "nothing"
            say(f"    {item['referenceId']} {item['name']} | {item['state']} | parent {item['parentWorkItemReference'] or '-'} | waits for {waits} | finished {item['progressDone']} of {item['progressTotal']} | forecast {forecast}")
    say("\n== The same on the screen")
    at.lists("Shop", "Online business")


def topic_unreadable(at):
    shop = at.host.add("shop", stories(**worked_out_cards()))
    unit = at.add_unit("Checkout", at.connect(f"{at.host.https}/shop"))
    at.refresh(unit)
    before = at.state_of(unit)
    at.show_state(before)

    def show():
        at.refresh(unit)
        at.screen(["refreshHistory", {"unit": "Checkout"}])
        return at.show_against(before, unit)

    say("\n== 1. One commit: SHOP-3 says 'status: next' but its last move went to build; SHOP-5 lost its title; the new card SHOP-9 was moved to a state the "
        "workflow does not have; the new card SHOP-10 has a time without a time zone. In the same commit SHOP-7 got another title and SHOP-2 was deleted")
    shop.commit({story("SHOP_3"): card("SHOP-3", "Pay by invoice", moves(("backlog", 20), ("build", 15), ("done", 10), ("build", 4)), status="next"),
                 story("SHOP_5"): card("SHOP-5", None, moves(("backlog", 20), ("build", 9), ("next", 7), ("build", 2))),
                 story("SHOP_9"): card("SHOP-9", "Fly to the moon", moves(("backlog", 2), ("orbit", 1))),
                 story("SHOP_10"): card("SHOP-10", "Opening hours", [("backlog", f"{day_ago(1)}T10:00:00")]),
                 story("SHOP_7"): card("SHOP-7", "Gift wrapping in two colours", moves(("backlog", 20), ("next", 3))), story("SHOP_2"): None})
    show()
    say("\n== 2. A file without any header is added as stories/cards/draft.md, SHOP-11 is there twice, and SHOP-1 is deleted. Nobody can say which card draft.md holds")
    shop.commit({"stories/cards/draft.md": "Just an idea.\n", story("SHOP_1"): None, story("SHOP_11"): card("SHOP-11", "Copied", moves(("build", 1))),
                 "stories/cards/SHOP-11-copy.md": card("SHOP-11", "Copied", moves(("build", 1)))})
    show()
    say("\n== 3. Every mistake is corrected, and draft.md and the copy are removed")
    shop.commit({**{story(name): text for name, text in worked_out_cards().items() if name in ("SHOP_3", "SHOP_5")}, "stories/cards/draft.md": None,
                 "stories/cards/SHOP-11-copy.md": None, story("SHOP_9"): card("SHOP-9", "Fly to the moon", moves(("backlog", 2), ("build", 1))),
                 story("SHOP_10"): card("SHOP-10", "Opening hours", moves(("backlog", 1)))})
    show()


CSV_COLUMNS = {"Delimiter": ",", "Date Time Format": "yyyy-MM-dd", "Tag Separator": "|", "ID Column": "ID", "Name Column": "Name", "State Column": "State",
               "Type Column": "Type", "Started Date Column": "Started", "Closed Date Column": "Closed", "Created Date Column": "Created",
               "Parent Reference Id Column": "Parent", "Tags Column": "Tags", "Url Column": "Url", "Current State Since Column": "", "Synthesize State Journey For Demo": "False",
               "Owning Team Column": "Owner", "Estimated Size Column": "Size", "Depends On Column": ""}


def topic_same_numbers(at):
    names = dict((state.split(", ")[0], state.split(", ")[1]) for state in STORY_STATES)
    lines = ["ID,Name,State,Type,Started,Closed,Created"]
    for number, title, steps, _, started, closed, *_ in WORKED_OUT:
        lines.append(",".join([number, title, names[steps[-1][0]], "User Story", day_ago(started) if started is not None else "", day_ago(closed) if closed is not None else "", day_ago(steps[0][1])]))
    at.host.add("shop", stories(**{number.replace("-", "_"): card(number, title, moves(*steps), type="User Story") for number, title, steps, *_ in WORKED_OUT}))
    say("The same eight items twice: as cards, where Lighthouse works out the dates from the moves, and as this CSV file, where a person wrote down the dates:")
    for line in lines:
        say(f"    {line}")
    cards = at.add_unit("Reads cards", at.connect(f"{at.host.https}/shop"))
    csv = must(ask(None, CONNECTIONS, "POST", {"id": 0, "name": "File", "workTrackingSystem": "Csv", "authenticationMethodKey": "none", "additionalFieldDefinitions": [],
                                               "options": [option(key, value, optional=True) for key, value in CSV_COLUMNS.items()]}), "creating the CSV connection")["id"]
    file = at.add_unit("Reads the file", csv, "\n".join(lines), types=["User Story"])
    for unit in (cards, file):
        at.refresh(unit)
    say("\n== The items: cards on the first line, the CSV file on the second. A CSV file has no moves")
    held = at.items(cards), at.items(file)
    for number, *_ in WORKED_OUT:
        for what, items in zip(("cards", "file "), held):
            say(f"  {number} {what} | {items.get(number, '(no item)')}")
    say(f"\n== The numbers from {day_ago(29)} to {day_ago(0)}")
    first, second = at.numbers(cards), at.numbers(file)
    for name in first:
        shown = [in_words(numbers[name]) for numbers in (first, second)]
        say(f"  {name}\n    cards: {shown[0]}\n    file:  {shown[1]}\n    difference: {'none' if shown[0] == shown[1] else 'YES'}")


def refused_after_a_good_read(at):
    """What was read with the right token stays out of reach for a connection whose token the host refuses."""
    host, wrong = at.host, "made-up-wrong-token"
    say("\n== A connection with a wrong token, at the address that another connection has just read with the right one")
    private = host.add("private-shop", stories(SHOP_1=card("SHOP-1", "Only for those with the token", moves(("build", 2)))))
    refused = at.connect(private.address, "Wrong token", token=wrong)
    private.needs_token = True
    say("  When it was made, the host let everybody in. From here on the host answers only the right token.")
    allowed = at.connect(private.address, "Right token", token=host.token)
    reader, outsider = at.add_unit("Has the right token", allowed), at.add_unit("Has the wrong token", refused)
    at.refresh(reader)
    say(f"  Cards of the unit with the right token: {at.items(reader) or 'none'}")
    host.forget_requests()
    say(f"  The check of a new connection with the wrong token says: {at.check(**at.sign_in(private.address, token=wrong))}")
    say(f"  The test of the stored connection says: {at.gql(TEST, id=refused)['testConnection']}")
    at.screen(["goto", {"path": f"/levels/1/units/{outsider}/settings"}], ["openBoards", {"tracker": "Kanban as Code"}], ["wait", {"seconds": 2}], ["pickerText"])
    since = at.size_of_the_log()
    at.refresh(outsider)
    at.reason_of_the_failure(since)
    say(f"  Cards of the unit with the wrong token: {at.items(outsider) or 'none'}")
    at.show_requests()


def topic_memory(at):
    host, app = at.host, at.app
    in_the_title, in_the_text, in_a_note = "Title-marker-4711", "Text-marker-4711", "Note-marker-4711"
    shop = host.add("shop", {**stories(SHOP_1=card("SHOP-1", in_the_title, moves(("build", 3)), text=in_the_text)),
                             **{f"stories/cards/SHOP-{number}.md": card(f"SHOP-{number}", f"Card {number}", moves(("backlog", 30), ("build", 9), ("done", 2))) for number in range(2, 301)},
                             "docs/note.txt": in_a_note, "pictures/shop.png": os.urandom(5_000_000)})
    newest = packed_size(shop)
    shop.add_history(300, 200_000)
    say("The repository: 300 cards, a text file and a picture of 5,000,000 bytes that does not compress. Then 300 more commits, each of which replaces a file of 200,000 bytes by another one that does not compress.")
    say(f"  Packed by git: {newest:,} bytes before those 300 commits, {packed_size(shop):,} bytes with the whole history of {shop.git('rev-list', '--count', 'HEAD')} commits.")
    connection = at.connect(shop.address)
    unit = at.add_unit("Checkout", connection)
    say("  Lighthouse is restarted, so that nothing it read before is in its memory.")
    host.forget_requests()
    at.offer(True)

    def downloaded(what, unit=unit):
        say(f"\n== {what}")
        at.refresh(unit)
        say(f"  Bytes the git host sent: {sum(one['bytes'] for one in host.requests):,}")
        at.show_requests()

    downloaded("The first refresh after the start, with everything that was asked since the start")
    downloaded("A second refresh, nothing changed in the repository")
    second = at.add_unit("Another unit, same file", connection)
    at.show_requests("When that second unit was added, the git host was asked")
    downloaded("A refresh of that second unit", second)
    before = at.items(unit)
    shop.commit({"stories/cards/SHOP-301.md": card("SHOP-301", "A new card", moves(("build", 1))), "stories/cards/SHOP-3.md": None,
                 "stories/cards/SHOP-2.md": card("SHOP-2", "Card 2 with another title", moves(("backlog", 30), ("build", 9)))})
    committed = time.monotonic()
    downloaded("A refresh right after one commit that adds SHOP-301, changes SHOP-2 (another title, no longer done) and deletes SHOP-3")
    now = at.items(unit)
    say(f"  {time.monotonic() - committed:.1f} seconds after the commit the unit holds {len(now)} items; before it held {len(before)}:")
    for number in sorted(before.keys() | now.keys()):
        if before.get(number) != now.get(number):
            say(f"    {number}: {before.get(number, '(not there)')} -> {now.get(number, '(not there)')}")
    say(f"  The units hold {len(at.items(unit))} and {len(at.items(second))} items; only the first one was refreshed after that commit.")
    downloaded("A refresh after that, nothing changed")
    refused_after_a_good_read(at)
    say("\n== The disk. Searched: the folder with the data of this Lighthouse, its logs, and its folder for temporary files, which lies in there too")
    # Copies this command made itself: the pages, the demo data and the compiled page objects.
    own = (f"{app.run}/wwwroot", f"{app.run}/Factories", f"{app.folder}/page-objects")
    files = [path for path in files_below(app.folder, own) if path != at.captured]
    for path in files:
        say(f"    {os.path.relpath(path, app.folder)}: {os.path.getsize(path):,} bytes")
    others = list(others_below(app.folder, own))
    say(f"  not searched, because these are no files and hold no content: {len(others)}")
    for path, kind in others:
        say(f"    {os.path.relpath(path, app.folder)}: {kind}")
    say(f"  in the folder for temporary files: {len(files_below(at.temporary))} files, {len(list(others_below(at.temporary)))} pipes, sockets and links")
    say(f"  folders called .git: {sum('.git' in folders for _, folders, _ in os.walk(app.folder))}")
    content = b"".join(open(path, "rb").read() for path in files)
    for what, sign in (("the title of SHOP-1, which an item shows", in_the_title.encode()), ("the text below the header of SHOP-1", in_the_text.encode()),
                       ("the text file of the repository", in_a_note.encode()), ("32 bytes from the middle of the picture", open(f"{shop.folder}/pictures/shop.png", "rb").read()[2_500_000:2_500_032])):
        say(f"  {what}: found {content.count(sign)} times")
    say("\n== Is keeping a local copy offered? The form of the connection")
    at.screen(["fieldsPerSignIn", {"type": NAME}])


def packed_size(repository):
    repository.git("gc", "--quiet")
    return int(re.search(r"size-pack: (\d+)", repository.git("count-objects", "-v")).group(1)) * 1024


def beside_a_git_host(topic):
    def run(app):
        host = CardHost(HOST_PORT)
        try:
            topic(Cards(app, host))
        finally:
            app.stop()
            host.remove()
    return run


TOPICS = {name[len("topic_"):].replace("_", "-"): beside_a_git_host(topic) for name, topic in list(globals().items()) if name.startswith("topic_")}
tl.run_topic(TOPICS, TOPIC, __doc__)
