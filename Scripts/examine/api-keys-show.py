"""Uses API keys against a real, throwaway Lighthouse with sign-in on, and prints what a caller gets back.

Usage: api-keys-show <topic>
  sign-in   two people create keys and sign in with them; a deleted key; wrong keys of several kinds, compared
  speed     how long sign-in and refusals take with a few and with 500 stored keys
  upgrade   keys as an earlier version stored them: first and later use, across a restart, two first uses at once
  limit     more wrong keys in the older form than allowed in a minute, and who can still sign in then (about 90 s)
  screen    the API keys page in a real browser: the list, a new key, after a reload, on a narrow screen,
            while it loads and when it cannot be loaded
  docs      prints the user page about API keys, and what other user pages say about them

It builds the checked-out version, runs it on its own port with its own database, and removes both at the end.
Keys "of an earlier version" are written into the database the way that version stored them, because the current
version cannot create them any more.
"""
import base64
import hashlib
import json
import os
import re
import secrets
import shutil
import sqlite3
import subprocess
import sys
import tempfile
import threading
import time
import urllib.error
import urllib.request
import uuid

REPO = sys.argv[1]
TOPIC = sys.argv[2] if len(sys.argv) > 2 else ""
PORT = 5293
URL = f"http://localhost:{PORT}"
APP = f"{REPO}/Lighthouse.Backend/Lighthouse.Backend/bin/Debug/net11.0/linux-x64"
LICENCE = f"{REPO}/Lighthouse.EndToEndTests/tests/fixtures/valid_premium_license.json"
PEOPLE = {"Alex": "person-alex", "Sam": "person-sam"}
PAGES = ["docs/settings/apikeys.md", "docs/security.md", "docs/aiintegration.md", "docs/Installation/configuration.md"]


def say(text=""):
    print(text, flush=True)


class Lighthouse:
    def __init__(self):
        self.folder = tempfile.mkdtemp(prefix="api-keys-show.")
        self.process = None

    def start(self, sign_in):
        env = dict(os.environ, ASPNETCORE_ENVIRONMENT="Development", Database__Provider="sqlite",
                   Database__ConnectionString=f"Data Source={self.folder}/lighthouse.db",
                   Kestrel__Endpoints__Http__Url=URL, Encryption__KeyStorePath=f"{self.folder}/keys")
        if sign_in:
            env.update(Authentication__Enabled="true", Authentication__Authority="https://idp.example.test",
                       Authentication__ClientId="lighthouse", Authentication__ClientSecret="not-used-here",
                       Authentication__AllowedOrigins__0=URL, Authorization__Enabled="true")
            for number, subject in enumerate(PEOPLE.values()):
                env[f"Authorization__EmergencySystemAdminSubjects__{number}"] = subject
        self.log = open(f"{self.folder}/app.log", "a")
        self.process = subprocess.Popen([f"{APP}/Lighthouse"], cwd=APP, env=env, stdout=self.log, stderr=self.log)
        for _ in range(120):
            try:
                urllib.request.urlopen(f"{URL}/api/latest/auth/mode", timeout=2).read()
                return
            except urllib.error.HTTPError:
                return
            except OSError:
                if self.process.poll() is not None:
                    break
                time.sleep(0.5)
        self.log.flush()
        say("Lighthouse did not start. End of its log:")
        say(open(f"{self.folder}/app.log").read()[-1500:])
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

    def store(self, table, rows):
        """Adds rows, with an empty value for each required column the row does not name."""
        db = sqlite3.connect(f"{self.folder}/lighthouse.db", timeout=20)
        columns = db.execute(f'PRAGMA table_info("{table}")').fetchall()
        for row in rows:
            for _, name, kind, required, default, primary in columns:
                if required and not primary and default is None and name not in row:
                    row[name] = now() if name.endswith("At") else 0 if kind.upper() == "INTEGER" else ""
            names = ",".join(f'"{name}"' for name in row)
            db.execute(f'INSERT INTO "{table}" ({names}) VALUES ({",".join("?" * len(row))})', list(row.values()))
        db.commit()
        db.close()


def now():
    return time.strftime("%Y-%m-%d %H:%M:%S", time.gmtime())


def random_part(size=32):
    return base64.urlsafe_b64encode(secrets.token_bytes(size)).rstrip(b"=").decode()


def an_older_key(name, person):
    """The text of a key and the row an earlier version stored for it: a slow hash with a salt, and nothing else."""
    text = random_part()
    salt = secrets.token_bytes(16)
    slow = hashlib.pbkdf2_hmac("sha256", text.encode(), salt, 100_000, 32)
    return text, {"Name": name, "OwnerSubject": PEOPLE[person], "CreatedByUser": person, "CreatedAt": now(),
                  "Salt": base64.b64encode(salt).decode(), "KeyHash": base64.b64encode(slow).decode(),
                  "ConcurrencyToken": str(uuid.uuid4()).upper()}


def ask(key, path="/api/latest/apikeys", method="GET", body=None):
    request = urllib.request.Request(URL + path, method=method, data=json.dumps(body).encode() if body is not None else None)
    if key is not None:
        request.add_header("X-Api-Key", key)
    request.add_header("Content-Type", "application/json")
    started = time.perf_counter()
    try:
        answer = urllib.request.urlopen(request, timeout=60)
    except urllib.error.HTTPError as refused:
        answer = refused
    text = answer.read().decode()
    took = (time.perf_counter() - started) * 1000
    return {"status": answer.status, "headers": {n.lower(): v for n, v in answer.getheaders()}, "body": text, "ms": took}


def names_seen(answer):
    if answer["status"] != 200:
        return f"no list, status {answer['status']}"
    return "list of keys: " + ", ".join(k["name"] for k in json.loads(answer["body"]))


def create(with_key, name):
    answer = ask(with_key, method="POST", body={"name": name, "description": ""})
    if answer["status"] not in (200, 201):
        raise SystemExit(f"creating a key was refused: {answer['status']} {answer['body'][:300]}")
    return json.loads(answer["body"])


def shown(text):
    return text[:11] + "..." + f" ({len(text)} characters)"


def middle(values):
    return sorted(values)[len(values) // 2]


def prepare(app, older):
    """Imports the premium licence, which sign-in needs, then restarts with sign-in on and the people and keys stored."""
    app.start(sign_in=False)
    edge = uuid.uuid4().hex
    content = (f'--{edge}\r\nContent-Disposition: form-data; name="file"; filename="license.json"\r\n'
               f"Content-Type: application/json\r\n\r\n{open(LICENCE).read()}\r\n--{edge}--\r\n").encode()
    request = urllib.request.Request(f"{URL}/api/latest/license/import", data=content, method="POST",
                                     headers={"Content-Type": f"multipart/form-data; boundary={edge}"})
    if '"isValid":true' not in urllib.request.urlopen(request, timeout=30).read().decode():
        raise SystemExit("the licence import was refused")
    app.stop()
    app.store("UserProfiles", [{"Subject": subject, "SubjectClaimType": "sub", "DisplayName": person}
                               for person, subject in PEOPLE.items()])
    app.store("ApiKeys", [row for _, row in older])
    app.start(sign_in=True)


def sign_in(app):
    older = [an_older_key("Alex older key", "Alex"), an_older_key("Sam older key", "Sam")]
    prepare(app, older)
    alex = create(older[0][0], "Alex new key")
    sam = create(older[1][0], "Sam new key")
    say("Two people each created a key. The value shown at creation:")
    for person, key in (("Alex", alex), ("Sam", sam)):
        parts = key["plainTextKey"].split("_", 2)
        say(f"  {person}: {shown(key['plainTextKey'])}; parts: '{parts[0]}', ID of {len(parts[1])} characters, secret of {len(parts[2])}")
    say("Sending exactly that value and asking for one's own list of keys:")
    say(f"  with Alex's key -> {names_seen(ask(alex['plainTextKey']))}")
    say(f"  with Sam's key  -> {names_seen(ask(sam['plainTextKey']))}")
    say("What the list says about each key (field 'keyStart' is what the Key column shows):")
    for entry in json.loads(ask(alex["plainTextKey"])["body"]):
        say(f"  {entry['name']}: keyStart = {entry.get('keyStart')!r}")
    whole = ask(alex["plainTextKey"])["body"]
    say(f"  the secret of Alex's key appears in the list answer: {alex['plainTextKey'].split('_', 2)[2] in whole}")

    good = alex["plainTextKey"]
    kind, key_id, secret = good.split("_", 2)
    wrong = {
        "unknown ID": f"{kind}_{secrets.token_hex(8)}_{secret}",
        "wrong secret for a real ID": f"{kind}_{key_id}_{random_part()}",
        "Sam's secret with Alex's ID": f"{kind}_{key_id}_{sam['plainTextKey'].split('_', 2)[2]}",
        "secret missing": f"{kind}_{key_id}",
        "extra separator": f"{kind}__{key_id}_{secret}",
        "wrong characters": f"{kind}_{key_id}_{secret[:-1]}!",
        "last character missing": good[:-1],
    }
    say("Wrong keys in the new form:")
    first = None
    for what, text in wrong.items():
        answer = ask(text)
        same = {"status": answer["status"], "body": answer["body"],
                "headers": {n: v for n, v in answer["headers"].items() if n != "date"}}
        if first is None:
            first = same
            say(f"  {what}: status {same['status']}, body {same['body']!r}, headers {same['headers']}")
        else:
            say(f"  {what}: {'exactly the same answer' if same == first else 'DIFFERENT: ' + str(same)}")
    say("(the Date header is left out of the comparison)")

    say(f"Deleting Sam's new key: status {ask(older[1][0], '/api/latest/apikeys/' + str(sam['id']), 'DELETE')['status']}")
    say(f"  with the deleted key -> status {ask(sam['plainTextKey'])['status']}")
    say(f"  with Alex's key      -> status {ask(good)['status']}")


def times(texts, requests=200):
    """The middle time per key, over many requests that take turns. Asks for the list of teams, which is empty here:
    the list of keys would itself take longer with more keys."""
    taken = {text: [] for text in texts}
    for number in range(requests + 5):
        for text in texts:
            answer = ask(text, "/api/latest/teams")
            assert answer["status"] == 200
            if number >= 5:
                taken[text].append(answer["ms"])
    return [middle(taken[text]) for text in texts]


def speed(app):
    older = [an_older_key("start", "Alex")]
    prepare(app, older)
    first = create(older[0][0], "created first")["plainTextKey"]
    say("Each number is the middle of 200 requests, in milliseconds, measured from outside.")

    def refusals(label, real_key):
        kind, key_id, _ = real_key.split("_", 2)
        unknown = [ask(f"lh_{secrets.token_hex(8)}_{random_part()}") for _ in range(200)]
        wrong = [ask(f"{kind}_{key_id}_{random_part()}") for _ in range(200)]
        say(f"  {label}: refused for an unknown ID {middle([a['ms'] for a in unknown]):.1f}, for a wrong secret of a real ID "
            f"{middle([a['ms'] for a in wrong]):.1f}, statuses {sorted({a['status'] for a in unknown + wrong})}")

    say("With 2 stored keys:")
    say(f"  signing in with a new key: {times([first])[0]:.1f}")
    refusals("wrong keys", first)
    rows = []
    for number in range(500):
        key_id, secret = secrets.token_hex(8), random_part()
        text = f"lh_{key_id}_{secret}"
        rows.append({"Name": f"other {number}", "OwnerSubject": PEOPLE["Sam"], "CreatedByUser": "Sam", "CreatedAt": now(),
                     "Salt": base64.b64encode(b"0" * 16).decode(), "KeyHash": base64.b64encode(b"0" * 32).decode(),
                     "PublicId": key_id, "KeyDigest": base64.b64encode(hashlib.sha256(text.encode()).digest()).decode(),
                     "ConcurrencyToken": str(uuid.uuid4()).upper()})
    app.store("ApiKeys", rows)
    last = create(first, "created last")["plainTextKey"]
    say("With about 500 stored keys, the two keys taking turns:")
    of_first, of_last = times([first, last])
    say(f"  signing in with the key created first: {of_first:.1f}")
    say(f"  signing in with the key created last:  {of_last:.1f}")
    refusals("wrong keys", first)
    late, row = an_older_key("older, not used yet", "Alex")
    app.store("ApiKeys", [row])
    refused = [ask(f"lh_{secrets.token_hex(8)}_{random_part()}") for _ in range(200)]
    say(f"200 wrong new keys in a row while an unused older key exists: statuses {sorted({a['status'] for a in refused})}, "
        f"middle {middle([a['ms'] for a in refused]):.1f}, slowest {max(a['ms'] for a in refused):.1f}")
    answer = ask(late)
    say(f"the unused older key right after them: status {answer['status']} (429 would mean they used up the limit)")


def upgrade(app):
    older = [an_older_key(f"older key {number}", "Alex") for number in range(1, 7)]
    prepare(app, older)
    key = older[0][0]
    say("An older key, stored by an earlier version, is sent for the first time after the update:")
    for label in ("first use", "second use", "third use"):
        answer = ask(key)
        say(f"  {label}: {names_seen(answer)[:60]}..., {answer['ms']:.0f} ms")
    say("The list after its first use (keyStart None is shown as a dash):")
    for entry in json.loads(ask(key)["body"]):
        say(f"  {entry['name']}: keyStart = {entry.get('keyStart')!r}")
    new = create(key, "new key")["plainTextKey"]
    of_used, of_new = times([key, new])
    say(f"Middle of 200 requests taking turns: the used older key {of_used:.1f} ms, a new key {of_new:.1f} ms")
    app.stop()
    app.start(sign_in=True)
    ask(new)
    answer = ask(key)
    say(f"After a restart of the server: the used older key gets status {answer['status']}, {answer['ms']:.0f} ms")
    say("Two requests send the same unused older key at the same moment:")
    for number in (1, 2, 3):
        text, answers, gate = older[number][0], [], threading.Barrier(2)

        def use():
            gate.wait()
            answers.append(ask(text))

        both = [threading.Thread(target=use) for _ in range(2)]
        [one.start() for one in both]
        [one.join() for one in both]
        after = ask(text)
        say(f"  older key {number + 1}: statuses {[a['status'] for a in answers]}, next use status {after['status']}, {after['ms']:.0f} ms")


def limit(app):
    older = [an_older_key("used after the update", "Alex"), an_older_key("not used yet", "Alex")]
    mistyped = older[1][0][:-1] + ("A" if older[1][0][-1] != "A" else "E")
    prepare(app, older)
    used, unused = older[0][0], older[1][0]
    say(f"One older key is used once (status {ask(used)['status']}), one is not used yet. A new key is created.")
    new = create(used, "new key")["plainTextKey"]
    say(f"The key not used yet is sent once with a wrong last character: status {ask(mistyped)['status']}. "
        "A failed attempt must not count as its first use.")
    say("That first use needed a slow check, and so did the wrong attempt, so they count as two. Now 15 wrong keys in the older form, one after the other:")
    wait = None
    for number in range(1, 16):
        answer = ask(random_part())
        wait = answer["headers"].get("retry-after")
        say(f"  {number:2}: status {answer['status']}, Retry-After {wait}, {answer['ms']:.0f} ms, body {answer['body'][:80]!r}")
    say("While the limit is used up:")

    def table():
        for label, text in (("a new key", new), ("the older key used before", used), ("the older key not used yet, tried once with a mistake", unused),
                            ("a wrong new key", f"lh_{secrets.token_hex(8)}_{random_part()}")):
            answer = ask(text)
            say(f"  {label}: status {answer['status']}, Retry-After {answer['headers'].get('retry-after')}")

    table()
    flood = [ask(random_part())["status"] for _ in range(100)]
    say(f"After 100 more wrong older keys (statuses {sorted(set(flood))}):")
    table()
    open_page = ask(None, "/api/latest/auth/mode")
    say(f"  a request without a key to a page open to everyone: status {open_page['status']}")
    if wait is None:
        return
    left = int(ask(unused)["headers"].get("retry-after", "0"))
    say(f"Waiting the {left} seconds that the last answer named...")
    time.sleep(left)
    say(f"  the older key not used yet: status {ask(unused)['status']}")
    say(f"  now that every older key has been used, 30 wrong older keys get: "
        f"{sorted({ask(random_part())['status'] for _ in range(30)})}")


def screen(app):
    older = [an_older_key("older key", "Alex")]
    prepare(app, older)
    new = create(older[0][0], "new key")["plainTextKey"]
    say(f"Alex has an older key and a new one that starts with {new[:11]}.")
    seen = subprocess.run(["node", f"{REPO}/Scripts/examine/api-keys-screen.mjs", REPO, URL], text=True,
                          capture_output=True, env=dict(os.environ, EXAMINE_KEY=new))
    say(seen.stdout.rstrip())
    if seen.returncode:
        say(f"the browser stopped: {seen.stderr[-1500:]}")


def main():
    if TOPIC == "docs":
        for page in PAGES:
            whole = open(f"{REPO}/{page}").read()
            if page == PAGES[0]:
                say(f"##### {page} (the whole page)\n{whole}")
                continue
            about_keys = [part for part in re.split(r"(?m)^(?=#{1,4} )", whole) if re.search("api key|api-key|RateLimits", part, re.I)]
            say(f"##### {page} (only the sections that mention API keys or the rate limits)\n{''.join(about_keys)}")
        return
    topics = {"sign-in": sign_in, "speed": speed, "upgrade": upgrade, "limit": limit, "screen": screen}
    if TOPIC not in topics:
        say(__doc__)
        return
    built = subprocess.run(["dotnet", "build", f"{REPO}/Lighthouse.Backend/Lighthouse.Backend"], capture_output=True, text=True)
    if built.returncode:
        say(built.stdout[-1500:])
        raise SystemExit("the build failed")
    app = Lighthouse()
    try:
        topics[TOPIC](app)
    finally:
        app.remove()


main()
