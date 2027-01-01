"""Shows the texts that name a level, on a real, throwaway Lighthouse whose levels are Team, Portfolio and Strategy.

Usage: words-of-levels-show <topic>
  one-unit          texts about one unit, on a Strategy and the same places on a Portfolio and a Team
  several-levels    texts about all levels, and the question before an update with the counts the database holds
  one-level         the places of several-levels on an installation with one level only
  slow-and-failing  some places while the address that answers the levels is held back, answers an error, then answers
  check             the project's word check, what it says about two planted files, and the size of its list of exceptions
  refusals          what the backend answers to requests it refuses

It builds the checked-out version, runs it the way a release runs, on its own port with its own database, and removes
everything at the end. It prints what was there and what a person sees, and judges nothing.
"""
import json
import os
import re
import signal
import subprocess
import sys
import threading
import time
import uuid
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

import throwaway_lighthouse as tl
from throwaway_lighthouse import PEOPLE, a_first_key, ask, create_key, must, say

REPO = sys.argv[1]
TOPIC = sys.argv[2] if len(sys.argv) > 2 else ""
PORT = 5293
tl.configure(REPO, PORT, "words-of-levels-show")
FRONTEND = f"{REPO}/Lighthouse.Frontend"
API = "/api/latest"
NAMES = {1: ("Team", "Teams", "Work Item", "Work Items"), 2: ("Portfolio", "Portfolios", "Feature", "Features"),
         3: ("Strategy", "Strategies", "Goal", "Goals")}
SEVERAL = ["updateAll", "noAccess", "accessSettings", "reports", "deleteAll", "demoData"]


def call(path, method="GET", body=None, what=None, key=None):
    return must(ask(key, API + path, method, body), what or f"{method} {path}")


def rename_levels():
    # An installation without data has only the two lowest levels; the demo data adds the third.
    for level in [held["level"] for held in call("/levels")]:
        unit, units, item, items = NAMES[level]
        call(f"/levels/{level}/names", "PUT",
             {"unitSingular": unit, "unitPlural": units, "itemSingular": item, "itemPlural": items})


def units_per_level():
    return {held["level"]: call(f"/levels/{held['level']}/units") for held in call("/levels")}


def load_demo():
    call(f"/demo/scenarios/{tl.THREE_LEVELS_DEMO}/load", "POST", what="loading the demo data")
    # The refresh the load starts has to be over, or the pages show units that hold nothing yet.
    for _ in range(90):
        time.sleep(1)
        if not call("/update/status")["hasActiveUpdates"]:
            return


class Instance:
    """The three-level demo data with the levels renamed, then sign-in on: Alex may do everything, Sam nothing."""

    def __init__(self, app, sign_in=True, empty_first=None, licence=True):
        self.app, self.keys = app, {}
        app.start(sign_in=False)
        tl.import_licence()
        if empty_first:
            rename_levels()
            empty_first(self)
        load_demo()
        rename_levels()
        self.units = units_per_level()
        app.stop()
        if not licence:
            app.sql('DELETE FROM "LicenseInformation"')
        if sign_in:
            firsts = {}
            for person, subject in PEOPLE.items():
                app.store("UserProfiles", {"Subject": subject, "SubjectClaimType": "sub", "DisplayName": person})
                firsts[person], row = a_first_key(person, subject)
                app.store("ApiKeys", row)
        app.start(sign_in=sign_in)
        if sign_in:
            self.keys = {person: create_key(first, f"{person}'s key") for person, first in firsts.items()}

    def describe(self):
        say("Levels (unit, item): " + ", ".join(f"{n[0]}/{n[1]} with {n[2]}/{n[3]}" for n in NAMES.values()))
        for level, held in self.units.items():
            say(f"  level {level}: " + ", ".join(unit["name"] for unit in held))

    def give_sam(self, role_by_level, which=0):
        sam = self.app.sql('SELECT "Id" FROM "UserProfiles" WHERE "DisplayName"=?', ("Sam",))[0][0]
        for level, role in role_by_level.items():
            kind = "teams" if level == 1 else "portfolios"
            number = self.units[level][which]["id"]
            call(f"/authorization/{kind}/{number}/members/{sam}", "PUT", {"role": role}, key=self.keys["Alex"])
            say(f"  Sam is now {role} of {self.units[level][which]['name']} (level {level})")


def page_objects(app):
    folder = f"{app.folder}/page-objects"
    if not os.path.exists(folder):
        compiled = subprocess.run(["node_modules/.bin/tsc", "--outDir", folder, "--sourceMap", "false"],
                                  cwd=f"{REPO}/Lighthouse.EndToEndTests", capture_output=True, text=True)
        if compiled.returncode:
            raise SystemExit(f"compiling the page objects of the E2E tests failed: {compiled.stdout[-1500:]}")
    return folder


def look(instance, places, **details):
    units = {level: [{"id": unit["id"], "name": unit["name"]} for unit in held] for level, held in instance.units.items()}
    tl.in_a_browser("words-of-levels-screen.mjs", None, "places", places=places, units=units, people=instance.keys,
                    env={"EXAMINE_PAGES": page_objects(instance.app),
                         "NODE_PATH": f"{REPO}/Lighthouse.EndToEndTests/node_modules"}, **details)


def move_units_to_a_jira_connection(instance):
    """A CSV connection takes no Additional Fields, so the question before an update needs one of another kind."""
    alex = instance.keys["Alex"]
    supported = call("/worktrackingsystemconnections/supported", key=alex)
    jira = next(offered for offered in supported if offered["workTrackingSystem"] == "Jira")
    for option in jira["options"]:
        option["value"] = "http://127.0.0.1:1" if "url" in option["key"].lower() else "examined@example.test"
    jira.update(name="Examined connection", authenticationMethodKey=jira["availableAuthenticationMethods"][0]["key"])
    created = call("/worktrackingsystemconnections", "POST", jira, "creating the Jira connection", alex)
    instance.app.sql('UPDATE "Units" SET "WorkTrackingSystemConnectionId"=?', (created["id"],))
    say("\nFor the question before an update: a Jira connection 'Examined connection' was created (its address answers "
        "nothing) and every unit was moved to it in the database.")
    usage_in_the_database(instance.app)


def usage_in_the_database(app):
    say("\nIn the database, units per connection and level:")
    for row in app.sql('SELECT c."Name", u."LevelId", count(*) FROM "Units" u JOIN "WorkTrackingSystemConnections" c '
                       'ON c."Id"=u."WorkTrackingSystemConnectionId" GROUP BY 1,2 ORDER BY 1,2'):
        say(f"  {row[0]}: level {row[1]}: {row[2]}")


def say_the_levels(heading, key=None):
    say(heading + ": " + ", ".join(f"level {held['level']} {held['unitSingular']}/{held['unitPlural']} with "
                                   f"{held['itemSingular']}/{held['itemPlural']}" for held in call("/levels", key=key)))


def onboarding_while_empty(instance):
    say_the_levels("  The installation has these levels at this moment, and no others")
    instance.units = {}
    look(instance, ["onboarding"])


NO_TEAM_DELIVERIES = "A Team has no Deliveries page, so the Delivery dialog and timeline are shown for level 3 and 2 only."


def take_away_a_link(app, level):
    """An item no unit holds: one unfinished item of the level loses its link to its unit."""
    number, name = app.sql('SELECT f."Id", f."Name" FROM "Features" f JOIN "FeaturePortfolio" l ON l."FeaturesId"=f."Id" '
                           'WHERE l."PortfoliosLevelId"=? AND f."StateCategory" IN (1,2) ORDER BY f."Id" LIMIT 1', (level,))[0]
    app.sql('DELETE FROM "FeaturePortfolio" WHERE "FeaturesId"=?', (number,))
    say(f"  '{name}' (level {level}) was taken away from its unit in the database, so that no unit holds it.")


def one_unit(app):
    instance = Instance(app)
    instance.describe()
    say(NO_TEAM_DELIVERIES)
    look(instance, ["notThere", "unitPage", "delivery", "timeline", "members", "activity"])
    instance.give_sam({3: "PortfolioAdmin", 2: "PortfolioAdmin", 1: "TeamAdmin"})
    call("/appsettings/FeatureOrdering", "PUT", {"policy": "ManualOrder"}, key=instance.keys["Alex"])
    instance.give_sam({3: "Viewer", 2: "Viewer"}, which=1)
    say("  The ordering of items is set to manual, so that rows can be moved.")
    for level in (3, 2):
        take_away_a_link(app, level)
    look(instance, ["moving"])
    say("\nThe same installation without a licence and without sign-in:")
    app.stop()
    app.sql('DELETE FROM "LicenseInformation"')
    team = instance.units[1][0]["id"]
    for extra in (901, 902):
        app.copy_unit(1, team, extra, f"Copied Team {extra}")
    say("  Two more Teams were copied in the database, so that level 1 holds four, more than a free user may update.")
    app.start(sign_in=False)
    instance.keys = {}
    look(instance, ["limits"])


def look_at_the_question(instance):
    move_units_to_a_jira_connection(instance)
    look(instance, ["question"], connection="Examined connection")


def look_at_the_question_with_a_level_at_zero(instance):
    other = instance.app.sql('SELECT "Id" FROM "WorkTrackingSystemConnections" WHERE "Name"<>? LIMIT 1',
                             ("Examined connection",))[0][0]
    instance.app.sql('UPDATE "Units" SET "WorkTrackingSystemConnectionId"=? WHERE "LevelId"=3', (other,))
    instance.app.sql('UPDATE "Units" SET "WorkTrackingSystemConnectionId"=? WHERE "LevelId"=2 AND "Id"=?',
                     (other, instance.units[2][0]["id"]))
    say("\nEvery unit of level 3 and one of level 2 were moved to another connection in the database.")
    usage_in_the_database(instance.app)
    look(instance, ["question"], connection="Examined connection")


def delete_units(instance, levels):
    for level in levels:
        for unit in instance.units[level]:
            call(f"/levels/{level}/units/{unit['id']}", "DELETE", key=instance.keys["Alex"])


def several_levels(app):
    say("Before any data is there:")
    instance = Instance(app, empty_first=onboarding_while_empty)
    instance.describe()
    look(instance, SEVERAL)
    look_at_the_question(instance)
    look_at_the_question_with_a_level_at_zero(instance)
    say("\nSam is given one unit to read, and no unit to change:")
    instance.give_sam({3: "Viewer"})
    look(instance, ["reports"])
    say("\nThe units of level 3 and level 2 are deleted, so that the third Get Started step is the one still open:")
    delete_units(instance, (3, 2))
    time.sleep(5)
    say_the_levels("  The installation still has these levels", instance.keys["Alex"])
    look(instance, ["onboarding"])
    say("\nThe same installation without a licence and without sign-in:")
    app.stop()
    app.sql('DELETE FROM "LicenseInformation"')
    app.start(sign_in=False)
    instance.keys = {}
    look(instance, ["updateAll"])


def one_level(app):
    instance = Instance(app)
    delete_units(instance, (3, 2))
    for level in (3, 2):
        for _ in range(60):
            answer = ask(instance.keys["Alex"], f"{API}/levels/{level}", "DELETE")
            if answer["status"] in (200, 204):
                break
            time.sleep(1)
        must(answer, f"removing level {level}")
    instance.units = {level: held for level, held in instance.units.items() if level == 1}
    say("Levels left: " + json.dumps(call("/levels", key=instance.keys["Alex"])))
    look(instance, SEVERAL)
    look_at_the_question(instance)
    say("\nOnboarding on an installation with one level and no data:")
    app.remove()
    empty = tl.Lighthouse()
    try:
        empty.start(sign_in=False)
        must(ask(None, f"{API}/levels/2", "DELETE"), "removing level 2")
        instance.app, instance.units, instance.keys = empty, {}, {}
        look(instance, ["onboarding"])
    finally:
        empty.remove()


def slow_and_failing(app):
    instance = Instance(app)
    say(NO_TEAM_DELIVERIES)
    move_units_to_a_jira_connection(instance)
    places = ["notThere", "updateAll", "noAccess", "members", "deleteAll", "demoData", "delivery", "question"]
    for heading, disturb in (("held back for 20 seconds", "held back"), ("answering an error", "error"),
                             ("answering again, nothing disturbed", "")):
        say(f"\n=== the address that answers the levels is {heading} ===")
        began = time.time()
        look(instance, places if disturb else places[:4], disturb=disturb, holdMs=20000, connection="Examined connection")
        say(f"  ({time.time() - began:.0f} s for this round)")


def offenders_in(text):
    return len(re.findall(r'^\s*"src/[^"]+"|^\s*\'src/[^\']+\'|^\s*"[^"\n]+\.tsx?",?\s*$', text, re.M))


def git(*arguments):
    return subprocess.run(["git", "-C", REPO, *arguments], capture_output=True, text=True).stdout


def run_the_check():
    say("$ pnpm test src/unitWords.enforcement.test.ts")
    ran = subprocess.run(["pnpm", "test", "src/unitWords.enforcement.test.ts"], cwd=FRONTEND, capture_output=True,
                         text=True, env=dict(os.environ, NO_COLOR="1", FORCE_COLOR="0"))
    lines = [line.rstrip() for line in (ran.stdout + ran.stderr).splitlines() if line.strip()]
    wanted = [line for line in lines if re.search(r"✓|✗|×|❯ [|a ]|Test Files|Tests |zzExamine|Error|Expected|Received|^\s*[+-] ", line)]
    for line in wanted[:45]:
        say(f"  {line[:200]}")
    say(f"  exit status {ran.returncode}")


def check():
    before = git("status", "--porcelain")
    run_the_check()
    planted = {
        "zzExamineTypedWord.ts": 'export const examinedText = "Every Portfolio is listed here";\n',
        "zzExamineTermRead.ts": 'import { TERMINOLOGY_KEYS } from "./models/TerminologyKeys";\n\n'
                                "export const examinedRead = (getTerm: (key: string) => string) =>\n"
                                "\tgetTerm(TERMINOLOGY_KEYS.PORTFOLIO);\n",
    }
    signal.signal(signal.SIGTERM, lambda *_: sys.exit("stopped from outside"))
    for name, source in planted.items():
        path = f"{FRONTEND}/src/{name}"
        if os.path.exists(path):
            raise SystemExit(f"{path} is already there; remove it and run the topic again")
        say(f"\nA file src/{name} is added for one run of the check:\n  " + "\n  ".join(source.strip().splitlines()))
        try:
            with open(path, "w") as out:
                out.write(source)
            run_the_check()
        finally:
            os.remove(path)
    offenders = f"{FRONTEND}/src/unitWords.offenders.ts"
    with open(offenders) as source:
        original = source.read()
    put_back = "src/components/Common/Connection/UpdateQuestion.tsx"
    opening = "UNIT_WORD_OFFENDERS: readonly string[] = [\n"
    if put_back in original or opening not in original:
        raise SystemExit(f"{offenders} already names {put_back}, or its list no longer opens as expected")
    say(f'\n"{put_back}", a file that is not on the list, is put on it again for one run of the check.')
    # The time is put back too, or the other topics would take the built pages for older than the sources.
    times = os.stat(offenders)
    try:
        with open(offenders, "w") as out:
            out.write(original.replace(opening, f'{opening}\t"{put_back}",\n', 1))
        run_the_check()
    finally:
        with open(offenders, "w") as out:
            out.write(original)
        os.utime(offenders, ns=(times.st_atime_ns, times.st_mtime_ns))
    say(f"\ngit status is the same before and after: {'yes' if git('status', '--porcelain') == before else 'no'}")
    offenders = "Lighthouse.Frontend/src/unitWords.offenders.ts"
    first_of_story = git("log", "--reverse", "--format=%H", "--", "docs/feature/story-7034-words-of-the-level").split()[0]
    added = git("log", "--reverse", "--diff-filter=A", "--format=%H", "--", offenders).split()
    say("\nThe list of exceptions, src/unitWords.offenders.ts:")
    for what, revision in (("the commit before the Story", f"{first_of_story}^"),
                           ("the commit that added the list", added[0] if added else first_of_story), ("now", "HEAD")):
        content = git("show", f"{revision}:{offenders}")
        short = git("rev-parse", "--short", revision).strip()
        say(f"  {what} ({short}): " + (f"{offenders_in(content)} files listed" if content else "the file does not exist"))
    say("  the file now, first lines:\n    " + "\n    ".join(git("show", f"HEAD:{offenders}").splitlines()[:8]))


def refused(what, path, method="POST", body=None, headers=None):
    answer = ask(None, API + path, method, body, headers, timeout=120)
    text = answer["body"]
    if summaries := sorted(set(re.findall(r'"excludedSummary":"([^"]*)"', text))):
        text = f"excludedSummary {summaries} (the rest of the answer, the forecast itself, is left out)"
    say(f"\n{what}\n  {method} {API}{path}\n  status {answer['status']}: {text[:600]}")


class JiraWithoutItems(BaseHTTPRequestHandler):
    """Stands in for a Jira Data Center that accepts every query and finds nothing."""

    def answer(self):
        self.rfile.read(int(self.headers.get("Content-Length") or 0))
        found = {"issues": [], "total": 0, "startAt": 0, "maxResults": 10, "deploymentType": "Server", "version": "9.12.0"}
        listing = self.path.split("?")[0].rstrip("/").endswith("/field")
        body = json.dumps([] if listing else found).encode()
        self.send_response(200)
        self.send_header("Content-Type", "application/json")
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    do_GET = do_POST = answer

    def log_message(self, *_):
        pass


# Types a new Jira connection lists on levels 1 and 2; it lists none on level 3, so validations() maps one there.
ITEM_TYPES = {1: ["Story", "Bug"], 2: ["Epic"], 3: ["Initiative"]}


def map_types(connection, level, types):
    for kind in types:
        version = call(f"/connection-mappings/{connection}")["version"]
        call(f"/connection-mappings/{connection}/levels/{level}/types", "POST", {"type": kind, "version": version})
        say(f"\nThe type '{kind}' was put on level {level} of the connection.")


def service_now(units, supported):
    offered = next(each for each in supported if each["workTrackingSystem"] == "ServiceNow")
    for option in offered["options"]:
        option["value"] = "http://127.0.0.1:1" if "url" in option["key"].lower() else "examiner"
    offered.update(name="Examined ServiceNow", authenticationMethodKey=offered["availableAuthenticationMethods"][0]["key"])
    connection = call("/worktrackingsystemconnections", "POST", offered, "creating the ServiceNow connection")["id"]
    setting = call(f"/teams/{units[1][0]['id']}/settings")
    setting.update(workTrackingSystemConnectionId=connection, estimationSource="Own",
                   estimationAdditionalFieldDefinitionId=None, workItemTypes=[], dataRetrievalValue="")
    refused("Validating a unit of level 1 on ServiceNow that has no query", "/teams/validate", body=setting)
    refused("Validating a unit of level 1 on ServiceNow that names no item types", "/teams/validate",
            body={**setting, "dataRetrievalValue": "active=true"})
    upper = call(f"/portfolios/{units[2][0]['id']}/settings")
    upper.update(workTrackingSystemConnectionId=connection, estimationSource="Own",
                 estimationAdditionalFieldDefinitionId=None, workItemTypes=[], dataRetrievalValue="active=true")
    refused("Validating a unit of level 2 on ServiceNow", "/portfolios/validate", body=upper)


def validations(units, jira):
    stand_in = ThreadingHTTPServer(("127.0.0.1", 0), JiraWithoutItems)
    threading.Thread(target=stand_in.serve_forever, daemon=True).start()
    for option in jira["options"]:
        if "url" in option["key"].lower():
            option["value"] = f"http://127.0.0.1:{stand_in.server_port}"
    connection = call("/worktrackingsystemconnections", "POST", jira, "creating the Jira connection")["id"]
    map_types(connection, 3, ITEM_TYPES[3])
    checks = []
    for level, path in ((1, "/teams"), (2, "/portfolios"), (3, "/levels/3/units")):
        number = units[level][0]["id"]
        setting = call(f"{path}/{number}/settings")
        types = ITEM_TYPES[level]
        setting.update(workTrackingSystemConnectionId=connection, dataRetrievalValue="project = EXAMINED", workItemTypes=types,
                       estimationSource="Own", estimationAdditionalFieldDefinitionId=None)
        checks.append((level, f"{path}/validate", setting))
    for level, path, setting in checks:
        refused(f"Validating a unit of level {level} whose query finds nothing", path, body=setting)
        refused(f"Validating a unit of level {level} whose Estimation Field the connection does not have", path,
                body={**setting, "estimationAdditionalFieldDefinitionId": 987654})
    stand_in.shutdown()
    stand_in.server_close()
    for level, path, setting in checks:
        refused(f"Validating a unit of level {level} while its tracker does not answer", path, body=setting)


def refusals(app):
    app.start(sign_in=False)
    tl.import_licence()
    load_demo()
    rename_levels()
    units = units_per_level()
    team = units[1][0]["id"]
    connection = call(f"/teams/{team}/settings")["workTrackingSystemConnectionId"]
    refused("Deleting a connection that units use", f"/worktrackingsystemconnections/{connection}", "DELETE")
    owners = [{"ownerLevel": 1, "ownerId": team + number} for number in range(51)]
    refused("A report run for 51 units", "/reports/bulk", body={
        "templateKey": "then-and-now", "name": "Examined", "shownMetricKeys": ["throughput"],
        "thenAndNow": {"thenEndDate": "2026-11-01", "thenLengthDays": 14}, "owners": owners})
    settings = call(f"/teams/{team}/settings")
    settings["refinement"] = {"states": [{"state": settings["doneStates"][0]}]}
    refused(f"A done state, '{settings['doneStates'][0]}', chosen as refinement state", f"/teams/{team}", "PUT", settings)
    item = app.sql('SELECT "ReferenceId" FROM "WorkItems" LIMIT 1')[0][0]
    refused("A vote on an item that is not in refinement", f"/teams/{team}/refinement/work-items/{item}/votes",
            body={"answer": "Yes", "channel": "Web", "voterName": "Examiner"},
            headers={"X-Lighthouse-Voter-Key": str(uuid.uuid4())})
    settings = call(f"/teams/{team}/settings")
    types = app.sql('SELECT "Type" FROM "WorkItems" WHERE "TeamId"=? GROUP BY 1 ORDER BY count(*) DESC', (team,))
    settings["forecastFilterRuleSetJson"] = json.dumps(
        {"version": 1, "conditions": [{"fieldKey": "workitem.type", "operator": "equals", "value": types[0][0]}]})
    call(f"/teams/{team}", "PUT", settings, what="setting the forecast filter")
    refused(f"The forecast of a Team whose forecast filter excludes the type '{types[0][0]}' (the summary is in the answer)",
            f"/forecast/manual/{team}", body={"remainingItems": 5})
    supported = call("/worktrackingsystemconnections/supported")
    jira = next(offered for offered in supported if offered["workTrackingSystem"] == "Jira")
    method = jira["availableAuthenticationMethods"][0]
    for option in jira["options"]:
        option["value"] = "http://127.0.0.1:1" if "url" in option["key"].lower() else "examined@example.test"
    jira.update(name="Examined connection", authenticationMethodKey=method["key"])
    refused("Validating a Jira connection whose address nothing answers", "/worktrackingsystemconnections/validate", body=jira)
    validations(units, jira)
    service_now(units, supported)
    app.stop()
    app.sql('DELETE FROM "LicenseInformation"')
    app.start(sign_in=False)
    second = call(f"/teams/{team}/settings")
    second.update(id=0, name="Examined second CSV unit")
    refused("A second unit on a CSV connection without a licence", "/teams", body=second)


def main():
    served = {"one-unit": one_unit, "several-levels": several_levels, "one-level": one_level,
              "slow-and-failing": slow_and_failing, "refusals": refusals}
    began = time.time()
    if TOPIC == "check":
        check()
    else:
        tl.run_topic(served, TOPIC, __doc__)
    if TOPIC == "check" or TOPIC in served:
        say(f"\n(the topic took {time.time() - began:.0f} s)")


main()
