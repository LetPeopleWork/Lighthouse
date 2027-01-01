"""Shows what a real, throwaway Lighthouse does with Kanban as Code cards that lie in a folder of the machine it runs on.

Usage: card-folders-show <topic>
  allow        the list of allowed folders in the settings: empty, entries added, added again and removed, what is refused, what
               becomes of spaces, quotes and '..', an entry whose folder is gone, and the list while it loads and when it cannot be loaded
  connect      the form of a connection step by step: no folder allowed yet, choosing one and a path inside it, saving, opening it
               again, a new name, typing beside an allowed folder inside another one, and the fields while the list loads and fails
  follow       the workflow picker and a unit; then a card is edited, added and deleted without a commit; a folder without git
  refused      every reason a folder cannot be read, when it is entered (one of them takes a minute)
  failures     a folder that worked can no longer be read: items, numbers and refresh history before and after, per reason
  outside      links and '..' that lead out of the allowed folder, an allowed folder that is a link itself, and an allowed folder
               that is removed
  same-cards   one set of files read from a folder and over https, side by side, with files among them that are no good cards
  untouched    every file of a folder before and after it was connected, offered and refreshed: content, size, rights and times
  who          sign-in on: what a System Admin, the admin of a unit and somebody without rights see and may do with the list
  hidden       the setting Preview__KanbanAsCode off: the trackers offered, the list of allowed folders without and with an entry

It builds the checked-out version, runs it the way a release runs, on its own port with its own database, and removes
everything at the end. The cards lie in a new folder of the machine's folder for temporary files. Every card and name is made up.
All days are days in UTC. It prints what was done and what was seen, and judges nothing.
"""
import hashlib
import json
import os
import shutil
import stat
import subprocess
import sys
import tempfile
import time

import throwaway_lighthouse as tl
from card_host import CardHost, card, workflow, write_files
from cards_in_lighthouse import (BROKEN_WORKFLOW, CONNECTIONS, CREATE, EDIT, LISTED, NAME, ONE, STORIES, STORY_STATES, TEST, TRACKERS, WORKED_OUT, Cards,
                                 day_ago, in_words, moves, option, stories, story, worked_out_cards)
from throwaway_lighthouse import ask, in_a_browser, say

REPO = sys.argv[1]
TOPIC = sys.argv[2] if len(sys.argv) > 2 else ""
tl.configure(REPO, 5331, "card-folders-show")
HOST_PORT = 5332  # and the two after it

FOLDER, KEY = "Folder", "kanbanascode.folder"
CONNECTIONS_PAGE = "/settings/system/connections"
ALLOWED = "query AllowedCardFolders { allowedCardFolders }"
ADD = "mutation AddAllowedCardFolder($folder: String!) { addAllowedCardFolder(folder: $folder) { folders refusal { message } } }"
REMOVE = "mutation RemoveAllowedCardFolder($folder: String!) { removeAllowedCardFolder(folder: $folder) { folders refusal { message } } }"
CHECK = "mutation CheckConnection($connection: ConnectionToCheck!) { checkConnection(connection: $connection) { code message } }"
NAMES = """query Names($unit: Int!, $from: LocalDate!, $to: LocalDate!) { unit(level: 1, number: $unit) {
  flowMetrics(from: $from, to: $to) { throughput { items { referenceId name } } } flowMetricsOn(day: $to) { itemsInProgress { referenceId name } } } }"""
NO_RIGHTS = 0o000


class Disk:
    """The folders of one run. Whatever rights a topic takes away, all of it can be removed at the end."""

    def __init__(self):
        self.path = os.path.realpath(tempfile.mkdtemp(prefix="cards-on-disk."))

    def at(self, path):
        return f"{self.path}/{path}"

    def write(self, path, files):
        os.makedirs(self.at(path), exist_ok=True)
        write_files(self.at(path), files)
        return self.at(path)

    def link(self, path, target):
        os.symlink(target, self.at(path))
        return self.at(path)

    def remove(self):
        for folder, folders, _ in os.walk(self.path):
            for name in folders:
                if not os.path.islink(f"{folder}/{name}"):
                    os.chmod(f"{folder}/{name}", 0o700)
        shutil.rmtree(self.path)


def from_folder(path):
    return {"signInMethod": KEY, "options": [option("Folder", path)]}


class Folders(Cards):
    """A Lighthouse whose connections read folders of this machine."""

    def __init__(self, app, disk, host=None):
        super().__init__(app, TOPIC, host)
        self.disk = disk
        say(f"The folders of this run lie in {disk.path}. Lighthouse runs as the same user as this command, who is not root.")

    def allow(self, *folders):
        for folder in folders:
            answer = self.gql(ADD, folder=folder)["addAllowedCardFolder"]
            if answer["refusal"]:
                raise SystemExit(f"allowing {folder} was refused: {answer['refusal']['message']}")
            say(f"  {folder} was allowed, through the API.")

    def allowed(self):
        return self.gql(ALLOWED)["allowedCardFolders"]

    def connect_folder(self, path, name="Shop cards"):
        made = self.create(name, path, **from_folder(path))
        say(f"  A connection '{name}' to the folder {path} was created, through the API.")
        return made

    def check_folder(self, path):
        say(f"  The check of a connection to {path!r} says: {self.check(**from_folder(path))}")

    def stored(self, connection):
        held = self.gql(ONE, id=connection)["connection"]
        say(f"  stored: name {held['name']!r}, sign-in {held['signIn']['method']}, " + ", ".join(f"{one['key']}: {one['value']!r}" for one in held["options"]))
        return held

    def form(self, what, allowed, inside=""):
        return ["checkNewConnection", {"what": what, "type": NAME, "method": FOLDER, "folder": {"allowed": allowed, "inside": inside}}]

    def failing_refresh(self, unit, before):
        since = self.size_of_the_log()
        self.refresh(unit)
        self.reason_of_the_failure(since)
        return self.show_against(before, unit)

    def picker(self, unit):
        self.screen(["goto", {"path": f"/levels/1/units/{unit}/settings"}], ["openBoards", {"tracker": "Kanban as Code"}], ["wait", {"seconds": 2}], ["pickerText"])


def new_form(*steps):
    """The steps that lead to the empty form of a new connection with Folder chosen, and then the given ones."""
    return [["goto", {"path": f"{CONNECTIONS_PAGE}/new"}], ["type", {"tracker": NAME}], ["signIn", {"method": FOLDER}], *steps]


def edit_form(connection):
    return ["goto", {"path": f"{CONNECTIONS_PAGE}/{connection}/edit"}]


def topic_allow(at):
    disk = at.disk
    repos, other, spaced, going = (disk.write(name, stories(**worked_out_cards())) for name in ("repos", "other/cards", "with a space", "on a drive"))
    file, closed = f"{disk.write('files', {'note.txt': 'A note.'})}/note.txt", disk.write("closed", {"workflow.md": "x"})
    os.chmod(closed, NO_RIGHTS)

    say("\n== 1. The empty list, and entries added in the app")
    at.screen(["openAllowedFolders", {"what": "before anything was entered"}], ["picture", {"name": "1-empty"}],
              ["allowFolder", {"folder": repos}], ["allowFolder", {"folder": other}], ["picture", {"name": "2-two-entries"}])
    say("\n== 2. An entry that is there already, entered again in several ways")
    at.screen(["openAllowedFolders", {"what": "opened again"}], ["allowFolder", {"folder": repos}], ["allowFolder", {"folder": f"{repos}/"}],
              ["allowFolder", {"folder": f"{other}/../../repos"}])
    say("\n== 3. Spaces and quotes around a path, and a path with a space in it")
    at.screen(["openAllowedFolders", {"what": "opened again"}], ["removeAllowedFolder", {"folder": repos}], ["allowFolder", {"folder": f"   {repos}  "}],
              ["removeAllowedFolder", {"folder": repos}], ["allowFolder", {"folder": f'"{repos}"'}], ["allowFolder", {"folder": spaced}])
    say("\n== 4. What is refused")
    say(f"  {file} is a file; {closed} is there, and nobody has a right to read it")
    at.screen(["openAllowedFolders", {"what": "opened again"}], ["allowFolder", {"folder": "repos/cards"}], ["picture", {"name": "3-refused"}], ["allowFolder", {"folder": "~/cards"}],
              ["allowFolder", {"folder": "C:\\cards"}], ["allowFolder", {"folder": disk.at("nothing-here")}], ["allowFolder", {"folder": file}],
              ["allowFolder", {"folder": closed}], ["allowFolder", {"folder": disk.at("x" * 300)}])
    say("  Then a folder that can be read:")
    at.screen(["openAllowedFolders", {"what": "opened again"}], ["allowFolder", {"folder": "repos/cards"}], ["allowFolder", {"folder": going}])
    say(f"\n== 5. {going} disappears, as if its drive were gone. Another folder is added, and then others are removed")
    os.rename(going, disk.at("taken-away"))
    at.screen(["openAllowedFolders", {"what": "with the folder gone"}], ["allowFolder", {"folder": disk.write("one-more", {"a.md": "x"})}],
              ["removeAllowedFolder", {"folder": spaced}], ["removeAllowedFolder", {"folder": going}])
    say("\n== 6. Lighthouse is restarted")
    at.offer(True)
    at.screen(["openAllowedFolders", {"what": "after the restart"}])
    say(f"  over GraphQL: {at.allowed()}")
    say("\n== 7. The list while it is on its way, and when it cannot be loaded")
    at.screen(["disturb", {"word": "AllowedCardFolders", "how": "delay", "seconds": 20}], ["gotoNow", {"path": CONNECTIONS_PAGE}],
              ["showAllowedFolders", {"what": "while the answer is held back"}], ["picture", {"name": "4-loading"}])
    at.screen(["disturb", {"word": "AllowedCardFolders", "how": "fail"}], ["goto", {"path": CONNECTIONS_PAGE}], ["wait", {"seconds": 12}],
              ["showAllowedFolders", {"what": "when the server answers with an error"}], ["picture", {"name": "5-failed"}], ["mend"], ["retry"],
              ["showAllowedFolders", {"what": "after Retry, with the server well again"}])


def topic_connect(at):
    disk = at.disk
    repos = disk.write("repos", {f"shop/{path}": text for path, text in stories(**worked_out_cards()).items()})
    nested, other = f"{repos}/shop", disk.write("other", stories(SHOP_1=card("SHOP-1", "In the other folder", moves(("build", 2)))))
    say(f"On the disk: {repos}/shop/{STORIES} and {other}/{STORIES}, each with cards below it. Nothing is allowed yet.")

    say("\n== 1. The ways to reach the cards, and the form with Folder chosen while no folder is allowed")
    at.screen(["fieldsPerSignIn", {"type": NAME}])
    at.screen(*new_form(["folderFields", {"form": "new", "what": "no folder allowed yet"}], ["picture", {"name": "1-none-allowed"}], ["followManageLink", {"form": "new"}],
                        ["allowFolder", {"folder": repos}], ["allowFolder", {"folder": other}]))

    say("\n== 2. The same form with two folders allowed")
    at.screen(*new_form(["folderFields", {"form": "new", "what": "nothing chosen yet"}], ["offeredFolders", {"form": "new"}],
                        ["chooseFolder", {"form": "new", "folder": repos}], ["folderFields", {"form": "new", "what": "a folder chosen"}],
                        ["enterInside", {"form": "new", "text": "shop"}], ["folderFields", {"form": "new", "what": "and a path inside it"}],
                        ["look", {"what": "the whole form: is a token or a branch asked for?", "whole": True}], ["picture", {"name": "2-filled-in"}]))
    say("\n== 3. Filled in, checked, saved and opened again after a reload")
    at.screen(["createThroughForm", {"type": NAME, "method": FOLDER, "folder": {"allowed": repos, "inside": "shop"}, "name": "Shop cards"}],
              ["folderFields", {"form": "edit", "what": "of the stored connection"}], ["picture", {"name": "3-opened-again"}])
    connection = json.loads(at.rest(CONNECTIONS)["body"])[0]["id"]
    at.stored(connection)
    say(f"  workflow files it offers: {at.workflows_read_over(connection)}")

    say("\n== 4. Another name, entered in the form")
    at.screen(edit_form(connection), ["name", {"value": "Shop cards, renamed"}], ["save"], ["goto", {"path": CONNECTIONS_PAGE}], ["rows"],
              edit_form(connection), ["folderFields", {"form": "edit", "what": "after the new name"}])
    at.stored(connection)
    say("\n== 5. The folder is changed in the form, and then back")
    at.screen(edit_form(connection), ["chooseFolder", {"form": "edit", "folder": other}], ["enterInside", {"form": "edit", "text": ""}],
              ["folderFields", {"form": "edit", "what": "with the other folder"}], ["save"])
    at.stored(connection)
    at.screen(edit_form(connection), ["chooseFolder", {"form": "edit", "folder": repos}], ["enterInside", {"form": "edit", "text": "shop"}], ["save"])
    at.stored(connection)

    say(f"\n== 6. {nested} is allowed too, which lies inside {repos}. A path is typed that passes its name")
    at.allow(nested)
    at.screen(*new_form(["offeredFolders", {"form": "new"}], ["chooseFolder", {"form": "new", "folder": repos}], ["typeInside", {"form": "new", "text": "shop/stories"}],
                        ["folderFields", {"form": "new", "what": "after typing"}]))
    at.screen(edit_form(connection), ["folderFields", {"form": "edit", "what": "of the stored connection, whose path is now an allowed folder itself"}])

    say("\n== 7. The fields while the list of allowed folders is on its way, and when it cannot be loaded")
    at.screen(["disturb", {"word": "AllowedCardFolders", "how": "delay", "seconds": 20}], ["gotoNow", {"path": f"{CONNECTIONS_PAGE}/{connection}/edit"}], ["wait", {"seconds": 2}],
              ["folderFields", {"form": "edit", "what": "while the answer is held back"}], ["picture", {"name": "4-loading"}])
    at.screen(["disturb", {"word": "AllowedCardFolders", "how": "fail"}], edit_form(connection), ["wait", {"seconds": 12}],
              ["folderFields", {"form": "edit", "what": "when the server answers with an error"}], ["picture", {"name": "5-failed"}], ["mend"], ["retry"],
              ["folderFields", {"form": "edit", "what": "after Retry, with the server well again"}])

    say("\n== 8. Another name sent through the API, which says nothing about the folder; beside it the same for a connection with an https address")
    for made in (at.connect_folder(nested, "Folder"), at.connect("https://cards.localhost/shop", "Address")):
        held = at.stored(made)
        answer = at.rest(f"{CONNECTIONS}/{made}", "PUT", {"id": made, "name": "Options left out", "workTrackingSystem": "KanbanAsCode", "authenticationMethodKey": held["signIn"]["method"]})
        say(f"  REST, a new name without 'options': status {answer['status']}, {answer['body'][:300]}")
        held = at.stored(made)
        answer = at.gql(EDIT, id=made, edit={"name": "An empty list of options", "signInMethod": held["signIn"]["method"], "options": [], "version": held["version"]})
        say(f"  GraphQL, where the options cannot be left out, a new name with an empty list of them: {answer['editConnection']}")
        at.stored(made)
        at.screen(edit_form(made), ["look", {"what": "its form after that", "whole": True}])


def git(folder, *arguments):
    kept = {name: value for name, value in os.environ.items() if not name.startswith("GIT_")}
    person = {f"GIT_{role}_{what}": value for role in ("AUTHOR", "COMMITTER") for what, value in (("NAME", "Made Up"), ("EMAIL", "made-up@example.test"))}
    return subprocess.run(["git", *arguments], cwd=folder, capture_output=True, text=True, check=True,
                          env={**kept, **person, "GIT_CONFIG_NOSYSTEM": "1", "GIT_CONFIG_GLOBAL": "/dev/null"}).stdout.rstrip()


def topic_follow(at):
    disk = at.disk
    shop = disk.write("repos/shop", stories(**worked_out_cards()))
    git(shop, "init", "--quiet", "--initial-branch=main")
    git(shop, "add", "--all")
    git(shop, "commit", "--quiet", "--message", "The cards")
    say(f"{shop} is a git repository with one commit, which holds {STORIES} and the cards {', '.join(number for number, *_ in WORKED_OUT)}.")
    say("\n== 1. Everything is done in the app: a folder is allowed, a connection reads it, a unit picks a workflow")
    at.screen(["openAllowedFolders", {"what": "before"}], ["allowFolder", {"folder": disk.at("repos")}])
    at.screen(["createThroughForm", {"type": NAME, "method": FOLDER, "folder": {"allowed": disk.at("repos"), "inside": "shop"}, "name": "Shop cards"}])
    at.screen(["createUnit", {"connection": "Shop cards", "tracker": "Kanban as Code", "choice": "stories/workflow.md (SHOP)", "name": "Checkout"}])
    at.wait_for_quiet()
    unit = json.loads(at.rest("/api/latest/levels/1/units")["body"])[0]["id"]
    at.names[(1, unit)] = "Checkout"
    say("\n== 2. What the unit holds after the refresh that came with pressing Create")
    before = at.state_of(unit)
    at.show_state(before)
    at.screen(["goto", {"path": f"/levels/1/units/{unit}/metrics"}], ["wait", {"seconds": 4}], ["picture", {"name": "unit"}])

    def changed(what, files, show=True):
        nonlocal before
        say(f"\n== {what}")
        write_files(shop, files)
        say(f"  git calls this not committed: {', '.join(line.strip() for line in git(shop, 'status', '--short', '--untracked-files=all').splitlines())}; commits: {git(shop, 'rev-list', '--count', 'HEAD')}")
        at.refresh(unit)
        before = at.show_against(before, unit)

    changed("3. The card SHOP-5 gets another title and is done since today", {story("SHOP_5"): card("SHOP-5", "Search by name and brand", moves(("backlog", 20), ("build", 9), ("next", 7), ("build", 2), ("done", 0)))})
    changed("4. A new file, SHOP-9", {story("SHOP_9"): card("SHOP-9", "Written a moment ago", moves(("backlog", 3), ("build", 1)))})
    changed("5. The file of SHOP-2 is deleted", {story("SHOP_2"): None})
    say("\n== 6. A second workflow file is written beside the first one. The picker of the unit")
    write_files(shop, {"ideas/workflow.md": workflow("IDEA", "open, Open, doing"), "ideas/cards/IDEA-1.md": card("IDEA-1", "A new idea", moves(("open", 2)))})
    at.picker(unit)

    say("\n== 7. The same cards in a folder that never had git")
    plain = disk.write("repos/plain", stories(**worked_out_cards()))
    say(f"  In {plain}: {', '.join(sorted(os.listdir(plain)))}; folders called .git in it or above it: "
        f"{sum(os.path.exists(f'{folder}/.git') for folder in (plain, disk.at('repos'), disk.path, os.path.dirname(disk.path)))}")
    second = at.add_unit("Without git", at.connect_folder(plain, "Plain folder"))
    at.refresh(second)
    at.show_state(at.state_of(second))


def topic_refused(at):
    disk = at.disk
    one = stories(SHOP_1=card("SHOP-1", "Pay by card", moves(("build", 2))))
    repos = disk.write("repos", {"shop/" + path: text for path, text in one.items()})
    disk.write("private", one)
    disk.write("repos-old", one)
    os.chmod(disk.write("repos/closed", one), NO_RIGHTS)
    disk.link("repos/linked", disk.at("private"))
    disk.write("repos/no-workflow", {"README.md": "# A shop\n", "workflow.md": "How we work together, in prose.\n"})
    disk.write("repos/empty", {})
    disk.write("repos/broken", {**one, STORIES: BROKEN_WORKFLOW})
    os.chmod(disk.write("repos/partly-closed/stories/more", {"a.md": "x"}), NO_RIGHTS)
    disk.write("repos/partly-closed", one)
    at.allow(repos)
    say(f"Beside {repos} there are the folders 'private' and 'repos-old', which hold cards too and are not allowed.")

    say("\n== 1. The form of a new connection, with the allowed folder chosen and this typed behind it, after pressing Next")
    at.screen(at.form("a folder that is not there", repos, "nothing-here"),
              at.form("a file instead of a folder", repos, f"shop/{STORIES}"),
              at.form("a folder without the right to read it", repos, "closed"), ["picture", {"name": "1-no-right"}],
              at.form("a folder that is a link", repos, "linked"),
              at.form("a folder behind that link", repos, "linked/stories"),
              at.form("'..' to a folder that is not allowed", repos, "../private"),
              at.form("'..' to a folder whose name starts like the allowed one", repos, "../repos-old"),
              at.form("a folder whose only workflow.md is prose", repos, "no-workflow"),
              at.form("an empty folder", repos, "empty"),
              at.form("a workflow file whose state 'next' has no category", repos, "broken"),
              at.form("a folder with a folder below it that may not be read", repos, "partly-closed"),
              at.form("a name that is longer than the disk takes, which the disk answers with an error", repos, "x" * 300),
              at.form("for comparison, a good folder", repos, "shop"))
    say("\n== 2. What the form does not let a person enter, sent through the API")
    for path in ("repos/shop", "", disk.at("private"), disk.at("repos-old"), disk.path, "/", f"{repos}/shop/../../private"):
        at.check_folder(path)
    say(f"  connections stored after all of this: {[one['name'] for one in json.loads(at.rest(CONNECTIONS)['body'])]}")
    say(f"  saving one without a check, to the folder that is not allowed: {at.gql(CREATE, connection={'tracker': 'KANBAN_AS_CODE', 'name': 'Private', **from_folder(disk.at('private'))})['createConnection']}")

    say("\n== 3. A unit names a file, checked the way the settings of a unit check it (POST .../units/validate)")
    connection = at.connect_folder(f"{repos}/shop")
    for path in (STORIES, "features/workflow.md", f"{repos}/shop/{STORIES}", "../shop/stories/workflow.md", ""):
        answer = at.rest("/api/latest/levels/1/units/validate", "POST", at.unit_body("Typed", connection, path, LISTED, 1))
        said = json.loads(answer["body"])
        say(f"  {path!r}: status {answer['status']}, {said.get('message') or said.get('code') or answer['body'][:200]}")

    say("\n== 4. Too large, and too slow")
    line = "x" * 99 + "\n"
    large = "---\nid: BIG-1\ntitle: Large\nnote: |\n" + ("  " + line) * 9500 + "---\n"
    disk.write("repos/large", {**one, **{f"stories/cards/BIG-{number}.md": large for number in range(230)}})
    say(f"  'large' holds 230 cards whose headers have {len(large):,} characters each, together {230 * len(large):,}")
    at.screen(at.form("the folder 'large'", repos, "large"))
    shutil.rmtree(f"{repos}/large")
    os.mkfifo(f"{disk.write('repos/slow', one)}/stories/cards/SHOP-2.md")
    say("  In 'slow' the file SHOP-2.md is a pipe into which nobody writes, so whoever reads it waits for ever, as on a drive that hangs")
    started = time.monotonic()
    at.screen(at.form("the folder 'slow'", repos, "slow"))
    say(f"  that took {time.monotonic() - started:.0f} seconds, the start of the browser included")


def topic_failures(at):
    disk = at.disk
    good = stories(**worked_out_cards())
    repos, shop = disk.at("repos"), disk.write("repos/shop", good)
    at.allow(repos)
    unit = at.add_unit("Checkout", at.connect_folder(shop))
    at.refresh(unit)
    before = at.state_of(unit)
    say("\n== Before: the items and numbers after a good refresh")
    at.show_state(before)
    write_files(shop, {story("SHOP_2"): None, story("SHOP_9"): card("SHOP-9", "Written after the first refresh", moves(("build", 1)))})
    say("\nAfter that refresh the file of SHOP-2 was deleted and SHOP-9 was added. A refresh that worked would show both.")
    away = disk.at("taken-away")

    def fails(what, spoil, repair):
        say(f"\n== {what}")
        spoil()
        at.failing_refresh(unit, before)
        repair()

    def replaced_by_a_link():
        os.rename(shop, away)
        os.symlink(away, shop)

    def back_from_the_link():
        os.remove(shop)
        os.rename(away, shop)

    fails(f"The folder is gone: {shop}", lambda: os.rename(shop, away), lambda: os.rename(away, shop))
    fails("The whole allowed folder is gone, as when a drive is not connected", lambda: os.rename(repos, away), lambda: os.rename(away, repos))
    fails("The folder is there and empty, as when a drive is not mounted", lambda: (os.rename(shop, away), os.mkdir(shop)), lambda: (os.rmdir(shop), os.rename(away, shop)))
    fails("Lighthouse has no right to read the folder", lambda: os.chmod(shop, NO_RIGHTS), lambda: os.chmod(shop, 0o755))
    fails("Lighthouse has no right to read the folder 'stories/cards' below it", lambda: os.chmod(f"{shop}/stories/cards", NO_RIGHTS), lambda: os.chmod(f"{shop}/stories/cards", 0o755))
    fails("A link to the same cards, in another folder, takes the place of the folder", replaced_by_a_link, back_from_the_link)
    fails("The folder is no longer allowed", lambda: say(f"  The list after removing it: {at.gql(REMOVE, folder=repos)['removeAllowedCardFolder']['folders']}"), lambda: at.allow(repos))
    fails("The workflow file that the unit names is gone, and there is no other one", lambda: os.remove(f"{shop}/{STORIES}"), lambda: write_files(shop, {STORIES: good[STORIES]}))
    fails("The workflow file that the unit names is gone, and there is another one", lambda: os.renames(f"{shop}/stories", f"{shop}/moved"), lambda: os.renames(f"{shop}/moved", f"{shop}/stories"))
    fails("All cards are gone, and the workflow file is still there", lambda: os.rename(f"{shop}/stories/cards", away), lambda: os.rename(away, f"{shop}/stories/cards"))

    say("\n== The refresh history on the screen, with all of this in it")
    at.screen(["refreshHistory", {"unit": "Checkout"}], ["picture", {"name": "refresh-history"}])

    say("\n== One card only: nobody may read the file of SHOP-3, and SHOP-7 gets another title. The other changes are still there")
    os.chmod(f"{shop}/{story('SHOP_3')}", NO_RIGHTS)
    write_files(shop, {story("SHOP_7"): card("SHOP-7", "Gift wrapping in two colours", moves(("backlog", 20), ("next", 3)))})
    at.refresh(unit)
    at.show_against(before, unit)
    at.screen(["refreshHistory", {"unit": "Checkout"}])
    say("\n== Everything is repaired")
    os.chmod(f"{shop}/{story('SHOP_3')}", 0o644)
    at.refresh(unit)
    at.show_against(before, unit)
    at.screen(["refreshHistory", {"unit": "Checkout"}])


OUTSIDE = "OUTSIDE-MARKER-4711"


def topic_outside(at):
    disk = at.disk
    repos, shop = disk.at("repos"), disk.write("repos/shop", stories(**worked_out_cards()))
    outside = disk.write("outside", {STORIES: workflow("OUT", *STORY_STATES), "stories/cards/SHOP-50.md": card("SHOP-50", f"{OUTSIDE} one", moves(("build", 2))),
                                     "stories/cards/SHOP-51.md": card("SHOP-51", f"{OUTSIDE} two", moves(("build", 2)))})
    at.allow(repos)
    say(f"{repos} is allowed. {outside} is not; every card in it has {OUTSIDE} in its title.")
    connection = at.connect_folder(shop)
    unit = at.add_unit("Checkout", connection)
    at.refresh(unit)
    before = at.state_of(unit)
    at.show_state(before)

    def after(what):
        nonlocal before
        say(f"\n== {what}")
        at.refresh(unit)
        before = at.show_against(before, unit)
        at.screen(["refreshHistory", {"unit": "Checkout"}])

    disk.link("repos/shop/stories/cards/more", f"{outside}/stories/cards")
    disk.link("repos/shop/linked-stories", f"{outside}/stories")
    after("1. Two links to folders outside: one among the cards (stories/cards/more), one beside 'stories' (linked-stories), which has a workflow file of its own")
    say(f"  workflow files the connection offers: {at.workflows_read_over(connection)}")
    disk.link("repos/shop/stories/cards/SHOP-50.md", f"{outside}/stories/cards/SHOP-50.md")
    after("2. A link to a file outside among the cards: SHOP-50.md")
    os.remove(f"{shop}/{story('SHOP_1')}")
    disk.link(f"repos/shop/{story('SHOP_1')}", f"{outside}/stories/cards/SHOP-51.md")
    after("3. The file of SHOP-1, which the unit holds already, is replaced by a link to a file outside")
    for name in ("SHOP-50.md", "SHOP-1.md", "more"):
        os.remove(f"{shop}/stories/cards/{name}")
    write_files(shop, {story("SHOP_1"): worked_out_cards()["SHOP_1"]})
    after("4. The links among the cards are gone again, and SHOP-1 is a file as before")

    say("\n== 5. The path of a connection that leads out, entered in the form")
    disk.link("repos/way-out", disk.path)
    os.makedirs(f"{repos}/group")
    disk.link("repos/group/inner", outside)
    at.screen(at.form("a link to the folder outside", repos, "group/inner"), at.form("a folder behind a link on the way", repos, "way-out/outside"),
              at.form("'..' to the folder outside", repos, "../outside"), at.form("'..' through a folder that is not there", repos, "nowhere/../../outside"),
              at.form("'..' back through the link", repos, "way-out/../shop"), at.form("'..' that stays inside", repos, "group/../shop"))

    say("\n== 6. The allowed folder is a link itself")
    current = disk.link("current", disk.write("drive", stories(SHOP_60=card("SHOP-60", "On the linked drive", moves(("build", 2))))))
    say(f"  {current} is a link to {os.readlink(current)}")
    at.screen(["openAllowedFolders", {"what": "before"}], ["allowFolder", {"folder": current}])
    drive = at.add_unit("On a drive", at.connect_folder(current, "Linked drive"))
    at.refresh(drive)
    say(f"  its items: {at.items(drive)}")

    say("\n== 7. The allowed folder is removed in the settings while a unit reads from it")
    write_files(shop, {story("SHOP_9"): card("SHOP-9", "Written after the last good refresh", moves(("build", 1)))})
    at.screen(["openAllowedFolders", {"what": "before"}], ["removeAllowedFolder", {"folder": repos}])
    at.failing_refresh(unit, before)
    at.screen(edit_form(connection), ["folderFields", {"form": "edit", "what": "of the stored connection"}], ["offeredFolders", {"form": "edit"}], ["picture", {"name": "no-longer-allowed"}])
    say(f"  the test of the stored connection says: {at.gql(TEST, id=connection)['testConnection']}")
    at.picker(unit)
    say("\n== 8. It is allowed again")
    at.allow(repos)
    at.refresh(unit)
    at.show_against(before, unit)

    say("\n== 9. The names of the items, as the API and the Metrics page of the unit give them")
    named = at.gql(NAMES, unit=unit, **{"from": day_ago(29), "to": day_ago(0)})["unit"]
    say("  " + ", ".join(f"{item['referenceId']} {item['name']}" for item in named["flowMetrics"]["throughput"]["items"] + named["flowMetricsOn"]["itemsInProgress"]))
    at.screen(["goto", {"path": f"/levels/1/units/{unit}/metrics"}], ["wait", {"seconds": 4}], ["picture", {"name": "unit"}])

    say("\n== 10. The title of the cards outside, searched in everything Lighthouse answered, showed, stored and logged")
    places = {"every answer and every page looked at": [at.captured], "what the server printed": [f"{at.app.folder}/app.log"],
              "the log files": [f"{at.app.run}/logs/{name}" for name in os.listdir(f"{at.app.run}/logs")],
              "the database": [f"{at.app.folder}/{name}" for name in os.listdir(at.app.folder) if name.startswith("lighthouse.db")]}
    for place, files in places.items():
        text = b"".join(open(path, "rb").read() for path in files)
        say(f"  {place}: {len(files)} file(s), {len(text):,} bytes; {OUTSIDE} found {text.count(OUTSIDE.encode())} times; "
            f"for comparison, 'Pay by card', the title of SHOP-1: {text.count(b'Pay by card')} times")


def whole_items(at, unit):
    """Every stored value of the items of a unit, without the numbers that name the row and its unit."""
    names = [column[1] for column in at.app.sql('PRAGMA table_info("WorkItems")')]
    rows = [dict(zip(names, row)) for row in at.app.sql('SELECT * FROM "WorkItems" WHERE "TeamId"=?', (unit,))]
    for row in rows:
        row["moves"] = at.app.sql('SELECT "FromState", "ToState", "TransitionedAt" FROM "WorkItemStateTransitions" WHERE "WorkItemId"=? ORDER BY "TransitionedAt", "Id"', (row["Id"],))
    return {row["ReferenceId"]: {name: value for name, value in row.items() if name not in ("Id", "TeamId")} for row in rows}


def topic_same_cards(at):
    good = {**worked_out_cards(), "SHOP_3": card("SHOP-3", "Pay by invoice", moves(("backlog", 20), ("build", 15), ("done", 10), ("build", 4)), type="Bug", parent="FEAT-7", labels="[pay, later]"),
            "SHOP_14": card("SHOP-14", "Größe & „Maß“ 数", moves(("build", 2))), "SHOP_15": card("SHOP-15", "Written on Windows", moves(("build", 2))).replace("\n", "\r\n")}
    odd = {story("SHOP_20"): card("SHOP-20", "Status and last move differ", moves(("build", 2)), status="next"),
           story("SHOP_21"): card("SHOP-21", None, moves(("build", 2))),
           story("SHOP_22"): card("SHOP-22", "Without any move", [], status="build"),
           "stories/cards/SHOP-23.md": card("SHOP-23", "Twice", moves(("build", 1))), "stories/cards/SHOP-23-copy.md": card("SHOP-23", "Twice", moves(("build", 1))),
           "stories/cards/.SHOP-24.md": card("SHOP-24", "A hidden file", moves(("build", 1))), "stories/cards/SHOP-25.txt": card("SHOP-25", "No Markdown file", moves(("build", 1))),
           "stories/cards/below/SHOP-26.md": card("SHOP-26", "In a folder below", moves(("build", 1))), "stories/cards/SHOP-27.md": card("SHOP-27", "Over 1 MB", moves(("build", 1)), text="x" * 1_100_000),
           "stories/cards/SHOP-28.md": b"---\nid: SHOP-28\ntitle: \xff\xfe broken letters\nstatus: build\n---\n", "stories/cards/draft.md": "Just an idea.\n"}
    files = {**stories(**good), **odd}
    files[STORIES] = files[STORIES].replace("states:", "sources:\n  - { branch: kanban }\nstates:", 1)
    shop = at.host.add("shop", files, branch="kanban")
    folder = at.disk.write("repos/shop", files)
    at.allow(at.disk.at("repos"))
    say(f"The same {len(files)} files, in a git repository and in {folder}, which has no git. The workflow file names the branch 'kanban' as the place of its cards:")
    for line in files[STORIES].splitlines()[:5]:
        say(f"    {line}")
    say(f"  {len(good)} good cards: {', '.join(name.replace('_', '-') for name in good)}. SHOP-3 has a type, a parent and labels, SHOP-14 has special letters in its title, SHOP-15 has the line ends of Windows.")
    say("  Beside them: SHOP-20 with a status that is not its last move, SHOP-21 without a title, SHOP-22 without moves, SHOP-23 twice, .SHOP-24.md (a hidden file), SHOP-25.txt, "
        "SHOP-26 in a folder below the cards, SHOP-27 over 1 MB, SHOP-28 with letters that are no UTF-8, and draft.md without a header.")
    units = {"folder": at.add_unit("Reads the folder", at.connect_folder(folder, "Folder")),
             "https": at.add_unit("Reads over https", at.connect(shop.address, "Https", branch="kanban"))}

    def side_by_side(what):
        say(f"\n== {what}")
        for unit in units.values():
            at.refresh(unit)
        listed = {way: at.items(unit) for way, unit in units.items()}
        whole = {way: whole_items(at, unit) for way, unit in units.items()}
        numbers = {way: at.numbers(unit) for way, unit in units.items()}
        for number in sorted(listed["folder"].keys() | listed["https"].keys(), key=lambda one: int(one.rpartition("-")[2])):
            for way in units:
                extra = whole[way].get(number, {})
                say(f"  {number:7} {way:6} | {listed[way].get(number, '(no item)')} | type {extra.get('Type') or '-'} | parent {extra.get('ParentReferenceId') or '-'} | labels {extra.get('Tags') or '-'}")
            one, other = (whole[way].get(number, {}) for way in units)
            differing = [f"{name}: {one.get(name)!r} / {other.get(name)!r}" for name in sorted(one.keys() | other.keys()) if one.get(name) != other.get(name)]
            say(f"          stored values that differ, of {len(one)}: {'; '.join(differing) or 'none'}")
        for name in numbers["folder"]:
            first, second = (in_words(numbers[way][name]) for way in units)
            say(f"  {name}: {first if first == second else f'DIFFERENT, folder {first}, https {second}'}")
        at.screen(["refreshHistory", {"unit": "Reads the folder"}], ["refreshHistory", {"unit": "Reads over https"}])

    side_by_side("1. Both units after a refresh")
    change = {story("SHOP_2"): None, story("SHOP_6"): "No header any more.\n", "stories/cards/draft.md": None, story("SHOP_7"): card("SHOP-7", "Gift wrapping in two colours", moves(("backlog", 20), ("next", 3)))}
    shop.commit(change)
    write_files(folder, change)
    side_by_side("2. In both, SHOP-2 and draft.md are deleted, SHOP-6 loses its header and SHOP-7 gets another title. SHOP-6.md, SHOP-27.md and SHOP-28.md now do not say which card they are")
    change = {story("SHOP_6"): worked_out_cards()["SHOP_6"], story("SHOP_27"): None, story("SHOP_28"): None}
    shop.commit(change)
    write_files(folder, change)
    side_by_side("3. In both, SHOP-6 has its header again, and SHOP-27 and SHOP-28 are deleted, so that every file left says which card it is")


def picture_of(root):
    """Everything about every file and folder that somebody could change. Times are read last, because reading a file moves one of them."""
    found = {}
    for folder, folders, names in os.walk(root):
        for path in [folder] + [f"{folder}/{name}" for name in names] + [f"{folder}/{name}" for name in folders if os.path.islink(f"{folder}/{name}")]:
            content = os.readlink(path) if os.path.islink(path) else "" if os.path.isdir(path) else hashlib.sha256(open(path, "rb").read()).hexdigest()
            held = os.lstat(path)
            found[os.path.relpath(path, root)] = {"kind": stat.filemode(held.st_mode)[0], "content": content, "size": held.st_size, "rights": stat.filemode(held.st_mode), "owner": (held.st_uid, held.st_gid),
                                                  "changed": held.st_mtime_ns, "rights or name changed": held.st_ctime_ns, "file number": held.st_ino}
    return found


def topic_untouched(at):
    disk = at.disk
    shop = disk.write("repos/shop", {**stories(**worked_out_cards()), "notes.txt": "A note.", "stories/cards/draft.md": "Just an idea.\n", "pictures/shop.png": os.urandom(20_000)})
    git(shop, "init", "--quiet", "--initial-branch=main")
    git(shop, "add", "--all")
    git(shop, "commit", "--quiet", "--message", "The cards")
    write_files(shop, {story("SHOP_9"): card("SHOP-9", "Not committed", moves(("build", 1)))})
    disk.link("repos/shop/linked.md", "notes.txt")
    os.chmod(f"{shop}/{story('SHOP_4')}", 0o444)
    for folder, _, names in os.walk(shop):
        for path in [f"{folder}/{name}" for name in names]:
            os.utime(path, (1_700_000_000, 1_700_000_000), follow_symlinks=False)
    before = picture_of(disk.at("repos"))
    say(f"\n{disk.at('repos')} holds {len(before)} files and folders: cards, a workflow file, other files, a link, a file that is read-only, one that is not committed, and git's own files. "
        "Every file was given a time in the year 2023. When something was last read is not compared, because the machine notes that for every reader.")

    def compare(what):
        now = picture_of(disk.at("repos"))
        say(f"\n  {what}: {len(now)} files and folders")
        say(f"    gone: {sorted(before.keys() - now.keys()) or 'none'}; new: {sorted(now.keys() - before.keys()) or 'none'}")
        for name in next(iter(before.values())):
            differing = [path for path in before if path in now and before[path][name] != now[path][name]]
            say(f"    {name}: {'the same for all' if not differing else 'DIFFERENT for ' + ', '.join(differing)}")

    compare("Looked at again at once, before Lighthouse knows the folder")
    say("\n== The folder is allowed, checked, connected, offered in the picker and refreshed twice")
    at.screen(["openAllowedFolders", {"what": "before"}], ["allowFolder", {"folder": disk.at("repos")}], at.form("the folder", disk.at("repos"), "shop"))
    connection = at.connect_folder(shop)
    unit = at.add_unit("Checkout", connection)
    at.picker(unit)
    at.refresh(unit)
    at.refresh(unit)
    say(f"  the unit holds {len(at.items(unit))} items")
    compare("After all of that")
    say("\n== For comparison, this command changes one letter of notes.txt and keeps its time")
    write_files(shop, {"notes.txt": "A nota."})
    os.utime(f"{shop}/notes.txt", (1_700_000_000, 1_700_000_000))
    compare("After that")
    write_files(shop, {"notes.txt": "A note."})
    say("\n== The whole folder is made read-only, as a folder that Docker mounts with ':ro', and refreshed")
    places = [folder for folder, _, _ in os.walk(disk.at("repos"))]
    for folder in places:
        os.chmod(folder, 0o555)
    before = picture_of(disk.at("repos"))
    at.refresh(unit)
    compare("After that refresh")
    for folder in places:
        os.chmod(folder, 0o755)


def topic_who(app, disk):
    app.settings = {"Preview__KanbanAsCode": "true", "Lighthouse__TimeZone": "Etc/UTC", "UsageData__CollectorBaseUrl": "http://127.0.0.1:9"}
    instance = tl.Prepared(app, reports=False)
    shop, other = disk.write("repos/shop", stories(**worked_out_cards())), disk.write("other", stories())
    keys = {"Alex": instance.keys["Alex"], "Sam": instance.keys["Sam"], "nobody": None}
    say("The instance: the product's own demo data, sign-in on. Alex is System Admin, Sam has no rights yet.")
    say(f"On the disk: {shop} and {other}. {disk.at('nothing-here')} does not exist.")

    def gql(who, query, **variables):
        answer = ask(keys[who], "/api/graphql", "POST", {"query": query, "variables": variables})
        say(f"  {who}: {query.split('(')[0].split('{')[0].strip()} {json.dumps(variables)}\n    answered {answer['status']}: {answer['body'][:500]}")
        return answer

    def screen(who, *steps):
        say(f"  As {who}:")
        if in_a_browser("graphql-connections-screen.mjs", None, "steps", steps=steps, person=keys[who], noun="Workflow", env=tl.with_page_objects(app),
                        pictures=f"{REPO}/Scripts/examine/bin/pictures/card-folders-show/{TOPIC}"):
            raise SystemExit("THE TOPIC WAS NOT FINISHED: the browser stopped, see above.")

    def tries(who):
        gql(who, ALLOWED)
        answers = [gql(who, ADD, folder=folder)["body"] for folder in (other, disk.at("nothing-here"))]
        say(f"    the answers about a folder that exists and about one that does not: {'the same' if answers[0] == answers[1] else 'DIFFERENT'}")
        gql(who, REMOVE, folder=disk.at("repos"))
        gql(who, CHECK, connection={"tracker": "KANBAN_AS_CODE", **from_folder(shop)})

    say("\n== 1. Alex, the System Admin, in the app")
    screen("Alex", ["openAllowedFolders", {"what": "before"}], ["allowFolder", {"folder": disk.at("repos")}], ["allowFolder", {"folder": other}], ["removeAllowedFolder", {"folder": other}],
           ["createThroughForm", {"type": NAME, "method": FOLDER, "folder": {"allowed": disk.at("repos"), "inside": "shop"}, "name": "Shop cards"}])
    gql("Alex", ALLOWED)
    say("\n== 2. Sam, without any right: through the API, and the page with the list")
    tries("Sam")
    screen("Sam", ["openAllowedFolders", {"what": "the address typed in"}], ["everything", {"what": "that page"}], ["picture", {"name": "1-no-rights"}],
           ["goto", {"path": f"{CONNECTIONS_PAGE}/new"}], ["everything", {"what": "the form of a new connection"}])
    unit = min(instance.units[1])
    instance.let_write("Sam", 1, unit)
    say(f"\n== 3. Alex made Sam the admin of the unit '{instance.units[1][unit]}'; Sam is no System Admin")
    tries("Sam")
    screen("Sam", ["openAllowedFolders", {"what": "the address typed in"}], ["everything", {"what": "that page"}], ["picture", {"name": "2-admin-of-a-unit"}],
           ["goto", {"path": f"/levels/1/units/{unit}/settings"}], ["offeredConnections"])
    for what, answer in (("GraphQL, the connections Sam may choose", ask(keys["Sam"], "/api/graphql", "POST", {"query": "{ connectionChoices { id name tracker } }"})),
                         ("REST, the connections", ask(keys["Sam"], CONNECTIONS))):
        say(f"  {what}: status {answer['status']}; the path of the folder is in the answer: {'yes' if shop in answer['body'] else 'no'}; {answer['body'][:400]}")
    say("\n== 4. Nobody signed in")
    tries("nobody")
    say("\n== 5. The list afterwards, read by Alex")
    gql("Alex", ALLOWED)


def topic_hidden(at):
    shop = at.disk.write("repos/shop", stories(**worked_out_cards()))
    repos = at.disk.at("repos")

    def seen(what):
        at.screen(["whatTheTrackersAre"], ["openAllowedFolders", {"what": what}])
        say("  GraphQL, the trackers: " + ", ".join(one["tracker"] for one in at.gql(TRACKERS)["trackers"]))

    say("\n== 1. With the setting on and nothing allowed")
    seen("the setting on, an empty list")
    say("\n== 2. Restarted without the setting, and nothing allowed")
    at.offer(False)
    seen("the setting off, an empty list")
    at.screen(["goto", {"path": CONNECTIONS_PAGE}], ["everything", {"what": "the whole page"}], ["picture", {"name": "1-off-empty"}])
    say("\n== 3. Restarted with the setting. A folder is allowed, connected and read")
    at.offer(True)
    at.allow(repos)
    connection = at.connect_folder(shop)
    unit = at.add_unit("Checkout", connection)
    at.refresh(unit)
    say("\n== 4. Restarted without the setting again, with the entry, the connection and the unit there")
    at.offer(False)
    seen("the setting off, a list with an entry")
    at.screen(["openAllowedFolders", {"what": "once more"}], ["picture", {"name": "2-off-with-an-entry"}])
    at.check_folder(shop)
    say(f"  GraphQL, creating another connection: {at.gql(CREATE, connection={'tracker': 'KANBAN_AS_CODE', 'name': 'Another one', **from_folder(shop)})['createConnection']}")
    say("  The connection made before, in its form:")
    at.screen(edit_form(connection), ["folderFields", {"form": "edit", "what": "of the stored connection"}], ["name", {"value": "Shop cards, renamed"}], ["save"], ["goto", {"path": CONNECTIONS_PAGE}], ["rows"])
    at.stored(connection)
    before = at.state_of(unit)
    write_files(shop, {story("SHOP_9"): card("SHOP-9", "Written while it was hidden", moves(("build", 1)))})
    at.refresh(unit)
    at.show_against(before, unit)
    say("\n== 5. The entry is removed while the setting is off")
    at.screen(["openAllowedFolders", {"what": "before"}], ["removeAllowedFolder", {"folder": repos}], ["openAllowedFolders", {"what": "the page opened again"}])


WITH_A_GIT_HOST = {"same-cards"}
WITH_SIGN_IN = {"who"}


def on_a_disk(name, topic):
    def run(app):
        if os.geteuid() == 0:
            raise SystemExit("This command must not run as root: root may read everything, so a missing right could not be shown.")
        disk = Disk()
        host = CardHost(HOST_PORT) if name in WITH_A_GIT_HOST else None
        try:
            if name in WITH_SIGN_IN:
                topic(app, disk)
            else:
                topic(Folders(app, disk, host))
        finally:
            app.stop()
            if host:
                host.remove()
            disk.remove()
    return run


TOPICS = {name: on_a_disk(name, topic) for name, topic in
          [(name[len("topic_"):].replace("_", "-"), topic) for name, topic in globals().items() if name.startswith("topic_")]}
tl.run_topic(TOPICS, TOPIC, __doc__)
