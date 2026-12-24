"""Reads the reports of units over GraphQL from a real, throwaway Lighthouse and prints what a caller gets back.

Usage: graphql-reports-show <topic>
  list              the reports of units on three levels, two pairs of units with the same number on different levels
                    and a unit without reports: the REST answer, the GraphQL answer and the tab in a real browser
  refusals          a unit the caller may not read beside a number no unit has, whole answers compared; then somebody
                    who may read everything asks for every number on every level
  right-removed     a right is taken away while the page is open: before, the next load, and the page opened again
  slow-and-failing  the Reports tab while its answer is held back, when the request fails, and when the server answers
                    200 with an error in it; the pages from before this change, then the current ones
  sign-in           no sign-in and wrong keys, REST and GraphQL beside each other; GET, addresses next to it, other
                    content types, and a browser's address bar
  keys              a full key, keys with limited access whose owner may do more, and a deleted key, for every unit,
                    REST and GraphQL beside each other
  no-licence        sign-in on and no licence stored
  server-failure    the server's own database breaks while it runs; then queries with mistakes in them

It builds the checked-out version, runs it the way a release runs, on its own port with its own database, and removes
everything at the end. It prints what was sent and what came back, and judges nothing.
"""
import base64
import hashlib
import json
import os
import re
import secrets
import shutil
import signal
import sqlite3
import subprocess
import sys
import tempfile
import time
import urllib.error
import urllib.parse
import urllib.request
import uuid

REPO = sys.argv[1]
TOPIC = sys.argv[2] if len(sys.argv) > 2 else ""
PORT = 5294
URL = f"http://localhost:{PORT}"
SERVER = f"{REPO}/Lighthouse.Backend/Lighthouse.Backend"
APP = f"{SERVER}/bin/Debug/net11.0/linux-x64"
FRONTEND = f"{REPO}/Lighthouse.Frontend"
LICENCE = f"{REPO}/Lighthouse.EndToEndTests/tests/fixtures/valid_premium_license.json"
# Alex may do everything. Sam may read only the units a topic gives Sam.
PEOPLE = {"Alex": "person-alex", "Sam": "person-sam"}
THREE_LEVELS_DEMO = 16
MISSING = 987654
QUERY = """query UnitReports($level: Int!, $number: Int!) {
  unit(level: $level, number: $number) {
    reports { creationBlockedByCap communityCap reports { id name templateKey createdOn thenRebuildable } }
  }
}"""


def say(text=""):
    print(text, flush=True)


def now():
    return time.strftime("%Y-%m-%d %H:%M:%S", time.gmtime())


class Lighthouse:
    def __init__(self):
        self.folder = tempfile.mkdtemp(prefix="graphql-reports-show.")
        self.database = f"{self.folder}/lighthouse.db"
        self.process = None
        # The server reads its settings, pages and demo data from the folder it runs in, and writes its logs there.
        self.run = f"{self.folder}/run"
        os.mkdir(self.run)
        shutil.copy(f"{SERVER}/appsettings.json", self.run)
        shutil.copytree(f"{SERVER}/Factories/DemoData", f"{self.run}/Factories/DemoData")
        self.use_pages(f"{SERVER}/wwwroot")

    def use_pages(self, pages):
        shutil.rmtree(f"{self.run}/wwwroot", ignore_errors=True)
        shutil.copytree(pages, f"{self.run}/wwwroot")

    def start(self, sign_in):
        env = dict(os.environ, ASPNETCORE_ENVIRONMENT="Production", Database__Provider="sqlite",
                   Database__ConnectionString=f"Data Source={self.database}",
                   Kestrel__Endpoints__Http__Url=URL, Encryption__KeyStorePath=f"{self.folder}/keys")
        if sign_in:
            env.update(Authentication__Enabled="true", Authentication__Authority="https://idp.example.test",
                       Authentication__ClientId="lighthouse", Authentication__ClientSecret=secrets.token_hex(8),
                       Authentication__AllowedOrigins__0=URL, Authorization__Enabled="true",
                       Authorization__EmergencySystemAdminSubjects__0=PEOPLE["Alex"])
        with open(f"{self.folder}/app.log", "a") as log:
            self.process = subprocess.Popen([f"{APP}/Lighthouse"], cwd=self.run, env=env, stdout=log, stderr=log)
        for _ in range(120):
            if self.process.poll() is not None:
                break
            try:
                urllib.request.urlopen(f"{URL}/api/latest/auth/mode", timeout=2).read()
                return
            except urllib.error.HTTPError:
                return
            except OSError:
                time.sleep(0.5)
        say("Lighthouse did not start. End of its output:")
        with open(f"{self.folder}/app.log") as log:
            say(log.read()[-6000:])
        raise SystemExit(1)

    def stop(self):
        if self.process and self.process.poll() is None:
            self.process.terminate()
            try:
                self.process.wait(20)
            except subprocess.TimeoutExpired:
                self.process.kill()
                self.process.wait()

    def remove(self):
        self.stop()
        shutil.rmtree(self.folder, ignore_errors=True)

    def sql(self, statement, values=()):
        db = sqlite3.connect(self.database, timeout=20)
        try:
            rows = db.execute(statement, values).fetchall()
            db.commit()
            return rows
        finally:
            db.close()

    def store(self, table, row):
        """Adds a row, with an empty value for each required column it does not name."""
        for _, name, kind, required, default, primary in self.sql(f'PRAGMA table_info("{table}")'):
            if required and not primary and default is None and name not in row:
                row[name] = now() if name.endswith("At") else 0 if kind.upper() == "INTEGER" else ""
        names = ",".join(f'"{name}"' for name in row)
        self.sql(f'INSERT INTO "{table}" ({names}) VALUES ({",".join("?" * len(row))})', list(row.values()))

    def copy_unit(self, level, number, new_number, name):
        columns = [column[1] for column in self.sql('PRAGMA table_info("Units")')]
        stored = self.sql('SELECT * FROM "Units" WHERE "LevelId"=? AND "Id"=?', (level, number))[0]
        self.store("Units", {**dict(zip(columns, stored)), "Id": new_number, "Name": name})

    def log(self):
        folder = f"{self.run}/logs"
        text = ""
        for name in sorted(os.listdir(folder)):
            with open(f"{folder}/{name}", errors="replace") as part:
                text += part.read()
        return text


def a_first_key(person):
    """A key and its row as an earlier version stored them: the one way to have a key before anybody can sign in."""
    text = base64.urlsafe_b64encode(secrets.token_bytes(32)).rstrip(b"=").decode()
    salt = secrets.token_bytes(16)
    slow = hashlib.pbkdf2_hmac("sha256", text.encode(), salt, 100_000, 32)
    return text, {"Name": "first key", "OwnerSubject": PEOPLE[person], "CreatedByUser": person, "CreatedAt": now(),
                  "Salt": base64.b64encode(salt).decode(), "KeyHash": base64.b64encode(slow).decode(),
                  "ConcurrencyToken": str(uuid.uuid4()).upper()}


def ask(key, path, method="GET", body=None, headers=None):
    """Sends one request. A body that is not bytes is sent as JSON."""
    data = body if body is None or isinstance(body, bytes) else json.dumps(body).encode()
    request = urllib.request.Request(URL + path, method=method, data=data,
                                     headers={"Content-Type": "application/json", **(headers or {})})
    if key is not None:
        request.add_header("X-Api-Key", key)
    try:
        answer = urllib.request.urlopen(request, timeout=60)
    except urllib.error.HTTPError as refused:
        answer = refused
    return {"status": answer.status, "headers": {name.lower(): value for name, value in answer.getheaders()},
            "body": answer.read().decode(errors="replace")}


def must(answer, what):
    if answer["status"] not in (200, 201, 204):
        raise SystemExit(f"preparing the instance failed, {what}: {answer['status']} {answer['body'][:400]}")
    return json.loads(answer["body"]) if answer["body"] else None


def rest_path(level, number):
    return f"/api/latest/levels/{level}/units/{number}/reports"


def rest(key, level, number):
    return ask(key, rest_path(level, number))


def graphql(key, level, number):
    return ask(key, "/api/graphql", "POST",
               {"query": QUERY, "operationName": "UnitReports", "variables": {"level": level, "number": number}})


def show(what, answer, indent="    "):
    say(f"{indent}{what}: status {answer['status']}, body {answer['body'] if answer['body'] else '(empty)'}")


def show_differences(first, second):
    """What differs between two whole answers, the Date header included."""
    names = sorted(set(first["headers"]) | set(second["headers"]))
    differing = [f"{name}: {first['headers'].get(name)!r} / {second['headers'].get(name)!r}"
                 for name in names if first["headers"].get(name) != second["headers"].get(name)]
    say(f"    difference in status: {'none' if first['status'] == second['status'] else 'YES'}; "
        f"in body: {'none, the same text' if first['body'] == second['body'] else 'YES'}; "
        f"in headers: {'none' if not differing else '; '.join(differing)}")


class Prepared:
    """The instance every topic uses: the product's own three-level demo data, with reports created over its REST API."""

    def __init__(self, app):
        self.app = app
        app.start(sign_in=False)
        self.import_licence()
        must(ask(None, f"/api/latest/demo/scenarios/{THREE_LEVELS_DEMO}/load", "POST"), "loading the demo data")
        app.stop()
        self.add_units_with_a_shared_number()
        app.start(sign_in=False)
        self.units = {level: {unit["id"]: unit["name"] for unit in
                              must(ask(None, f"/api/latest/levels/{level}/units"), "reading the units")}
                      for level in (1, 2, 3)}
        self.without_reports = (2, max(self.units[2]))
        self.create_reports()
        app.stop()
        firsts = {}
        for person, subject in PEOPLE.items():
            app.store("UserProfiles", {"Subject": subject, "SubjectClaimType": "sub", "DisplayName": person})
            firsts[person], row = a_first_key(person)
            app.store("ApiKeys", row)
        self.sam_id = app.sql('SELECT "Id" FROM "UserProfiles" WHERE "DisplayName"=?', ("Sam",))[0][0]
        app.start(sign_in=True)
        self.keys = {person: self.create_key(first, f"{person}'s key") for person, first in firsts.items()}

    @staticmethod
    def import_licence():
        edge = uuid.uuid4().hex
        with open(LICENCE) as licence:
            content = (f'--{edge}\r\nContent-Disposition: form-data; name="file"; filename="license.json"\r\n'
                       f"Content-Type: application/json\r\n\r\n{licence.read()}\r\n--{edge}--\r\n").encode()
        imported = ask(None, "/api/latest/license/import", "POST", content,
                       {"Content-Type": f"multipart/form-data; boundary={edge}"})
        if '"isValid":true' not in imported["body"]:
            raise SystemExit("the licence import was refused")

    def add_units_with_a_shared_number(self):
        # Installations from before all levels shared one row of numbers hold such pairs; a new one cannot make them.
        stored = self.app.sql('SELECT "LevelId", "Id" FROM "Units" ORDER BY "LevelId", "Id"')
        on = {level: [number for held, number in stored if held == level] for level in (1, 2, 3)}
        self.shared = [(2, on[1][0]), (3, on[1][1])]
        for level, number in self.shared:
            self.app.copy_unit(level, on[level][0], number, f"Level {level}, same number as a unit on level 1")

    def create_reports(self):
        names = ['Quarter & <b>review</b> "one"', "Größe und Fluß 数", "Before the move", "After the move"]
        today = time.time()
        then_end = time.strftime("%Y-%m-%d", time.localtime(today - 30 * 86400))
        for level, number in self.every_unit():
            if (level, number) == self.without_reports:
                continue
            templates = must(ask(None, rest_path(level, number) + "/templates"), "reading the report types")
            offered = next(t for t in templates["templates"] if t["templateKey"] == "then-and-now")
            for name in names[:2 + (level + number) % 3]:
                must(ask(None, rest_path(level, number), "POST", {
                    "templateKey": "then-and-now", "name": f"L{level} no. {number}: {name}",
                    "shownMetricKeys": [offered["metrics"][0]["key"]],
                    "thenAndNow": {"thenEndDate": then_end, "thenLengthDays": 14}}), "creating a report")
        times = ["23:30:00", "00:15:00", "12:00:00"]
        for (report,) in self.app.sql('SELECT "Id" FROM "Reports"'):
            day = time.strftime("%Y-%m-%d", time.gmtime(today - (report * 11 % 300) * 86400))
            self.app.sql('UPDATE "Reports" SET "CreatedAt"=? WHERE "Id"=?', (f"{day} {times[report % 3]}", report))
        newest = self.app.sql('SELECT max("Id") FROM "Reports"')[0][0]
        self.app.sql('UPDATE "Reports" SET "TemplateKey"=? WHERE "Id"=?', ("of-a-newer-version", newest))

    @staticmethod
    def create_key(with_key, name, scope=None):
        return must(ask(with_key, "/api/latest/apikeys", "POST", {"name": name, "description": "", "scope": scope}),
                    "creating a key")["plainTextKey"]

    def member_path(self, level, number):
        kind = "teams" if level == 1 else "portfolios"
        return f"/api/latest/authorization/{kind}/{number}/members/{self.sam_id}"

    def let_sam_read(self, level, number):
        must(ask(self.keys["Alex"], self.member_path(level, number), "PUT", {"role": "Viewer"}), "giving Sam a right")

    def every_unit(self):
        return [(level, number) for level, held in self.units.items() for number in held]

    def describe(self):
        say("The instance: the product's own demo data for three levels, plus two units that share their number with a unit "
            "on level 1, plus reports. The reports were created over the REST API and then moved to different days, some to "
            "just before or after midnight UTC; the newest one was given a type this version does not know.")
        for level, held in self.units.items():
            for number, name in held.items():
                say(f"  level {level}, number {number}: {name}")


def in_a_browser(key, scenario, **details):
    seen = subprocess.run(["node", f"{REPO}/Scripts/examine/graphql-reports-screen.mjs", REPO, URL, scenario], text=True,
                          capture_output=True, env=dict(os.environ, EXAMINE_KEY=key or "", EXAMINE_DETAILS=json.dumps(details)))
    say(seen.stdout.rstrip())
    if seen.returncode:
        say(f"the browser stopped: {seen.stderr[-1500:]}")


def topic_list(app):
    at = Prepared(app)
    at.describe()
    say(f"\nThe GraphQL request, sent by Alex, who may read everything, to POST /api/graphql:\n{QUERY}")
    for level, number in at.every_unit():
        say(f"\nLevel {level}, number {number} ({at.units[level][number]}):")
        by_rest, by_graphql = rest(at.keys["Alex"], level, number), graphql(at.keys["Alex"], level, number)
        show(f"REST    GET {rest_path(level, number)}", by_rest)
        show(f"GraphQL level {level}, number {number}", by_graphql)
        say("    both, one report per line (id | name | type | created):")
        rows = {"REST": json.loads(by_rest["body"])["reports"],
                "GraphQL": json.loads(by_graphql["body"])["data"]["unit"]["reports"]["reports"]}
        for source, reports in rows.items():
            say(f"      {source}, {len(reports)} reports")
            for report in reports:
                say(f"        {report['id']} | {report['name']} | {report['templateKey']} | {report['createdOn']}")
    say("\nThe Reports tab of the same units in a real browser. Alex may change reports, so Alex sees more than a reader:")
    in_a_browser(at.keys["Alex"], "tabs", units=at.every_unit())
    for_sam = [(1, min(at.units[1])), at.shared[0], at.without_reports]
    for unit in for_sam:
        at.let_sam_read(*unit)
    say("\nThe same tab for Sam, who may only read:")
    in_a_browser(at.keys["Sam"], "tabs", units=for_sam)


def topic_refusals(app):
    at = Prepared(app)
    at.describe()
    allowed = [(1, min(at.units[1])), at.shared[1]]
    for unit in allowed:
        at.let_sam_read(*unit)
    sam, alex = at.keys["Sam"], at.keys["Alex"]
    say(f"\nSam may read only: {', '.join(f'level {level} number {number}' for level, number in allowed)}.")
    everyone = ask(alex, "/api/latest/authorization/everyone-signed-in")["body"]
    say(f"The setting that everyone signed in can view everything: {everyone}")
    say("\n== 1. Without the right: a unit that is stored, beside a number no unit has")
    for level in (1, 2, 3):
        stored = next(number for number in at.units[level] if (level, number) not in allowed)
        answers = []
        for what, number in (("a stored unit", stored), ("a number no unit has", MISSING)):
            answers.append(graphql(sam, level, number))
            say(f"  Sam asks for level {level}, number {number} ({what})")
            show("GraphQL", answers[-1])
            say(f"      headers {answers[-1]['headers']}")
            show("REST   ", rest(sam, level, number))
        say("  the two GraphQL answers compared:")
        show_differences(*answers)
    say("\n== 2. Levels that do not exist, only the number asked back, and several units in one request")
    for level in (0, 4, 9):
        show(f"Sam, level {level}, number 1", graphql(sam, level, 1))
        show(f"Alex, level {level}, number 1", graphql(alex, level, 1))
    for number in (max(at.units[1]), MISSING):
        only_key = {"query": f"{{ unit(level: 1, number: {number}) {{ level number }} }}"}
        show(f"Sam sends {only_key['query']}", ask(sam, "/api/graphql", "POST", only_key))
    several = " ".join(f"a{number}: unit(level: 1, number: {number}) {{ number }}" for number in (*at.units[1], MISSING))
    show(f"Sam sends {{ {several} }}", ask(sam, "/api/graphql", "POST", {"query": f"{{ {several} }}"}))
    say("\n== 3. With the right: Alex, who may read everything, asks for every number on every level")
    for number in sorted({number for _, number in at.every_unit()}) + [MISSING]:
        held = [level for level in (1, 2, 3) if number in at.units[level]]
        say(f"  number {number}; units with this number are stored on levels: {held or 'none'}")
        for level in (1, 2, 3):
            show(f"level {level}, REST status {rest(alex, level, number)['status']}, GraphQL", graphql(alex, level, number))


def topic_right_removed(app):
    at = Prepared(app)
    middle = next(number for number in at.units[2] if (2, number) not in (*at.shared, at.without_reports))
    for level, number in ((1, min(at.units[1])), (2, middle), at.shared[1]):
        at.let_sam_read(level, number)
        say(f"\n== Level {level}, number {number} ({at.units[level][number]}): Sam may read it")
        in_a_browser(at.keys["Sam"], "right-removed", level=level, number=number,
                     remove=at.member_path(level, number), adminKey=at.keys["Alex"])


def link_packages(frontend):
    """Gives a copy its own packages folder with links in it, so a build writes beside them and not into the checkout."""
    os.mkdir(f"{frontend}/node_modules")
    for name in os.listdir(f"{FRONTEND}/node_modules"):
        if name == ".bin" or not name.startswith("."):
            os.symlink(f"{FRONTEND}/node_modules/{name}", f"{frontend}/node_modules/{name}")


def pages_before_this_change(folder):
    """Builds the pages of the commit before the one that added the GraphQL schema, in a folder of its own."""
    def git(*words):
        return subprocess.run(["git", "-C", REPO, *words], capture_output=True, text=True, check=True).stdout.strip()

    added = git("log", "--diff-filter=A", "--format=%H", "--", "Lighthouse.Frontend/schema.graphql").splitlines()[-1]
    before = git("rev-parse", f"{added}^")
    source = f"{folder}/before"
    os.mkdir(source)
    with subprocess.Popen(["git", "-C", REPO, "archive", before, "Lighthouse.Frontend", "docs"], stdout=subprocess.PIPE) as exported:
        subprocess.run(["tar", "-x", "-C", source], stdin=exported.stdout, check=True)
    frontend = f"{source}/Lighthouse.Frontend"
    link_packages(frontend)
    built = subprocess.run(["node", "node_modules/vite/bin/vite.js", "build", "--outDir", f"{source}/pages"], cwd=frontend,
                           capture_output=True, text=True)
    if built.returncode:
        raise SystemExit(f"building the earlier pages failed: {built.stdout[-800:]} {built.stderr[-800:]}")
    return before, f"{source}/pages"


def topic_slow_and_failing(app):
    before, earlier = pages_before_this_change(app.folder)
    at = Prepared(app)
    level, number = 2, next(number for number in at.units[2] if (2, number) != at.without_reports)
    say(f"Level {level}, number {number}, opened by Alex. Both versions of the pages talk to the same server. Each asks for "
        "the list its own way, and only that request is held back or made to fail.")
    current = f"{app.folder}/current"
    shutil.copytree(f"{app.run}/wwwroot", current)
    for what, pages in ((f"The pages before this change (commit {before[:9]})", earlier), ("The pages now", current)):
        app.stop()
        app.use_pages(pages)
        app.start(sign_in=True)
        say(f"\n######## {what}")
        in_a_browser(at.keys["Alex"], "slow-and-failing", level=level, number=number)


def topic_sign_in(app):
    at = Prepared(app)
    level, number = 1, min(at.units[1])
    good = at.keys["Alex"]
    kind, key_id, secret = good.split("_", 2)
    callers = {"no key and no session": None, "an empty key": "", "a made-up key": "not-a-key",
               "an unknown key in the right form": f"{kind}_{secrets.token_hex(8)}_{secret}",
               "a real key with its last character changed": good[:-1] + ("A" if good[-1] != "A" else "E"),
               "for comparison, Alex's valid key": good}
    say(f"Everyone asks for the reports of level {level}, number {number}, which has some.")
    for what, key in callers.items():
        say(f"\n  {what}:")
        for address, answer in (("REST   ", rest(key, level, number)), ("GraphQL", graphql(key, level, number))):
            show(address, answer)
            say(f"      headers {answer['headers']}")
    say("\n  a made-up session cookie and a made-up bearer token:")
    asked = {"query": QUERY, "variables": {"level": level, "number": number}}
    for headers in ({"Cookie": ".AspNetCore.Cookies=abc"}, {"Authorization": "Bearer abc"}):
        show(f"REST    with {headers}", ask(None, rest_path(level, number), headers=headers))
        show(f"GraphQL with {headers}", ask(None, "/api/graphql", "POST", asked, headers))

    say("\n== Other ways to reach the address, without sign-in and with Alex's valid key")
    text = f"{{ unit(level: {level}, number: {number}) {{ reports {{ reports {{ id name }} }} }} }}"
    in_address = f"/api/graphql?query={urllib.parse.quote(text)}"
    form = {"Content-Type": "application/x-www-form-urlencoded"}
    ways = [("GET", "/api/graphql", None, {}), ("GET", in_address, None, {}), ("GET", in_address, None, {"Accept": "text/html"}),
            ("HEAD", "/api/graphql", None, {}), ("OPTIONS", "/api/graphql", None, {}), ("PUT", "/api/graphql", asked, {}),
            ("POST", "/api/graphql/", asked, {}), ("POST", "/graphql", asked, {}), ("GET", "/graphql", None, {"Accept": "text/html"}),
            ("GET", "/api/graphql/ui", None, {}), ("GET", "/api/graphql/schema", None, {}), ("GET", "/api/graphql?sdl", None, {}),
            ("POST", "/api/latest/graphql", asked, {}), ("POST", "/api/v1/graphql", asked, {}),
            ("POST", "/api/graphql", asked, {"Content-Type": "text/plain"}),
            ("POST", "/api/graphql", f"query={urllib.parse.quote(text)}".encode(), form),
            ("POST", "/api/graphql", {"query": "{ __schema { types { name } } }"}, {})]
    for method, path, body, headers in ways:
        extra = f", with {headers}" if headers else ""
        sent = f", body {json.dumps(body)[:60]}..." if isinstance(body, dict) else ""
        say(f"  {method} {urllib.parse.unquote(path)}{extra}{sent}")
        for who, key in (("not signed in", None), ("Alex's key   ", good)):
            answer = ask(key, path, method, body, headers)
            page = " ... (the start page of the app)" if 'id="root"' in answer["body"] else ""
            say(f"    {who}: status {answer['status']}, type {answer['headers'].get('content-type')}, "
                f"body {answer['body'][:300] or '(empty)'}{page}")
    say("\n== The address typed into a real browser")
    in_a_browser(None, "address-bar", paths=["/api/graphql", in_address], who="not signed in")
    in_a_browser(good, "address-bar", paths=["/api/graphql", in_address], who="signed in as Alex")


def in_short(answer):
    """One answer in short: how it was refused, or the ids of the reports in it."""
    if answer["status"] != 200:
        return f"status {answer['status']}"
    body = json.loads(answer["body"])
    if body.get("errors"):
        reasons = [error.get("extensions", {}).get("code") or error["message"] for error in body["errors"]]
        return f"status 200, refused {reasons}, data {json.dumps(body.get('data'))}"
    found = body["data"]["unit"]["reports"] if "data" in body else body
    return f"status 200, reports {[report['id'] for report in found['reports']]}"


def topic_keys(app):
    at = Prepared(app)
    at.describe()
    leaf, upper = min(at.units[1]), at.shared[1]
    middle = next(number for number in at.units[2] if (2, number) != at.without_reports)
    for unit in ((1, leaf), upper, (2, middle)):
        at.let_sam_read(*unit)
    alex, sam = at.keys["Alex"], at.keys["Sam"]

    def limited_to(level, number):
        return [{"role": "Viewer", "scopeType": "Team" if level == 1 else "Portfolio", "level": level, "scopeId": number}]

    alex_leaf = at.create_key(alex, "Alex, limited", limited_to(1, leaf))
    keys = {
        "Alex's full key; Alex may read everything": alex,
        f"Alex's key limited to level 1 number {leaf}": alex_leaf,
        f"Alex's key limited to level {upper[0]} number {upper[1]}": at.create_key(alex, "Alex, limited too", limited_to(*upper)),
        f"Sam's full key; Sam may read level 1 number {leaf}, level 2 number {middle}, level {upper[0]} number {upper[1]}": sam,
        f"Sam's key limited to level 1 number {leaf}": at.create_key(sam, "Sam, limited", limited_to(1, leaf)),
    }
    for what, key in keys.items():
        say(f"\n{what}:")
        for level, number in [*at.every_unit(), (1, MISSING), (2, MISSING)]:
            say(f"  level {level} number {number}: REST {in_short(rest(key, level, number))}; "
                f"GraphQL {in_short(graphql(key, level, number))}")
    say(f"\nWhole answers to Alex's key limited to level 1 number {leaf}, for level 2 number {middle}, which Alex may read and "
        "this key may not:")
    show("REST   ", rest(alex_leaf, 2, middle))
    show("GraphQL", graphql(alex_leaf, 2, middle))
    stored = next(entry for entry in must(ask(alex, "/api/latest/apikeys"), "reading the keys") if entry["name"] == "Alex, limited")
    deleted = ask(alex, f"/api/latest/apikeys/{stored['id']}", "DELETE")
    say(f"\nAlex deletes that key: status {deleted['status']}. Sent again for level 1 number {leaf}:")
    show("REST   ", rest(alex_leaf, 1, leaf))
    show("GraphQL", graphql(alex_leaf, 1, leaf))


def topic_no_licence(app):
    at = Prepared(app)
    level, number = 1, min(at.units[1])

    def everybody_asks(when):
        say(f"\n{when}:")
        show("GET /api/latest/auth/mode", ask(None, "/api/latest/auth/mode"))
        for who, key in (("Alex's valid key", at.keys["Alex"]), ("no key", None)):
            for address, answer in (("REST   ", rest(key, level, number)), ("GraphQL", graphql(key, level, number))):
                show(f"{address} with {who}", answer)
                say(f"      type {answer['headers'].get('content-type')}")
        for path in ("/api/latest/teams", "/api/latest/reports", "/api/latest/terminology/all"):
            other = ask(at.keys["Alex"], path)
            say(f"    for comparison, REST GET {path} with Alex's valid key: status {other['status']}, body {other['body'][:120]}")
        for text in ("{ unit(", "{ __typename }"):
            show(f"GraphQL with Alex's valid key, query {text}", ask(at.keys["Alex"], "/api/graphql", "POST", {"query": text}))

    def licences():
        return app.sql('SELECT count(*) FROM "LicenseInformation"')[0][0]

    everybody_asks(f"With sign-in on, licences stored: {licences()}")
    app.stop()
    app.sql('DELETE FROM "LicenseInformation"')
    app.start(sign_in=True)
    everybody_asks(f"The licence was taken out of the database and the server started again; licences stored: {licences()}")


def topic_server_failure(app):
    at = Prepared(app)
    level, number = 1, min(at.units[1])
    good = at.keys["Alex"]

    def both_ask(when):
        position = len(app.log())
        say(f"\n{when}:")
        for address, answer in (("GraphQL", graphql(good, level, number)), ("REST   ", rest(good, level, number))):
            show(address, answer)
            say(f"      headers {answer['headers']}")
        time.sleep(1)
        causes = sorted({line.strip()[:200] for line in app.log()[position:].splitlines() if re.search(r"Exception\b.*:", line)})
        say(f"    exceptions in the server's own log meanwhile, which a caller does not see: {causes[:4] or 'none'}")

    both_ask("The server works")
    app.sql('ALTER TABLE "Reports" RENAME TO "MovedAway"')
    both_ask("The table with the reports is taken away while the server runs")
    app.sql('ALTER TABLE "MovedAway" RENAME TO "Reports"')
    both_ask("The table is back")

    say("\nQueries with a mistake in them, sent with Alex's valid key:")
    variables = {"level": level, "number": number}
    mistakes = {
        "a query that ends too early": {"query": "{ unit(level: 1, number: "},
        "a query that is no GraphQL": {"query": "SELECT * FROM Reports"},
        "an empty query": {"query": ""},
        "a field that does not exist on a report": {"query": QUERY.replace("templateKey", "secretNotes"), "variables": variables},
        "a field that does not exist on the unit": {"query": "{ unit(level: 1, number: 1) { owner { name } } }"},
        "a field that does not exist at the top": {"query": "{ users { name } }"},
        "a change, of which there is none": {"query": "mutation { deleteUnit(level: 1, number: 1) }"},
        "variables left out": {"query": QUERY},
        "a text where a number belongs": {"query": QUERY, "variables": {"level": "one", "number": number}},
        "a number that is too large": {"query": QUERY, "variables": {"level": level, "number": 99999999999999}},
        "the name of an operation that is not in the query": {"query": QUERY, "operationName": "Other", "variables": variables},
        "a fragment that uses itself": {"query": "query { ...a } fragment a on Query { ...a }"},
        "a question about the schema": {"query": "{ __schema { types { name } } }"},
        "a body that is a list": [{"query": QUERY, "variables": variables}],
        "a body that is no JSON": b"{ not json",
        "a body whose query is no readable text": b'{"query":"\xff\xfe"}',
        "a query with half a character, written as an escape": b'{"query":"\\ud800"}',
        "a body of 200 KB": {"query": QUERY + " " * 200_000, "variables": variables},
    }
    for what, body in mistakes.items():
        show(what, ask(good, "/api/graphql", "POST", body), "  ")

    for name in (app.database, f"{app.database}-wal"):
        if os.path.exists(name) and os.path.getsize(name):
            with open(name, "r+b") as file:
                file.write(secrets.token_bytes(os.path.getsize(name)))
    both_ask("Last, the whole database file is overwritten with noise while the server runs")


def main():
    topics = {"list": topic_list, "refusals": topic_refusals, "right-removed": topic_right_removed,
              "slow-and-failing": topic_slow_and_failing, "sign-in": topic_sign_in, "keys": topic_keys,
              "no-licence": topic_no_licence, "server-failure": topic_server_failure}
    if TOPIC not in topics:
        say(__doc__)
        return
    if not os.path.exists(f"{SERVER}/wwwroot/index.html"):
        raise SystemExit(f"The pages are not built: {SERVER}/wwwroot/index.html is missing. Run 'pnpm build' in {FRONTEND} first.")
    # The server takes the built migrations from a folder, so those are built first.
    for project in ("Lighthouse.Migrations.Sqlite", "Lighthouse.Migrations.Postgres", "Lighthouse.Backend"):
        built = subprocess.run(["dotnet", "build", f"{REPO}/Lighthouse.Backend/{project}"], capture_output=True, text=True)
        if built.returncode:
            say(built.stdout[-1500:])
            raise SystemExit(f"building {project} failed")
    # Whoever stops this command early must not leave a server running.
    signal.signal(signal.SIGTERM, lambda *_: sys.exit("stopped from outside"))
    app = Lighthouse()
    try:
        topics[TOPIC](app)
    finally:
        app.remove()


main()
