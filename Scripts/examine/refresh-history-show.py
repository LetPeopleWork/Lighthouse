"""Shows Refresh History of a real, throwaway Lighthouse with renamed levels.

Usage: refresh-history-show <topic>
  names             the levels, what is stored, the answer of the address behind the page, and the page in a real browser:
                    the Entity list, the bars, and one unit per level
  slow-and-failing  the page while the level names, then the history, are held back; and when either cannot be read

It builds the checked-out version, runs it the way a release runs, on its own port with its own database, and removes
everything at the end. It prints what was there and what a person sees, and judges nothing.
"""
import json
import os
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

REPO = sys.argv[1]
TOPIC = sys.argv[2] if len(sys.argv) > 2 else ""
PORT = 5295
URL = f"http://localhost:{PORT}"
SERVER = f"{REPO}/Lighthouse.Backend/Lighthouse.Backend"
APP = f"{SERVER}/bin/Debug/net11.0/linux-x64"
LICENCE = f"{REPO}/Lighthouse.EndToEndTests/tests/fixtures/valid_premium_license.json"
THREE_LEVELS_DEMO = 16
# The alphabetical order of these words is not the order of the levels.
NAMES = {1: ("Squad", "Squads", "Ticket", "Tickets"), 2: ("Product", "Products", "Epic", "Epics"),
         3: ("Initiative", "Initiatives", "Goal", "Goals")}


def say(text=""):
    print(text, flush=True)


def ask(path, method="GET", body=None, content_type="application/json"):
    data = body if body is None or isinstance(body, bytes) else json.dumps(body).encode()
    request = urllib.request.Request(URL + path, method=method, data=data, headers={"Content-Type": content_type})
    try:
        answer = urllib.request.urlopen(request, timeout=60).read().decode()
    except urllib.error.HTTPError as refused:
        raise SystemExit(f"{method} {path} answered {refused.status}: {refused.read().decode()[:400]}")
    return json.loads(answer) if answer else None


class Lighthouse:
    def __init__(self):
        self.folder = tempfile.mkdtemp(prefix="refresh-history-show.")
        self.database = f"{self.folder}/lighthouse.db"
        self.process = None
        # The server reads its settings, pages and demo data from the folder it runs in, and writes its logs there.
        self.run = f"{self.folder}/run"
        os.mkdir(self.run)
        shutil.copy(f"{SERVER}/appsettings.json", self.run)
        shutil.copytree(f"{SERVER}/Factories/DemoData", f"{self.run}/Factories/DemoData")
        shutil.copytree(f"{SERVER}/wwwroot", f"{self.run}/wwwroot")

    def start(self):
        env = dict(os.environ, ASPNETCORE_ENVIRONMENT="Production", Database__Provider="sqlite",
                   Database__ConnectionString=f"Data Source={self.database}",
                   Kestrel__Endpoints__Http__Url=URL, Encryption__KeyStorePath=f"{self.folder}/keys")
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
        with open(f"{self.folder}/app.log") as log:
            raise SystemExit(f"Lighthouse did not start. End of its output:\n{log.read()[-6000:]}")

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

    def sql(self, statement):
        db = sqlite3.connect(self.database, timeout=20)
        try:
            rows = db.execute(statement).fetchall()
            db.commit()
            return rows
        finally:
            db.close()


def prepare(app):
    app.start()
    edge = uuid.uuid4().hex
    with open(LICENCE) as licence:
        content = (f'--{edge}\r\nContent-Disposition: form-data; name="file"; filename="license.json"\r\n'
                   f"Content-Type: application/json\r\n\r\n{licence.read()}\r\n--{edge}--\r\n").encode()
    if not ask("/api/latest/license/import", "POST", content, f"multipart/form-data; boundary={edge}").get("isValid"):
        raise SystemExit("the licence import was refused")
    ask(f"/api/latest/demo/scenarios/{THREE_LEVELS_DEMO}/load", "POST")
    for level, (unit, units, item, items) in NAMES.items():
        ask(f"/api/latest/levels/{level}/names", "PUT",
            {"unitSingular": unit, "unitPlural": units, "itemSingular": item, "itemPlural": items})
    units = {level: ask(f"/api/latest/levels/{level}/units") for level in NAMES}
    expected = sum(len(held) for held in units.values())
    ask("/api/latest/levels/refresh", "POST")
    for _ in range(80):
        kinds = app.sql('SELECT DISTINCT "Type", "EntityId" FROM "RefreshLogs"')
        if sum(kind != 2 for kind, _ in kinds) >= expected and any(kind == 2 for kind, _ in kinds):
            break
        time.sleep(1)
    time.sleep(3)
    app.stop()
    # The page counts such records only when there are some, and that figure is worded with the level's word for its items.
    app.sql('UPDATE "RefreshLogs" SET "RecordsPlacedFromLinksNamingMoreThanOneParent"=2 WHERE "Type"<>2')
    app.start()
    say("The instance: the product's own demo data for three levels. The levels were renamed, then every unit was refreshed.")
    for level in ask("/api/latest/levels"):
        say(f"  place {level['ordinal']} (level {level['level']}): {level['unitSingular']}, its items are {level['itemPlural']}: "
            + ", ".join(unit["name"] for unit in units[level["level"]]))
    return units


def in_a_browser(scenario, **details):
    seen = subprocess.run(["node", f"{REPO}/Scripts/examine/refresh-history-screen.mjs", REPO, URL, scenario], text=True,
                          capture_output=True, env=dict(os.environ, EXAMINE_DETAILS=json.dumps(details)))
    say(seen.stdout.rstrip())
    if seen.returncode:
        say(f"the browser stopped: {seen.stderr[-1500:]}")


def topic_names(app):
    units = prepare(app)
    say("\nStored rows, one per kind and unit (kind 0, 1, 2 as earlier versions stored them | stored level | name):")
    for row in app.sql('SELECT DISTINCT "Type", "LevelId", "EntityName" FROM "RefreshLogs" ORDER BY 1, 3'):
        say("  " + " | ".join(str(value) for value in row))
    say("\nGET /api/latest/systeminfo/refreshlog, the different units in it (type | level | name):")
    for row in sorted({(r["type"], str(r.get("level", "(no level)")), r["entityName"])
                       for r in ask("/api/latest/systeminfo/refreshlog")}):
        say("  " + " | ".join(row))
    say("\nSettings, System, Refresh History in a real browser:")
    in_a_browser("names", oneUnitPerLevel=[units[level][0]["name"] for level in NAMES])


def topic_slow_and_failing(app):
    prepare(app)
    say("\nThe general terms (GET /api/latest/terminology/all):")
    for term in ask("/api/latest/terminology/all"):
        if term["key"] in ("team", "portfolio", "workItem", "feature"):
            say(f"  {term['key']} ({term.get('description', '')}): {term['value'] or term['defaultValue']}")
    in_a_browser("slow-and-failing")


def main():
    topics = {"names": topic_names, "slow-and-failing": topic_slow_and_failing}
    if TOPIC not in topics:
        say(__doc__)
        return
    if not os.path.exists(f"{SERVER}/wwwroot/index.html"):
        raise SystemExit("The pages are not built. Run 'pnpm build' in Lighthouse.Frontend first.")
    # A worktree's first build can run before the migrations exist, and later builds then keep a list of the server's
    # parts without them, so the server cannot start. Removing such a list makes the build write it again.
    for folder in ("bin", "obj"):
        parts = f"{SERVER}/{folder}/Debug/net11.0/linux-x64/Lighthouse.deps.json"
        if os.path.exists(parts):
            with open(parts) as listed:
                complete = "Lighthouse.Migrations.Sqlite" in listed.read()
            if not complete:
                os.remove(parts)
    # The server takes the built migrations from a folder, so those are built first.
    for project in ("Lighthouse.Migrations.Sqlite", "Lighthouse.Migrations.Postgres", "Lighthouse.Backend"):
        built = subprocess.run(["dotnet", "build", f"{REPO}/Lighthouse.Backend/{project}"], capture_output=True, text=True)
        if built.returncode:
            raise SystemExit(f"building {project} failed\n{built.stdout[-1500:]}")
    # Whoever stops this command early must not leave a server running.
    signal.signal(signal.SIGTERM, lambda *_: sys.exit("stopped from outside"))
    app = Lighthouse()
    try:
        topics[TOPIC](app)
    finally:
        app.remove()


main()
