"""Makes and restores database backups on a real, throwaway Lighthouse, and prints what an administrator gets back.

Usage: backups-show <topic>
  unchanged    two backups with one password, compared; the data is changed; a restore with a wrong password, then with
               the right one
  changed      restores of a new backup that was changed in many ways, with the right password: a changed byte in several
               places, a cut end, exchanged and removed parts, an addition, a changed or removed header
  old          a backup made by the version before this change, restored: the first answer, then with the confirmation;
               the same with stored credentials this installation cannot read; and with a wrong password
  screen       the Database page in a real browser: the messages, the question about an old backup, Cancel, Escape and
               a click outside, before and while a slow restore runs, and the restored data
  docs         what the user documentation says about backups

It builds the checked-out version, runs it the way a release runs, on its own port with its own database, and removes
everything at the end. "old" and "screen" also build the earlier version, which takes a few minutes. It prints what was
there and what came back, and judges nothing.
"""
import hashlib
import json
import os
import re
import sys
import time
import uuid

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import throwaway_lighthouse as tl
from throwaway_lighthouse import ask, must, say

REPO = sys.argv[1]
TOPIC = sys.argv[2] if len(sys.argv) > 2 else ""
# The last commit whose backups still have the earlier format.
BEFORE = "ee0a02d07"
PASSWORD, WRONG = "a long password for the backup", "another password"
HEADER, PIECE = 118, 65536 + 16
MANAGE = "/api/latest/database-management"
tl.configure(REPO, 5297, "backups-show")


def tried_until_free(send):
    """The app refuses while it is filling in past days or refreshing; that is not what is shown here."""
    for _ in range(60):
        answer = send()
        status = json.loads(answer["body"]) if answer["status"] == 202 else {}
        reason = (status.get("failureReason") or answer["body"]) if status.get("state") != "Completed" else ""
        if not re.search("filling in|in progress|being updated|is running", reason):
            return answer
        time.sleep(2)
    return answer


def make_backup():
    made = json.loads(tried_until_free(lambda: ask(None, f"{MANAGE}/backup", "POST", {"password": PASSWORD}))["body"])
    if made["state"] != "Completed":
        raise SystemExit(f"creating a backup failed: {made}")
    import urllib.request
    with urllib.request.urlopen(f"{tl.URL}{MANAGE}/backup/{made['operationId']}", timeout=120) as download:
        return download.read()


def restore(content, password, **confirmations):
    edge = uuid.uuid4().hex
    fields = {"password": password, **confirmations}
    body = (f'--{edge}\r\nContent-Disposition: form-data; name="file"; filename="backup.zip"\r\n'
            "Content-Type: application/zip\r\n\r\n").encode() + content + b"\r\n"
    for name, value in fields.items():
        body += f'--{edge}\r\nContent-Disposition: form-data; name="{name}"\r\n\r\n{value}\r\n'.encode()
    body += f"--{edge}--\r\n".encode()
    return tried_until_free(lambda: ask(None, f"{MANAGE}/restore", "POST", body,
                                        {"Content-Type": f"multipart/form-data; boundary={edge}"}))


def told(answer):
    if answer["status"] != 202:
        return f"HTTP {answer['status']}: {answer['body'][:300]}"
    status = json.loads(answer["body"])
    return f"state {status['state']}, code {status.get('failureCode')}, message {json.dumps(status.get('failureReason'))}"


def data(app):
    """What the running server answers. The database file itself is never opened here: another process that opens it while
    Lighthouse is running can take the server's open transaction log away."""
    # An empty installation does not have every level yet, and answers 404 for the others.
    levels = [ask(None, f"/api/latest/levels/{level}/units") for level in (1, 2, 3)]
    units = [unit["name"] for answer in levels if answer["status"] != 404 for unit in must(answer, "reading the units")]
    connections = [each["name"] for each in must(ask(None, "/api/latest/worktrackingsystemconnections"), "reading the Connections")]
    return f"units {units}, Connections {connections}"


def add_a_connection(name):
    must(ask(None, "/api/latest/worktrackingsystemconnections", "POST", {
        "id": 0, "name": name, "workTrackingSystem": "Linear", "authenticationMethodKey": "linear.apikey",
        "options": [{"key": "ApiKey", "value": "not a real token", "isSecret": True, "isOptional": False}],
        "additionalFieldDefinitions": [], "writeBackMappingDefinitions": []}), "adding a Connection")


def with_demo_data(app):
    app.start(sign_in=False)
    tl.import_licence()
    must(ask(None, f"/api/latest/demo/scenarios/{tl.THREE_LEVELS_DEMO}/load", "POST"), "loading the demo data")
    settled = ""
    for _ in range(60):
        seen = data(app)
        if seen == settled:
            return
        settled = seen
        time.sleep(3)


def change_the_data(app):
    """Adds a Connection and removes the first unit on the lowest level."""
    first = must(ask(None, "/api/latest/levels/1/units"), "reading the units")[0]
    add_a_connection("ADDED AFTER THE BACKUP")
    must(ask(None, f"/api/latest/teams/{first['id']}", "DELETE"), "removing a unit")
    say(f"the data is changed (a Connection added, unit {first['name']!r} removed): {data(app)}")


def topic_unchanged(app):
    with_demo_data(app)
    say(f"the data when the backups are made: {data(app)}")
    first, second = make_backup(), make_backup()
    for name, content in (("first", first), ("second", second)):
        say(f"{name} backup: {len(content)} bytes; starts with {content[:16]!r}; salt (bytes 22 to 53) {content[22:54].hex()}")
    say(f"same salt: {first[22:54] == second[22:54]}")
    change_the_data(app)
    say(f"\nfirst backup, wrong password: {told(restore(first, WRONG))}\n  data: {data(app)}")
    say(f"first backup, right password: {told(restore(first, PASSWORD))}\n  data: {data(app)}")
    change_the_data(app)
    say(f"second backup, right password: {told(restore(second, PASSWORD))}\n  data: {data(app)}")


def flipped(content, place):
    return content[:place] + bytes([content[place] ^ 1]) + content[place + 1:]


def header_with(content, place, value):
    """The header with other values and a checksum that fits them, as a later version could write it."""
    changed = content[:place] + value + content[place + len(value):86]
    return changed + hashlib.sha256(changed).digest() + content[HEADER:]


def topic_changed(app):
    with_demo_data(app)
    backup = make_backup()
    pieces = [backup[at:at + PIECE] for at in range(HEADER, len(backup), PIECE)]
    whole = lambda parts: backup[:HEADER] + b"".join(parts)
    say(f"a new backup of {len(backup)} bytes: a header of {HEADER} bytes and {len(pieces)} parts")
    change_the_data(app)
    cases = [
        ("one bit in the first byte of the content", flipped(backup, HEADER)),
        ("one bit in the middle", flipped(backup, len(backup) // 2)),
        ("one bit in the last byte", flipped(backup, len(backup) - 1)),
        ("the last 10 bytes cut off", backup[:-10]),
        ("the last part cut off", whole(pieces[:-1])),
        ("everything after the header cut off", backup[:HEADER]),
        ("the first two parts exchanged", whole([pieces[1], pieces[0], *pieces[2:]])),
        ("the second part removed", whole([pieces[0], *pieces[2:]])),
        ("the first part repeated", whole([pieces[0], *pieces])),
        ("10 bytes added at the end", backup + bytes(10)),
        ("header: one bit of the salt", flipped(backup, 30)),
        ("header: one bit of the check value", flipped(backup, 60)),
        ("header: format version 2, as a newer version would write", header_with(backup, 16, b"\x02")),
        ("header: unknown key derivation, with a fitting checksum", header_with(backup, 17, b"\x02")),
        ("header: a cost of 1 iteration, with a fitting checksum", header_with(backup, 18, (1).to_bytes(4, "big"))),
        ("header: another salt, with a fitting checksum", header_with(backup, 22, bytes(32))),
        ("header: the first byte changed", flipped(backup, 0)),
        ("header: removed", backup[HEADER:]),
        ("header: the first 16 bytes removed", backup[16:]),
    ]
    before = data(app)
    say(f"\nEach file is restored with the right password. The data before each restore: {before}")
    for what, content in cases:
        answer = told(restore(content, PASSWORD))
        after = data(app)
        say(f"  {what}\n    {answer}\n    data afterwards: {'the same' if after == before else 'CHANGED: ' + after}")
    answer = told(restore(flipped(backup, 0), PASSWORD, restoreUnverifiableBackup="true"))
    say(f"  the first byte changed, sent with the confirmation for old backups\n    {answer}\n    data afterwards: {data(app)}")
    say(f"\nthe unchanged file, for comparison: {told(restore(backup, PASSWORD))}\n  data: {data(app)}")


def earlier_server(app):
    say(f"(building the server of commit {BEFORE}, from before this change)")
    source = f"{app.folder}/before-backend"
    tl.export(BEFORE, source, "Lighthouse.Backend")
    tl.build(f"{source}/Lighthouse.Backend", from_nothing=True)
    return f"{source}/Lighthouse.Backend/Lighthouse.Backend/bin/Debug/net11.0/linux-x64"


def backups_of_the_earlier_version(app, binaries):
    """Two backups made by the earlier version: one without stored credentials, one with a Connection that has some."""
    earlier = tl.Lighthouse()
    earlier.binaries = binaries
    try:
        with_demo_data(earlier)
        say(f"the data of the old backup: {data(earlier)}")
        plain = make_backup()
        add_a_connection("Tracker with a token")
        say(f"the data of the old backup with credentials: {data(earlier)}")
        return plain, make_backup()
    finally:
        earlier.remove()


def topic_old(app):
    plain, with_credentials = backups_of_the_earlier_version(app, earlier_server(app))
    say(f"the old backup: {len(plain)} bytes, starts with {plain[:8].hex()}")
    app.start(sign_in=False)
    say(f"\na new, empty installation of this version: {data(app)}")
    say(f"old backup, wrong password: {told(restore(plain, WRONG))}\n  data: {data(app)}")
    say(f"old backup, right password: {told(restore(plain, PASSWORD))}\n  data: {data(app)}")
    say(f"the same, confirmed: {told(restore(plain, PASSWORD, restoreUnverifiableBackup='true'))}\n  data: {data(app)}")
    say("\nold backup whose stored credentials were encrypted with another installation's key")
    say(f"no confirmation: {told(restore(with_credentials, PASSWORD))}\n  data: {data(app)}")
    say(f"confirmed as old: {told(restore(with_credentials, PASSWORD, restoreUnverifiableBackup='true'))}\n  data: {data(app)}")
    both = restore(with_credentials, PASSWORD, restoreUnverifiableBackup="true", removeUnreadableCredentials="true")
    say(f"both confirmed: {told(both)}\n  data: {data(app)}")


def topic_screen(app):
    plain, with_credentials = backups_of_the_earlier_version(app, earlier_server(app))
    with_demo_data(app)
    new = make_backup()
    files = {"new": new, "changed": flipped(new, len(new) // 2), "newer": header_with(new, 16, b"\x02"),
             "old": plain, "oldWithCredentials": with_credentials}
    for name, content in files.items():
        with open(f"{app.folder}/{name}.zip", "wb") as file:
            file.write(content)
    change_the_data(app)
    tl.in_a_browser("backups-screen.mjs", None, "screen", password=PASSWORD, wrong=WRONG, page="/settings/system/database",
                    files={name: f"{app.folder}/{name}.zip" for name in files})
    say(f"the data at the end: {data(app)}")


def topic_docs(app):
    for page in ("docs/settings/databasemanagement.md", "docs/security.md", "docs/Installation/server.md"):
        with open(f"{REPO}/{page}") as text:
            content = text.read()
        if page.startswith("docs/settings"):
            say(f"== {page}\n{content}")
            continue
        found = [line for line in content.splitlines() if re.search("backup|restore", line, re.I)]
        say(f"== {page}, the lines about backups\n" + ("\n".join(found) or "(none)"))


TOPICS = {"unchanged": topic_unchanged, "changed": topic_changed, "old": topic_old, "screen": topic_screen,
          "docs": topic_docs}
tl.run_topic(TOPICS, TOPIC, __doc__)
