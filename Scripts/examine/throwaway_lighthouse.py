"""What the examine commands about reports share: a real, throwaway Lighthouse with its own port, database and folder,
the instance prepared in it, sending requests to it, building it, and building the pages of an earlier commit.

A command calls configure() first and run_topic() last.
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
import urllib.request
import uuid

# Alex may do everything. Sam may do only what a topic gives Sam.
PEOPLE = {"Alex": "person-alex", "Sam": "person-sam"}
THREE_LEVELS_DEMO = 16
MISSING = 987654
PROJECTS = ("Lighthouse.Migrations.Sqlite", "Lighthouse.Migrations.Postgres", "Lighthouse.Backend")

REPO = URL = SERVER = APP = FRONTEND = LICENCE = NAME = ""


def configure(repo, port, name):
    global REPO, URL, SERVER, APP, FRONTEND, LICENCE, NAME
    REPO, NAME = repo, name
    URL = f"http://localhost:{port}"
    SERVER = f"{repo}/Lighthouse.Backend/Lighthouse.Backend"
    APP = f"{SERVER}/bin/Debug/net11.0/linux-x64"
    FRONTEND = f"{repo}/Lighthouse.Frontend"
    LICENCE = f"{repo}/Lighthouse.EndToEndTests/tests/fixtures/valid_premium_license.json"


def say(text=""):
    print(text, flush=True)


def now():
    return time.strftime("%Y-%m-%d %H:%M:%S", time.gmtime())


class Lighthouse:
    def __init__(self):
        self.folder = os.path.realpath(tempfile.mkdtemp(prefix=f"{NAME}."))
        self.database = f"{self.folder}/lighthouse.db"
        self.process = None
        self.binaries = APP
        # Settings a command wants the server, and only the server, to run with.
        self.settings = {}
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
        # Another server on the port would answer in place of this one.
        try:
            urllib.request.urlopen(f"{URL}/api/latest/auth/mode", timeout=2).read()
            raise SystemExit(f"something already answers at {URL}; stop it first")
        except urllib.error.HTTPError:
            raise SystemExit(f"something already answers at {URL}; stop it first")
        except OSError:
            pass
        env = dict(os.environ, ASPNETCORE_ENVIRONMENT="Production", Database__Provider="sqlite",
                   Database__ConnectionString=f"Data Source={self.database}",
                   Kestrel__Endpoints__Http__Url=URL, Encryption__KeyStorePath=f"{self.folder}/keys", **self.settings)
        if sign_in:
            env.update(Authentication__Enabled="true", Authentication__Authority="https://idp.example.test",
                       Authentication__ClientId="lighthouse", Authentication__ClientSecret=secrets.token_hex(8),
                       Authentication__AllowedOrigins__0=URL, Authorization__Enabled="true",
                       Authorization__EmergencySystemAdminSubjects__0=PEOPLE["Alex"])
        with open(f"{self.folder}/app.log", "a") as log:
            self.process = subprocess.Popen([f"{self.binaries}/Lighthouse"], cwd=self.run, env=env, stdout=log, stderr=log)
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


def a_first_key(person, subject):
    """A key and its row as an earlier version stored them: the one way to have a key before anybody can sign in."""
    text = base64.urlsafe_b64encode(secrets.token_bytes(32)).rstrip(b"=").decode()
    salt = secrets.token_bytes(16)
    slow = hashlib.pbkdf2_hmac("sha256", text.encode(), salt, 100_000, 32)
    return text, {"Name": "first key", "OwnerSubject": subject, "CreatedByUser": person, "CreatedAt": now(),
                  "Salt": base64.b64encode(salt).decode(), "KeyHash": base64.b64encode(slow).decode(),
                  "ConcurrencyToken": str(uuid.uuid4()).upper()}


def ask(key, path, method="GET", body=None, headers=None, timeout=60):
    """Sends one request. A body that is not bytes is sent as JSON."""
    data = body if body is None or isinstance(body, bytes) else json.dumps(body).encode()
    request = urllib.request.Request(URL + path, method=method, data=data,
                                     headers={"Content-Type": "application/json", **(headers or {})})
    if key is not None:
        request.add_header("X-Api-Key", key)
    try:
        answer = urllib.request.urlopen(request, timeout=timeout)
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


def show(what, answer, indent="    "):
    say(f"{indent}{what}: status {answer['status']}, body {answer['body'] if answer['body'] else '(empty)'}")


def difference_in(first, second):
    if first == second:
        return "none, the same text"
    without_trace_ids = [re.sub(r'"traceId":"[^"]*"', "", body) for body in (first, second)]
    return "only the traceId, which every request gets anew" if without_trace_ids[0] == without_trace_ids[1] else "YES"


def show_differences(first, second):
    """What differs between two whole answers, the Date header included."""
    names = sorted(set(first["headers"]) | set(second["headers"]))
    differing = [f"{name}: {first['headers'].get(name)!r} / {second['headers'].get(name)!r}"
                 for name in names if first["headers"].get(name) != second["headers"].get(name)]
    say(f"    difference in status: {'none' if first['status'] == second['status'] else 'YES'}; "
        f"in body: {difference_in(first['body'], second['body'])}; "
        f"in headers: {'none' if not differing else '; '.join(differing)}")


def import_licence():
    edge = uuid.uuid4().hex
    with open(LICENCE) as licence:
        content = (f'--{edge}\r\nContent-Disposition: form-data; name="file"; filename="license.json"\r\n'
                   f"Content-Type: application/json\r\n\r\n{licence.read()}\r\n--{edge}--\r\n").encode()
    imported = ask(None, "/api/latest/license/import", "POST", content,
                   {"Content-Type": f"multipart/form-data; boundary={edge}"})
    if '"isValid":true' not in imported["body"]:
        raise SystemExit("the licence import was refused")


def create_key(with_key, name, scope=None):
    return must(ask(with_key, "/api/latest/apikeys", "POST", {"name": name, "description": "", "scope": scope}),
                "creating a key")["plainTextKey"]


class Prepared:
    """The instance every topic uses: the product's own three-level demo data, with reports created over its REST API."""

    def __init__(self, app, people=None, reports=True, before_sign_in=None):
        people = people or PEOPLE
        self.app = app
        app.start(sign_in=False)
        import_licence()
        must(ask(None, f"/api/latest/demo/scenarios/{THREE_LEVELS_DEMO}/load", "POST"), "loading the demo data")
        app.stop()
        self.add_units_with_a_shared_number()
        if before_sign_in:
            before_sign_in(app)
        app.start(sign_in=False)
        self.units = {level: {unit["id"]: unit["name"] for unit in
                              must(ask(None, f"/api/latest/levels/{level}/units"), "reading the units")}
                      for level in (1, 2, 3)}
        self.without_reports = (2, max(self.units[2]))
        if reports:
            self.create_reports()
        app.stop()
        firsts, self.ids = {}, {}
        for person, subject in people.items():
            app.store("UserProfiles", {"Subject": subject, "SubjectClaimType": "sub", "DisplayName": person})
            firsts[person], row = a_first_key(person, subject)
            app.store("ApiKeys", row)
            self.ids[person] = app.sql('SELECT "Id" FROM "UserProfiles" WHERE "DisplayName"=?', (person,))[0][0]
        app.start(sign_in=True)
        self.keys = {person: create_key(first, f"{person}'s key") for person, first in firsts.items()}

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

    def member_path(self, level, number, person="Sam"):
        kind = "teams" if level == 1 else "portfolios"
        return f"/api/latest/authorization/{kind}/{number}/members/{self.ids[person]}"

    def give(self, person, level, number, role):
        must(ask(self.keys["Alex"], self.member_path(level, number, person), "PUT", {"role": role}), f"giving {person} a right")

    def let_sam_read(self, level, number):
        self.give("Sam", level, number, "Viewer")

    def let_write(self, person, level, number):
        self.give(person, level, number, "TeamAdmin" if level == 1 else "PortfolioAdmin")

    def take_away(self, person, level, number):
        must(ask(self.keys["Alex"], self.member_path(level, number, person), "DELETE"), f"taking {person}'s right away")

    def every_unit(self):
        return [(level, number) for level, held in self.units.items() for number in held]

    def describe(self):
        say("The instance: the product's own demo data for three levels, plus two units that share their number with a unit "
            "on level 1, plus reports. The reports were created over the REST API and then moved to different days, some to "
            "just before or after midnight UTC; the newest one was given a type this version does not know.")
        for level, held in self.units.items():
            for number, name in held.items():
                say(f"  level {level}, number {number}: {name}")


def in_a_browser(screen, key, scenario, env=None, **details):
    seen = subprocess.run(["node", f"{REPO}/Scripts/examine/{screen}", REPO, URL, scenario], text=True, capture_output=True,
                          env=dict(os.environ, EXAMINE_KEY=key or "", EXAMINE_DETAILS=json.dumps(details), **(env or {})))
    say(seen.stdout.rstrip())
    if seen.returncode:
        say(f"the browser stopped: {seen.stderr[-1500:]}")
    return seen.returncode


def page_objects(app):
    """The page objects of the E2E tests, compiled once into the throwaway folder."""
    folder = f"{app.folder}/page-objects"
    if not os.path.exists(folder):
        compiled = subprocess.run(["node_modules/.bin/tsc", "--outDir", folder, "--sourceMap", "false"],
                                  cwd=f"{REPO}/Lighthouse.EndToEndTests", capture_output=True, text=True)
        if compiled.returncode:
            raise SystemExit("compiling the page objects failed, and without them no page can be read. Fix the error below in "
                             f"Lighthouse.EndToEndTests and run the topic again: {compiled.stdout[-1500:]} {compiled.stderr[-500:]}")
    return folder


def with_page_objects(app):
    """What a browser script needs to find the page objects of the E2E tests."""
    return {"EXAMINE_PAGES": page_objects(app), "NODE_PATH": f"{REPO}/Lighthouse.EndToEndTests/node_modules"}


def export(revision, folder, *paths):
    os.makedirs(folder, exist_ok=True)
    with subprocess.Popen(["git", "-C", REPO, "archive", revision, *paths], stdout=subprocess.PIPE) as exported:
        subprocess.run(["tar", "-x", "-C", folder], stdin=exported.stdout, check=True)
    if exported.returncode:
        raise SystemExit(f"reading commit {revision} failed")


def _must_run(command, folder, what):
    ran = subprocess.run(command, cwd=folder, capture_output=True, text=True)
    if ran.returncode:
        raise SystemExit(f"{what} failed: {ran.stdout[-1500:]} {ran.stderr[-800:]}")


def pages_of(revision, folder):
    """Builds the pages of a commit in a folder of its own, with its own copy of the packages."""
    source = f"{folder}/before"
    export(revision, source, "Lighthouse.Frontend", "docs")
    frontend = f"{source}/Lighthouse.Frontend"
    # A copy, not a link: nothing done in that folder can reach the checkout's own packages.
    _must_run(["cp", "-a", "--reflink=auto", f"{FRONTEND}/node_modules", f"{frontend}/node_modules"], folder, "copying the packages")
    if os.path.exists(f"{frontend}/codegen.ts"):
        _must_run(["node", "node_modules/@graphql-codegen/cli/cjs/bin.js", "--config", "codegen.ts"], frontend,
                  "generating the types")
    _must_run(["node", "node_modules/vite/bin/vite.js", "build", "--outDir", f"{source}/pages"], frontend,
              "building the pages")
    shutil.rmtree(f"{frontend}/node_modules")
    return f"{source}/pages"


def build(backend, from_nothing=False):
    # The server takes the built migrations from a folder, so those are built first.
    for project in PROJECTS:
        _must_run(["dotnet", "build", f"{backend}/{project}"], backend, f"building {project}")
    # Built from nothing, the server was compiled before that folder held anything, and has to be linked again.
    if from_nothing:
        _must_run(["dotnet", "build", f"{backend}/Lighthouse.Backend", "--no-incremental"], backend, "building the server again")


def knows_the_migrations():
    """Whether the server was ever built beside the built migrations, which is not so in a new checkout."""
    try:
        with open(f"{APP}/Lighthouse.deps.json") as parts:
            return "Lighthouse.Migrations.Sqlite" in parts.read()
    except FileNotFoundError:
        return False


def stale_pages():
    """The first source file of the pages that is newer than the built pages, or nothing. Tests and generated files are
    left out: tests are not in the pages, and generated files are rewritten from the others."""
    built = os.path.getmtime(f"{SERVER}/wwwroot/index.html")
    for folder, folders, files in os.walk(f"{FRONTEND}/src"):
        folders[:] = [name for name in folders if name not in ("tests", "generated", "__tests__")]
        for name in files:
            if ".test." not in name and os.path.getmtime(f"{folder}/{name}") > built:
                return os.path.relpath(f"{folder}/{name}", REPO)
    return None


def run_topic(topics, topic, usage):
    if topic not in topics:
        say(usage)
        return
    if not os.path.exists(f"{SERVER}/wwwroot/index.html"):
        raise SystemExit(f"The pages are not built: {SERVER}/wwwroot/index.html is missing. Run 'pnpm build' in {FRONTEND} first.")
    if newer := stale_pages():
        raise SystemExit(f"The built pages are older than {newer}, so they are not those of the checked-out sources. "
                         f"Run 'pnpm build' in {FRONTEND} first.")
    build(f"{REPO}/Lighthouse.Backend", from_nothing=not knows_the_migrations())
    # Whoever stops this command early must not leave a server running.
    signal.signal(signal.SIGTERM, lambda *_: sys.exit("stopped from outside"))
    app = Lighthouse()
    try:
        topics[topic](app)
    finally:
        app.remove()
