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
import json
import os
import re
import secrets
import shutil
import subprocess
import sys
import time
import urllib.parse

from throwaway_lighthouse import (MISSING, Prepared, ask, configure, create_key, in_a_browser, must, pages_of,
                                  rest, rest_path, run_topic, say, show, show_differences)

REPO = sys.argv[1]
TOPIC = sys.argv[2] if len(sys.argv) > 2 else ""
configure(REPO, 5294, "graphql-reports-show")
QUERY = """query UnitReports($level: Int!, $number: Int!) {
  unit(level: $level, number: $number) {
    reports { reports { id name templateKey createdOn thenRebuildable } }
    reportCreation { blockedByLimit freeLimit }
  }
}"""


def graphql(key, level, number):
    return ask(key, "/api/graphql", "POST",
               {"query": QUERY, "operationName": "UnitReports", "variables": {"level": level, "number": number}})


def browser(key, scenario, **details):
    in_a_browser("graphql-reports-screen.mjs", key, scenario, **details)


def pages_before_this_change(folder):
    """Builds the pages of the commit before the one that added the GraphQL schema."""
    def git(*words):
        return subprocess.run(["git", "-C", REPO, *words], capture_output=True, text=True, check=True).stdout.strip()

    added = git("log", "--diff-filter=A", "--format=%H", "--", "Lighthouse.Frontend/schema.graphql").splitlines()[-1]
    before = git("rev-parse", f"{added}^")
    return before, pages_of(before, folder)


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
    browser(at.keys["Alex"], "tabs", units=at.every_unit())
    for_sam = [(1, min(at.units[1])), at.shared[0], at.without_reports]
    for unit in for_sam:
        at.let_sam_read(*unit)
    say("\nThe same tab for Sam, who may only read:")
    browser(at.keys["Sam"], "tabs", units=for_sam)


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
        browser(at.keys["Sam"], "right-removed", level=level, number=number,
                     remove=at.member_path(level, number), adminKey=at.keys["Alex"])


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
        browser(at.keys["Alex"], "slow-and-failing", level=level, number=number)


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
    browser(None, "address-bar", paths=["/api/graphql", in_address], who="not signed in")
    browser(good, "address-bar", paths=["/api/graphql", in_address], who="signed in as Alex")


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

    alex_leaf = create_key(alex, "Alex, limited", limited_to(1, leaf))
    keys = {
        "Alex's full key; Alex may read everything": alex,
        f"Alex's key limited to level 1 number {leaf}": alex_leaf,
        f"Alex's key limited to level {upper[0]} number {upper[1]}": create_key(alex, "Alex, limited too", limited_to(*upper)),
        f"Sam's full key; Sam may read level 1 number {leaf}, level 2 number {middle}, level {upper[0]} number {upper[1]}": sam,
        f"Sam's key limited to level 1 number {leaf}": create_key(sam, "Sam, limited", limited_to(1, leaf)),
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


run_topic({"list": topic_list, "refusals": topic_refusals, "right-removed": topic_right_removed,
           "slow-and-failing": topic_slow_and_failing, "sign-in": topic_sign_in, "keys": topic_keys,
           "no-licence": topic_no_licence, "server-failure": topic_server_failure}, TOPIC, __doc__)
