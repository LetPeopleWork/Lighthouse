"""Shows what a real, throwaway Lighthouse does with connections over GraphQL, over REST and in the app.

Usage: graphql-connections-show <topic>
  list-and-form     connections of several trackers over REST, GraphQL, in the list and in the edit form; a stored
                    secret that can no longer be read; a made-up secret searched for in every answer and page; what the
                    app says about the units of a connection when its additional fields change
  rights            a signed-in person without rights and the admin of one unit ask to read and change connections, for
                    a stored number and a number no connection has; a System Admin asks for that missing number
  create-forms      every tracker the app offers is added through the app's own form against the stand-in: what the
                    page says after the check, the list, the edit form after a reload
  create-check-edit every tracker the app offers is checked, created and edited over GraphQL against a local stand-in;
                    refused addresses; a changed address; an additional field the tracker does not know; a slow tracker
  two-editors       two saves made from the same version, without and with Premium; removing a field that is in use
  in-use            deleting a connection that a unit uses, and one that nothing uses
  boards            the boards of a Jira stand-in over GraphQL, REST and in the picker, one board chosen and taken
                    into a unit's settings; then the stand-in refuses; the boards of a CSV connection
  sign-in-and-health  starting and ending a sign-in at a tracker, health and test, over REST, GraphQL and on screen
  load-failures     the list and both forms while reads are refused or held back, Retry, a number no connection has
  rest              the REST addresses: status, body, and whether the published API description marks them deprecated

It builds the checked-out version, runs it the way a release runs, on its own port with its own database, and removes
everything at the end. The tracker is a small local server of this script; no real tracker is reached and every secret is
made up. It prints what was sent and what came back, and judges nothing.
"""
import json
import os
import subprocess
import sys
import threading
import time
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

from throwaway_lighthouse import MISSING, Prepared, ask, configure, in_a_browser, run_topic, say

REPO = sys.argv[1]
TOPIC = sys.argv[2] if len(sys.argv) > 2 else ""
configure(REPO, 5311, "graphql-connections-show")
STAND_IN_PORT = 5312
STAND_IN = f"http://127.0.0.1:{STAND_IN_PORT}"
SECRET = "made-up-secret-7Qx9-do-not-show"
CONNECTIONS = "/api/latest/worktrackingsystemconnections"
os.environ["Lighthouse__BaseUrl"] = "http://localhost:5311"
# Linear has one fixed public address. A proxy that does not exist keeps the server from reaching it, or anything outside.
os.environ["HTTPS_PROXY"] = os.environ["https_proxy"] = "http://127.0.0.1:1"
os.environ["NO_PROXY"] = os.environ["no_proxy"] = "localhost,127.0.0.1"

ASKED = ("id name tracker version highestPlace signIn { method needsReconnect needsConsent grantedRights } "
         "options { key value isOptional secretState } usedBy { leafUnits upperUnits } "
         "additionalFields { id displayName reference isPredefined } "
         "writeBackMappings { id level valueSource additionalFieldId targetValueType dateFormat }")
REFUSAL = "refusal { reason message }"
VERDICT = "code message technicalDetails field"
TRACKERS = ("query Trackers { trackers { tracker name signInMethods { key displayName options "
            "{ key displayName isSecret isOptional isAddress } } options { key value isSecret isOptional } } }")
ONE = f"query Connection($id: Int!) {{ connection(id: $id) {{ {ASKED} }} }}"
ALL = f"query Connections {{ connections {{ {ASKED} }} }}"
CHOICES = "query ConnectionChoices { connectionChoices { id name tracker highestPlace } }"
CHECK = f"mutation CheckConnection($connection: ConnectionToCheck!) {{ checkConnection(connection: $connection) {{ {VERDICT} }} }}"
CREATE = f"mutation CreateConnection($connection: NewConnection!) {{ createConnection(connection: $connection) {{ connection {{ id name version }} {REFUSAL} }} }}"
EDIT = f"mutation EditConnection($id: Int!, $edit: ConnectionEdit!) {{ editConnection(id: $id, edit: $edit) {{ connection {{ id name version }} {REFUSAL} }} }}"
DELETE = f"mutation DeleteConnection($id: Int!) {{ deleteConnection(id: $id) {{ {REFUSAL} }} }}"
FIELDS = ("mutation SaveAdditionalFields($connectionId: Int!, $edit: AdditionalFieldsEdit!) { saveAdditionalFields("
          f"connectionId: $connectionId, edit: $edit) {{ fields {{ id displayName reference }} version {REFUSAL} }} }}")
MAPPINGS = ("mutation SaveWriteBackMappings($connectionId: Int!, $level: Int!, $edit: WriteBackMappingsEdit!) { "
            "saveWriteBackMappings(connectionId: $connectionId, level: $level, edit: $edit) "
            f"{{ mappings {{ id level valueSource additionalFieldId }} version {REFUSAL} }} }}")
BOARDS = "query Boards($id: Int!) { connection(id: $id) { boards { boards { id name } refusal { code message technicalDetails field } } } }"
BOARD = ("query Board($id: Int!, $board: String!) { connection(id: $id) { board(id: $board) { board { dataRetrievalValue "
         "workItemTypes toDoStates doingStates doneStates } refusal { code message } } } }")
HEALTH_ASKED = "connectionId connectionName tracker state message observedAt"
SIGN_IN = "mutation StartTrackerSignIn($id: Int!) { startTrackerSignIn(connectionId: $id) { authorizationUrl refusal { reason } } }"
SIGN_OUT = "mutation EndTrackerSignIn($id: Int!) { endTrackerSignIn(connectionId: $id) { refusal { reason } } }"
HEALTH = f"query ConnectionHealth {{ connectionHealth {{ {HEALTH_ASKED} }} }}"
TEST = f"mutation TestConnection($id: Int!) {{ testConnection(id: $id) {{ {HEALTH_ASKED} }} }}"


class Tracker(BaseHTTPRequestHandler):
    """A stand-in for a tracker. How it behaves is set by the topic."""
    delay, refuse, seen = 0, None, []
    holds_an_item = False
    unknown_fields = True

    def answer(self):
        Tracker.seen.append(f"{self.command} {self.path}")
        length = int(self.headers.get("Content-Length") or 0)
        self.rfile.read(length)
        time.sleep(Tracker.delay)
        path = self.path.split("?")[0]
        status, body = 200, {}
        if Tracker.refuse:
            status, body = Tracker.refuse, {"errorMessages": ["The stand-in refuses this on purpose"], "message": "The stand-in refuses this on purpose"}
        elif path.endswith("/serverInfo"):
            body = {"deploymentType": "Cloud", "version": "1001.0.0"}
        elif path.endswith("/myself"):
            body = {"accountId": "made-up", "displayName": "Stand-in user", "timeZone": "UTC"}
        elif path.endswith("/board"):
            body = {"startAt": 0, "maxResults": 50, "isLast": True, "total": 2,
                    "values": [{"id": 1, "name": "Alpha board", "type": "kanban"}, {"id": 2, "name": "Bravo board", "type": "kanban"}]}
        elif path.endswith("/configuration"):
            body = {"id": 1, "name": "Alpha board", "filter": {"id": "100"}, "columnConfig": {"columns": [
                {"name": "To Do", "statuses": [{"id": "1"}]}, {"name": "Doing", "statuses": [{"id": "2"}]},
                {"name": "Done", "statuses": [{"id": "3"}]}]}}
        elif "/filter/" in path:
            body = {"id": "100", "jql": "project = STAND AND issuetype = Story ORDER BY rank"}
        elif path.endswith("/status"):
            body = [{"id": str(number), "name": name, "statusCategory": {"key": key}} for number, name, key in
                    ((1, "Open", "new"), (2, "In Progress", "indeterminate"), (3, "Closed", "done"))]
        elif path.endswith("/field"):
            body = [{"id": "summary", "key": "summary", "name": "Summary"}, {"id": "customfield_10001", "key": "customfield_10001", "name": "Known field"},
                    {"id": "customfield_10019", "key": "customfield_10019", "name": "Rank"}, {"id": "labels", "key": "labels", "name": "Labels"}]
        elif path.endswith("/issueLinkType"):
            body = {"issueLinkTypes": [{"id": "1", "name": "Blocks", "inward": "is blocked by", "outward": "blocks"}]}
        elif path.endswith("/issuetype"):
            body = [{"id": "1", "name": "Story"}, {"id": "2", "name": "Bug"}]
        elif "/search" in path or path.endswith("/issue"):
            items = [{"id": "1", "key": "STAND-1", "fields": {
                "summary": "A made-up item", "created": "2026-01-05T09:00:00.000+0000", "updated": "2026-01-06T09:00:00.000+0000",
                "issuetype": {"id": "2", "name": "Bug"}, "status": {"id": "2", "name": "In Progress"}, "labels": []}}] if Tracker.holds_an_item else []
            body = {"issues": items, "isLast": True, "total": len(items), "startAt": 0, "maxResults": 50}
        data = json.dumps(body).encode()
        self.send_response(status)
        self.send_header("Content-Type", "application/json")
        self.send_header("Content-Length", str(len(data)))
        self.end_headers()
        self.wfile.write(data)

    do_GET = do_POST = do_PUT = answer

    def log_message(self, *_):
        pass


class Instance:
    def __init__(self, app, premium=True):
        self.app = app
        os.environ["EXAMINE_DATABASE"] = app.database
        self.at = Prepared(app, reports=False)
        self.alex, self.sam = self.at.keys["Alex"], self.at.keys["Sam"]
        self.captured = f"{app.folder}/captured.txt"
        self.pages = None
        self.server = ThreadingHTTPServer(("127.0.0.1", STAND_IN_PORT), Tracker)
        threading.Thread(target=self.server.serve_forever, daemon=True).start()
        say("The instance: the product's own demo data for three levels, sign-in on, Alex is System Admin, Sam has no rights. "
            f"Premium licence imported. A stand-in tracker of this script listens on {STAND_IN}.")
        if not premium:
            self.without_premium()

    def without_premium(self):
        for (table,) in self.app.sql("SELECT name FROM sqlite_master WHERE type='table' AND name LIKE 'License%'"):
            self.app.sql(f'DELETE FROM "{table}"')
            say(f"The stored licence was removed (table {table}): from here on the instance has no Premium.")
        self.app.stop()
        self.app.start(sign_in=False)
        say("Sign-in needs Premium, so from here on the instance runs with sign-in off.")

    def keep(self, text):
        with open(self.captured, "a") as captured:
            captured.write(text + "\n")

    def send(self, key, path, method="GET", body=None, what="", show=True, cut=900):
        answer = ask(key, path, method, body)
        self.keep(answer["body"])
        if show:
            sent = f" sent {json.dumps(body)[:400]}" if body is not None else ""
            say(f"  REST {what}{method} {path}{sent}\n    answered {answer['status']}: {answer['body'][:cut] or '(empty)'}")
        return answer

    def gql(self, key, query, variables=None, what="", show=True, cut=900, timeout=60):
        started = time.time()
        answer = ask(key, "/api/graphql", "POST", {"query": query, "variables": variables or {}}, timeout=timeout)
        self.keep(answer["body"])
        if show:
            operation = query.split("(")[0].split("{")[0].strip()
            say(f"  GraphQL {what}{operation} {json.dumps(variables or {})[:500]}\n    answered {answer['status']}: {answer['body'][:cut]}")
        answer["seconds"] = time.time() - started
        try:
            answer["data"] = json.loads(answer["body"]).get("data")
        except ValueError:
            answer["data"] = None
        return answer

    def templates(self):
        return json.loads(self.send(self.alex, f"{CONNECTIONS}/supported", show=False)["body"])

    def options_for(self, template, method, address=STAND_IN):
        """The options the tracker asks for with this way of signing in, filled with made-up values."""
        named = {option["key"]: option for option in template.get("options") or []}
        for offered in template.get("availableAuthenticationMethods") or []:
            if offered["key"] == method["key"]:
                named.update({option["key"]: option for option in offered.get("options") or []})
        filled = []
        for key, option in named.items():
            secret = bool(option.get("isSecret"))
            value = option.get("value") or ""
            if secret:
                value = SECRET
            elif "url" in key.lower() or "instance" in key.lower() or "organization" in key.lower():
                value = address
            elif not value and not option.get("isOptional"):
                value = "made-up@example.test"
            filled.append({"key": key, "value": value, "isSecret": secret, "isOptional": bool(option.get("isOptional"))})
        return filled

    def offered(self):
        """For each tracker the app offers: its REST template and its first way of signing in that is not at the tracker."""
        for template in self.templates():
            methods = template.get("availableAuthenticationMethods") or [{"key": template.get("authenticationMethodKey")}]
            plain = [method for method in methods if "oauth" not in method["key"].lower()]
            yield template, (plain or methods)[0]

    def body_for(self, tracker, name, address=STAND_IN, method_key=None):
        template, method = next(pair for pair in self.offered() if pair[0]["workTrackingSystem"] == tracker)
        if method_key:
            method = next(one for one in template["availableAuthenticationMethods"] if one["key"] == method_key)
        return {"id": 0, "name": name, "workTrackingSystem": tracker, "authenticationMethodKey": method["key"],
                "options": self.options_for(template, method, address)}

    def make(self, tracker, name, method_key=None):
        answer = self.send(self.alex, CONNECTIONS, "POST", self.body_for(tracker, name, method_key=method_key), show=False)
        if answer["status"] not in (200, 201):
            say(f"  creating the {tracker} connection '{name}' over REST answered {answer['status']}: {answer['body'][:600]}")
            return None
        number = json.loads(answer["body"])["id"]
        say(f"  made over REST: {tracker} connection '{name}', number {number}, address {STAND_IN}, every secret is {SECRET}")
        return number

    def one(self, number):
        answer = self.gql(self.alex, ONE, {"id": number}, show=False)
        if not (answer["data"] or {}).get("connection"):
            say(f"  reading connection {number} whole over GraphQL answered {answer['status']}: {answer['body'][:600]}")
            answer = self.gql(self.alex, "query Connection($id: Int!) { connection(id: $id) { id version name } }", {"id": number}, what="without the rest: ")
            return {"additionalFields": [], **answer["data"]["connection"]}
        return answer["data"]["connection"]

    def numbers(self):
        return [connection["id"] for connection in json.loads(self.send(self.alex, CONNECTIONS, show=False)["body"])]

    def stored(self):
        rows = {}
        for (table,) in self.app.sql("SELECT name FROM sqlite_master WHERE type='table' AND (name LIKE 'WorkTrackingSystem%' "
                                     "OR name LIKE 'AdditionalField%' OR name LIKE 'WriteBack%')"):
            rows[table] = self.app.sql(f'SELECT * FROM "{table}" ORDER BY 1')
        return rows

    def screen(self, *steps, person=None):
        if not self.pages:
            self.pages = f"{self.app.folder}/page-objects"
            compiled = subprocess.run(["node_modules/.bin/tsc", "--outDir", self.pages, "--sourceMap", "false"],
                                      cwd=f"{REPO}/Lighthouse.EndToEndTests", capture_output=True, text=True)
            if compiled.returncode:
                raise SystemExit(f"compiling the page objects of the E2E tests failed: {compiled.stdout[-1500:]}")
        in_a_browser("graphql-connections-screen.mjs", None, "steps", steps=steps, person=person or self.alex, captured=self.captured,
                     env={"EXAMINE_PAGES": self.pages, "NODE_PATH": f"{REPO}/Lighthouse.EndToEndTests/node_modules"})

    def search_for_secrets(self):
        with open(self.captured) as captured:
            text = captured.read()
        stored = [value for (value,) in self.app.sql('SELECT "Value" FROM "WorkTrackingSystemConnectionOption" WHERE "IsSecret"=1') if value]
        say(f"\nSearched: every REST and GraphQL answer above and the text and HTML of every page looked at, {len(text)} characters.")
        for what, value in [("the made-up secret", SECRET)] + [(f"stored form {n + 1} of a secret", v) for n, v in enumerate(stored)]:
            place = text.find(value)
            say(f"  {what}: " + ("found nowhere" if place < 0 else f"FOUND: ...{text[max(0, place - 200):place + 100]}..."))


LIST = "/settings/system/connections"
def goto(path): return ["goto", {"path": path}]
def look(what): return ["look", {"what": what}]
def form(number): return f"{LIST}/{number}/edit"


def topic_list_and_form(app):
    it = Instance(app)
    made = [it.make("Jira", "Stand-in Jira"), it.make("AzureDevOps", "Stand-in Azure DevOps"), it.make("Linear", "Stand-in Linear")]
    say("\n== 1. The same connections over REST and over GraphQL")
    it.send(it.alex, CONNECTIONS, cut=6000)
    for number in it.numbers():
        it.gql(it.alex, ONE, {"id": number}, cut=2500)
    it.gql(it.alex, ALL, show=True, cut=600)
    say("\n== 2. In the app: the list, then the edit form of one")
    it.screen(goto(LIST), ["rows"], ["edit", {"name": "Stand-in Jira"}], look("edit form of Stand-in Jira"))
    say("\n== 3. A save with a secret, one success and one refusal, over GraphQL and REST")
    body = it.body_for("Jira", "Saved with a secret")
    fields = {"name": body["name"], "signInMethod": body["authenticationMethodKey"], "options": body["options"]}
    created = it.gql(it.alex, CREATE, {"connection": {"tracker": "JIRA", **fields}})
    number = created["data"]["createConnection"]["connection"]["id"] if (created["data"] or {}).get("createConnection", {}).get("connection") else made[0]
    it.gql(it.alex, EDIT, {"id": number, "edit": {**fields, "version": it.one(number)["version"]}})
    it.gql(it.alex, EDIT, {"id": number, "edit": {**fields, "version": "00000000-0000-0000-0000-000000000000"}}, what="from an old version: ")
    Tracker.refuse = 401
    it.gql(it.alex, CHECK, {"connection": {"tracker": "JIRA", "signInMethod": fields["signInMethod"], "options": fields["options"]}}, what="stand-in answers 401: ")
    it.send(it.alex, f"{CONNECTIONS}/validate", "POST", body)
    Tracker.refuse = None
    say("\n== 4. A stored secret that can no longer be read")
    rows = app.sql('SELECT "Id", "Value" FROM "WorkTrackingSystemConnectionOption" WHERE "IsSecret"=1 AND "WorkTrackingSystemConnectionId"=?', (made[0],))
    for row, value in rows:
        half = len(value) // 2
        broken = value[:half] + ("A" if value[half] != "A" else "B") + value[half + 1:]
        app.sql('UPDATE "WorkTrackingSystemConnectionOption" SET "Value"=? WHERE "Id"=?', (broken, row))
    say(f"One character in the middle of the stored form of {len(rows)} secret(s) of 'Stand-in Jira' was changed in the database.")
    it.app.stop()
    it.app.start(sign_in=True)
    it.gql(it.alex, ONE, {"id": made[0]}, cut=2500)
    it.send(it.alex, CONNECTIONS, cut=3000)
    it.screen(goto(LIST), ["rows"], goto(form(made[0])), look("edit form with the unreadable secret"))
    shown_units_of_a_connection(it, made[1])
    it.search_for_secrets()


def shown_units_of_a_connection(it, number):
    say("\n== 5. What the app says about the units of a connection, when its additional fields change")
    for level in (1, 2):
        unit = min(it.at.units[level])
        it.app.sql('UPDATE "Units" SET "WorkTrackingSystemConnectionId"=? WHERE "Id"=? AND "LevelId"=?', (number, unit, level))
        say(f"In the database, the unit '{it.at.units[level][unit]}' (level {level}) was put on 'Stand-in Azure DevOps'.")
    say(f"  GraphQL says it is used by: {it.one(number)['usedBy']}")
    it.screen(goto("/settings/organization/connection-mapping"), ["mappingOf", {"name": "Stand-in Azure DevOps"}],
              ["everything", {"what": "Connection mapping of 'Stand-in Azure DevOps'"}],
              ["saveNewField", {"name": "A new field", "reference": "Custom.NewField"}],
              look("after saving a new additional field"))


def without_demo_settings(it, unit):
    it.app.sql('UPDATE "Units" SET "CycleTimeDefinitions"=?, "EstimationAdditionalFieldDefinitionId"=NULL WHERE "Id"=? AND "LevelId"=1',
               ("[]", unit))
    say(f"In the database, the named cycle times and the estimation field of the unit '{it.at.units[1][unit]}' were removed. Both belong "
        "to the demo data: the cycle times name its states, the field is one of its connection, and the unit's settings are not "
        "saved on another board and connection while they are set.")


def board_taken_over():
    return [["offeredBoards"], ["board", {"name": "Alpha board"}], ["wait", {"seconds": 3}],
            look("after choosing Alpha board"), ["confirmBoard"], ["wait", {"seconds": 8}],
            ["look", {"what": "the settings of the unit after Confirm", "whole": True}], ["unitSettings"],
            ["reload"], ["wait", {"seconds": 3}],
            ["look", {"what": "the settings of the unit after a reload", "whole": True}], ["unitSettings"]]


def topic_rights(app):
    it = Instance(app)
    number = it.make("Jira", "Stand-in Jira")
    body = it.body_for("Jira", "Sam's change")
    fields = {"name": body["name"], "signInMethod": body["authenticationMethodKey"], "options": body["options"]}
    version = it.one(number)["version"]
    to_check = {"tracker": "JIRA", "signInMethod": fields["signInMethod"], "options": fields["options"]}

    def tries(target):
        return [(ALL, {}), (ONE, {"id": target}), (TRACKERS, {}), (BOARDS, {"id": target}), (BOARD, {"id": target, "board": "1"}),
                (CHECK, {"connection": {**to_check, "id": target}}), (CREATE, {"connection": {"tracker": "JIRA", **fields}}),
                (EDIT, {"id": target, "edit": {**fields, "version": version}}), (DELETE, {"id": target}),
                (FIELDS, {"connectionId": target, "edit": {"version": version, "fields": [], "startUpdates": False}}),
                (MAPPINGS, {"connectionId": target, "level": 1, "edit": {"version": version, "mappings": []}}),
                (SIGN_IN, {"id": target}), (SIGN_OUT, {"id": target}), (HEALTH, {}), (TEST, {"id": target})]

    def asks(who, key):
        say(f"\n== {who}: each operation for the stored connection {number} and for {MISSING}, which no connection has")
        before = it.stored()
        for (query, stored), (_, missing) in zip(tries(number), tries(MISSING)):
            first = it.gql(key, query, stored, what=f"{who}, stored: ", cut=400)
            if stored == missing:
                continue
            second = it.gql(key, query, missing, what=f"{who}, missing: ", cut=400)
            say(f"    the two answer texts: {'the same' if first['body'] == second['body'] else 'DIFFERENT'}")
        after = it.stored()
        say(f"  stored rows of the connection tables before and after {who}'s requests: {'the same' if before == after else 'DIFFERENT'} "
            f"({', '.join(f'{table} {len(rows)}' for table, rows in after.items())}); requests that reached the stand-in: {Tracker.seen}")

    Tracker.seen = []
    asks("Sam, no rights", it.sam)
    unit = min(it.at.units[1])
    it.at.let_write("Sam", 1, unit)
    say(f"\nAlex made Sam the admin of the unit '{it.at.units[1][unit]}' (level 1, number {unit}); Sam is no System Admin.")
    Tracker.seen = []
    asks("Sam, unit admin", it.sam)
    say("\n== The unit admin chooses a connection")
    it.gql(it.sam, CHOICES, cut=1500)
    it.gql(it.sam, "{ connectionChoices { options { key } } }", what="asking a choice for its options: ")
    it.gql(it.sam, "{ connectionChoices { signIn { method } usedBy { leafUnits } } }", what="asking a choice for sign-in and usage: ")
    it.send(it.sam, CONNECTIONS, cut=2000)
    it.screen(goto(f"/levels/1/units/{unit}/settings"), ["everything", {"what": "the settings of the unit, as Sam"}],
              ["openConnectionChoice"], ["everything", {"what": "the same with the choice of connections open"}], person=it.sam)
    it.screen(goto(f"/levels/1/units/{unit}/settings"), ["offeredConnections"], person=it.sam)
    say("\n== The unit admin takes another connection for the unit and enters a query for it, and the settings are read again after a reload")
    Tracker.holds_an_item = True
    without_demo_settings(it, unit)
    it.screen(goto(f"/levels/1/units/{unit}/settings"), ["chooseConnection", {"name": "Stand-in Jira"}],
              ["query", {"label": "JQL Query", "value": "project = STAND"}], ["wait", {"seconds": 8}],
              ["look", {"what": "the settings of the unit after the choice and the query", "whole": True}],
              ["reload"], ["wait", {"seconds": 3}],
              ["look", {"what": "the settings of the unit after a reload", "whole": True}], person=it.sam)
    say(f"  the numbers of the connections: {dict((number, it.one(number)['name']) for number in it.numbers())}")
    say("  over REST, the settings of that unit as they are stored now:")
    it.send(it.sam, f"/api/latest/levels/1/units/{unit}/settings", cut=2500)
    say(f"\n== Alex, System Admin, asks for {MISSING}, which no connection has")
    for query, variables in tries(MISSING):
        if variables and MISSING in (variables.get("id"), variables.get("connectionId"), variables.get("connection", {}).get("id")):
            it.gql(it.alex, query, variables, cut=400)


def topic_create_forms(app):
    it = Instance(app)
    for template, method in list(it.offered()):
        tracker = template["workTrackingSystem"]
        values = {option["key"]: option["value"] for option in it.options_for(template, method)}
        of_method = {option["key"]: option.get("displayName") or option["key"] for option in method.get("options") or []}
        filled = [[label, values[key]] for key, label in of_method.items() if values[key]]
        filled += [[option["key"], values[option["key"]]] for option in template.get("options") or []
                   if option["key"] not in of_method and not option.get("isOptional") and values[option["key"]]]
        methods = template.get("availableAuthenticationMethods") or []
        other_than_first = methods and method["key"] != methods[0]["key"]
        say(f"\n== {tracker}: added through the app's form, signing in with {method['key']}; "
            f"address fields hold {STAND_IN}, secrets are made up")
        Tracker.seen = []
        it.screen(["createThroughForm", {"type": template["name"].removeprefix("New ").removesuffix(" Connection"),
                                         "method": method["displayName"] if other_than_first else None,
                                         "values": filled, "name": f"Form {tracker}"}])
        say(f"    the stand-in was asked: {Tracker.seen[:6]}")


def topic_create_check_edit(app):
    it = Instance(app)
    it.gql(it.alex, TRACKERS, cut=5000)
    for template, method in list(it.offered()):
        tracker = template["workTrackingSystem"]
        name = template["workTrackingSystem"].upper()
        kind = {"AZUREDEVOPS": "AZURE_DEV_OPS", "SERVICENOW": "SERVICE_NOW"}.get(name, name)
        say(f"\n== {tracker}: check, create over GraphQL, edit the name, read again")
        fields = {"signInMethod": method["key"], "options": it.options_for(template, method)}
        Tracker.seen = []
        it.gql(it.alex, CHECK, {"connection": {"tracker": kind, **fields}})
        say(f"    the stand-in was asked: {Tracker.seen[:6]}")
        created = it.gql(it.alex, CREATE, {"connection": {"tracker": kind, "name": f"New {tracker}", **fields}})
        connection = ((created["data"] or {}).get("createConnection") or {}).get("connection")
        if connection:
            it.gql(it.alex, EDIT, {"id": connection["id"], "edit": {"name": f"Renamed {tracker}", "version": connection["version"], **fields}})
            it.gql(it.alex, ONE, {"id": connection["id"]}, what="read again: ", cut=700)
    say("\n== In the app: the list, the new-connection page, an edit saved and read again after a reload")
    it.screen(goto(LIST), ["rows"], goto(f"{LIST}/new"), look("the new-connection page"), goto(LIST),
              ["edit", {"name": "Renamed Jira"}], ["name", {"value": "Renamed in the form"}], ["save"], ["reload"], ["rows"])
    number = it.make("Jira", "For failures")
    say("\n== A check the tracker refuses: over GraphQL, then on the form, then the stored rows")
    body = it.body_for("Jira", "For failures")
    fields = {"signInMethod": body["authenticationMethodKey"], "options": body["options"]}
    for status in (401, 403):
        Tracker.refuse = status
        it.gql(it.alex, CHECK, {"connection": {"tracker": "JIRA", "id": number, **fields}}, what=f"stand-in answers {status}: ")
    it.gql(it.alex, CREATE, {"connection": {"tracker": "JIRA", "name": "Created over GraphQL without a check", **fields}}, what="stand-in answers 403: ")
    it.send(it.alex, CONNECTIONS, "POST", {**body, "name": "Created over REST without a check"})
    nobody = it.body_for("Jira", "x", address="http://127.0.0.1:1")
    Tracker.refuse = None
    it.gql(it.alex, CHECK, {"connection": {"tracker": "JIRA", "signInMethod": fields["signInMethod"], "options": nobody["options"]}},
           what="an address where nothing listens: ")
    before = it.numbers()
    Tracker.refuse = 401
    it.screen(goto(form(number)), ["name", {"value": "Renamed while the tracker refuses"}], ["save"], look("after Save while the stand-in answers 401"))
    Tracker.refuse = None
    say(f"  connections after that: numbers {it.numbers()} (before {before}), name of {number}: {it.one(number)['name']!r}")
    say("\n== The address of a saved connection changes")
    moved = it.body_for("Jira", "For failures", address=f"http://localhost:{STAND_IN_PORT}")
    without = [dict(option, value="") if option["isSecret"] else option for option in moved["options"]]
    it.gql(it.alex, EDIT, {"id": number, "edit": {"name": "For failures", "signInMethod": fields["signInMethod"], "options": without,
                                                  "version": it.one(number)["version"]}}, what="new address, secret left empty: ")
    it.screen(goto(form(number)), ["option", {"label": "Jira URL", "value": f"http://localhost:{STAND_IN_PORT}"}], look("the address was changed, nothing else"))
    say("\n== An additional field the tracker does not know")
    it.gql(it.alex, FIELDS, {"connectionId": number, "edit": {"version": it.one(number)["version"], "startUpdates": False,
                                                              "fields": [{"displayName": "Unheard of", "reference": "customfield_nobody_knows"}]}})
    it.gql(it.alex, ONE, {"id": number}, what="read again: ", cut=900)
    say("\n== A tracker that answers slowly, inside the connection's own time limit")
    say(f"  options of the connection: {[(o['key'], o['value']) for o in it.one(number)['options']]}")
    Tracker.delay = 35
    for what, query, variables in (("check", CHECK, {"connection": {"tracker": "JIRA", "id": number, **fields}}),
                                   ("board list", BOARDS, {"id": number}), ("health test", TEST, {"id": number})):
        answer = it.gql(it.alex, query, variables, what=f"the stand-in waits 35 s before each answer, {what}: ", timeout=300)
        say(f"    the stand-in was asked: {Tracker.seen[-4:]}")
        say(f"    took {answer['seconds']:.1f} s")
    Tracker.delay = 0


def topic_two_editors(app):
    it = Instance(app)
    number = it.make("Jira", "Edited by two")
    body = it.body_for("Jira", "x")
    fields = {"signInMethod": body["authenticationMethodKey"], "options": body["options"]}

    def twice(premium):
        version = it.one(number)["version"]
        say(f"\n== {premium}: two people read version {version}; the first saves, then the second saves from the same version")
        for label, query, first, second in (
                ("connection", EDIT, {"id": number, "edit": {"name": f"First, {premium}", "version": version, **fields}},
                 {"id": number, "edit": {"name": f"Second, {premium}", "version": version, **fields}}),):
            it.gql(it.alex, query, first, what="first person: ")
            it.gql(it.alex, query, second, what="second person: ")
        version = it.one(number)["version"]
        def extra(who): return {"connectionId": number, "edit": {"version": version, "startUpdates": False,
                                                                 "fields": [{"displayName": who, "reference": "customfield_10001"}]}}
        it.gql(it.alex, FIELDS, extra("Field of the first"), what="first person: ")
        it.gql(it.alex, FIELDS, extra("Field of the second"), what="second person: ")
        version = it.one(number)["version"]
        fields_now = [field for field in it.one(number)["additionalFields"] if not field["isPredefined"]]
        def mapping(source): return {"connectionId": number, "level": 1, "edit": {"version": version, "mappings": [
            {"valueSource": source, "targetValueType": "FORMATTED_TEXT", "additionalFieldId": fields_now[0]["id"] if fields_now else None}]}}
        it.gql(it.alex, MAPPINGS, mapping("WORK_ITEM_AGE_CYCLE_TIME"), what="first person: ")
        it.gql(it.alex, MAPPINGS, mapping("FORECAST_PERCENTILE85"), what="second person: ")
        it.gql(it.alex, ONE, {"id": number}, what="what is stored now: ", cut=1500)

    twice("with Premium")
    say("\n== With Premium: removing a field that a write-back mapping uses")
    it.gql(it.alex, FIELDS, {"connectionId": number, "edit": {"version": it.one(number)["version"], "fields": [], "startUpdates": False}})
    it.gql(it.alex, ONE, {"id": number}, what="what is stored now: ", cut=1500)
    it.without_premium()
    twice("without Premium")
    it.gql(it.alex, FIELDS, {"connectionId": number, "edit": {"version": it.one(number)["version"], "startUpdates": False, "fields": [
        {"displayName": "One", "reference": "customfield_10001"}, {"displayName": "Two", "reference": "labels"}]}}, what="two fields without Premium: ")
    it.screen(goto(form(number)), look("edit form without Premium"))


def topic_in_use(app):
    it = Instance(app)
    free = it.make("Jira", "Used by nobody")
    listed = json.loads(it.send(it.alex, CONNECTIONS, show=False)["body"])
    used = [(c["id"], c["name"], it.one(c["id"])["usedBy"]) for c in listed if c["id"] != free]
    number, name, usage = next(one for one in used if sum(one[2].values()))
    say(f"\n'{name}' (number {number}) is used by the demo data's units: {usage}")
    it.gql(it.alex, DELETE, {"id": number})
    it.send(it.alex, f"{CONNECTIONS}/{number}", "DELETE")
    it.screen(goto(LIST), ["rows"], ["delete", {"name": name}], look("after pressing delete on the connection in use"),
              ["confirmDeletion"], look("after confirming"), ["reload"], ["rows"])
    say(f"  connection numbers now: {it.numbers()}, usage of {number}: {it.one(number)['usedBy']}")
    say("\n== The connection that no unit uses")
    it.screen(goto(LIST), ["delete", {"name": "Used by nobody"}], look("after pressing delete"), ["confirmDeletion"], ["reload"], ["rows"])
    say(f"  connection numbers now: {it.numbers()} (the unused one was {free})")


def topic_boards(app):
    it = Instance(app)
    number = it.make("Jira", "Stand-in Jira")
    Tracker.holds_an_item = True
    say("The stand-in answers every search with one item, of type Bug in status In Progress.")
    for refuse in (None, 403):
        Tracker.refuse, Tracker.seen = refuse, []
        say(f"\n== The stand-in {'refuses every request with status 403' if refuse else 'has two boards, Alpha and Bravo'}")
        it.gql(it.alex, BOARDS, {"id": number})
        it.send(it.alex, f"/api/latest/wizards/{number}/boards")
        it.gql(it.alex, BOARD, {"id": number, "board": "1"})
        it.send(it.alex, f"/api/latest/wizards/{number}/boards/1")
        say(f"  the stand-in was asked: {Tracker.seen}")
        unit = min(it.at.units[1])
        without_demo_settings(it, unit)
        it.screen(goto(f"/levels/1/units/{unit}/settings"), ["chooseConnection", {"name": "Stand-in Jira"}],
                  ["openBoards", {"tracker": "Jira"}], ["wait", {"seconds": 3}], look("the board picker"),
                  *([] if refuse else board_taken_over()))
        if not refuse:
            say("  over REST, the settings of that unit as they are stored now:")
            it.send(it.alex, f"/api/latest/levels/1/units/{unit}/settings", cut=2500)
    Tracker.refuse = None
    say("\n== A connection whose tracker has no boards (CSV)")
    csv = it.make("Csv", "CSV without boards")
    it.gql(it.alex, BOARDS, {"id": csv})
    it.send(it.alex, f"/api/latest/wizards/{csv}/boards")


def topic_sign_in_and_health(app):
    it = Instance(app)
    number = it.make("Jira", "Stand-in Jira")
    template = next(t for t, _ in it.offered() if t["workTrackingSystem"] == "Jira")
    method = next(m for m in template["availableAuthenticationMethods"] if "oauth" in m["key"].lower())
    signs_in = it.make("Jira", "Signs in at the tracker", method_key=method["key"])
    say(f"\n== Starting and ending a sign-in ({method['key']})")
    it.send(it.alex, f"/api/oauth/{method['key']}/connect", "POST", {"connectionId": signs_in}, cut=1200)
    it.gql(it.alex, SIGN_IN, {"id": signs_in}, cut=1200)
    it.send(it.alex, f"/api/oauth/{method['key']}/disconnect", "POST", {"connectionId": signs_in})
    it.gql(it.alex, SIGN_OUT, {"id": signs_in})
    it.gql(it.alex, ONE, {"id": signs_in}, what="read after signing out: ")
    say("\n== Health and test")
    it.send(it.alex, "/api/latest/connectionhealth", cut=2000)
    it.gql(it.alex, HEALTH, cut=2000)
    for refuse in (None, 401):
        Tracker.refuse = refuse
        say(f"  the stand-in {'answers 401' if refuse else 'answers normally'}")
        it.send(it.alex, f"/api/latest/connectionhealth/{number}/test", "POST")
        it.gql(it.alex, TEST, {"id": number})
    Tracker.refuse = None
    it.screen(goto(LIST), ["rows"], look("the list of connections"), goto(form(signs_in)), look("edit form of the one that signs in"))


def topic_load_failures(app):
    it = Instance(app)
    number = it.make("Jira", "Stand-in Jira")
    pages = (("the list", LIST, ["Connections"]), ("the edit form", form(number), ["query Connection(", "Trackers"]),
             ("the new-connection page", f"{LIST}/new", ["Trackers"]))
    for what, path, words in pages:
        for word in words:
            say(f"\n== {what}: every request that mentions '{word}' is answered with status 500")
            it.screen(["disturb", {"word": word, "how": "fail"}], goto(path), ["wait", {"seconds": 8}], look(f"{what}, read refused"),
                      ["mend"], ["retry"], look(f"{what}, after Retry with the requests let through"))
        say(f"\n== {what}: the answers to '{words[0]}' are held back 8 seconds")
        it.screen(["disturb", {"word": words[0], "how": "hold", "seconds": 8}], ["gotoNow", {"path": path}],
                  look(f"{what}, while held back"), ["wait", {"seconds": 25}], look(f"{what}, later"))
    say(f"\n== A connection number that does not exist: {MISSING}")
    it.screen(goto(form(MISSING)), ["wait", {"seconds": 3}], look("edit form of the missing number"))


def topic_rest(app):
    it = Instance(app)
    say("\n== A CSV connection is created over REST")
    number = it.make("Csv", "CSV over REST")
    jira = it.make("Jira", "Stand-in Jira")
    say("\n== The addresses")
    base = f"{CONNECTIONS}/{number}"
    for path in (f"{CONNECTIONS}/supported", CONNECTIONS, f"{CONNECTIONS}/summary", f"{base}/additional-fields",
                 f"{base}/write-back-mappings", f"/api/latest/wizards/{jira}/boards", f"/api/latest/wizards/{jira}/boards/1",
                 "/api/latest/connectionhealth"):
        it.send(it.alex, path)
    body = it.body_for("Csv", "CSV edited over REST")
    it.send(it.alex, base, "PUT", {**body, "id": number})
    it.send(it.alex, f"{CONNECTIONS}/validate", "POST", body)
    def version():
        return json.loads(it.send(it.alex, f"{base}/additional-fields", show=False)["body"])["concurrencyToken"]

    it.send(it.alex, f"{base}/additional-fields", "PUT", {"fields": [], "concurrencyToken": version(), "startUpdates": False})
    it.send(it.alex, f"{base}/write-back-mappings/1", "PUT", {"mappings": [], "concurrencyToken": version()})
    it.send(it.alex, f"/api/latest/connectionhealth/{jira}/test", "POST")
    for path in (f"{CONNECTIONS}/{MISSING}", f"{CONNECTIONS}/{MISSING}/additional-fields", f"/api/latest/wizards/{MISSING}/boards"):
        it.send(it.alex, path)
    it.send(it.sam, CONNECTIONS, what="as Sam: ")
    it.send(it.sam, base, "DELETE", what="as Sam: ")
    it.send(it.alex, base, "DELETE")
    say("\n== The published API description (/swagger/v1/swagger.json): every address about connections, and its deprecated mark")
    described = json.loads(it.send(it.alex, "/swagger/v1/swagger.json", show=False)["body"])
    for path, operations in sorted(described["paths"].items()):
        if any(word in path.lower() for word in ("worktrackingsystemconnections", "wizards", "connectionhealth", "oauth")):
            for method, operation in operations.items():
                say(f"  {method.upper():6} {path}: deprecated={operation.get('deprecated', False)}")


TOPICS = {name[len("topic_"):].replace("_", "-"): topic for name, topic in list(globals().items()) if name.startswith("topic_")}
run_topic(TOPICS, TOPIC, __doc__)
