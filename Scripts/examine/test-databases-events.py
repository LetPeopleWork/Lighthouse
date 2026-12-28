"""Turns what test-databases-recorder.cs wrote down into plain lines. It judges nothing.

Usage: test-databases-events.py names|migrations <events file>
"""
import collections
import re
import sys

view, path = sys.argv[1:]
opened = collections.defaultdict(dict)
spans = {}
migrations = collections.defaultdict(list)
for line in open(path, encoding="utf-8"):
    what, moment, class_name, test, *details = line.rstrip("\n").split("\t")
    if what == "run":
        continue
    kind, database = details[:2]
    who = (class_name, test)
    if what == "open":
        # The server itself and the template belong to nobody.
        if database != "postgres" and not database.startswith("template_"):
            opened[kind].setdefault(who, {})[database] = True
            first, _ = spans.get((kind, who), (int(moment), 0))
            spans[(kind, who)] = (first, int(moment))
    else:
        migrations[(kind, database, who)].append((what, details[2]))


def most_at_the_same_moment(kind):
    changes = []
    for (of_kind, who), (first, last) in spans.items():
        if of_kind == kind and who[1]:
            changes += [(first, 1), (last, -1)]
    now = most = 0
    for _, change in sorted(changes, key=lambda each: (each[0], -each[1])):
        now += change
        most = max(most, now)
    return most


def show_names():
    for kind in sorted(opened, reverse=True):
        tests = {who: names for who, names in opened[kind].items() if who[1]}
        users = collections.defaultdict(list)
        for who, names in tests.items():
            for name in names:
                users[name].append(who)
        shared = {name: who for name, who in users.items() if len(who) > 1}
        print(f"{kind}: {len(tests)} tests opened a database, {len(users)} different databases; "
              f"up to {most_at_the_same_moment(kind)} tests were busy with theirs at the same time")
        print(f"  databases that more than one test opened: {len(shared)}")
        for name, who in shared.items():
            uses = sorted(spans[(kind, each)] for each in who)
            overlap = any(later[0] < earlier[1] for earlier, later in zip(uses, uses[1:]))
            print(f"    {name}: {len(who)} tests, {'some at the same time' if overlap else 'one after the other'}")
            for each in who:
                print(f"      {'.'.join(each)}")
        for (class_name, test), names in sorted(tests.items()):
            print(f"  {class_name}.{test}: {', '.join(names)}")
        in_a_host = set(opened[kind].get(("", ""), {}))
        if in_a_host & set(users):
            print(f"  databases of these tests that work inside a web host also opened, which does not say for which test: {len(in_a_host & set(users))}")
        outside = {name for who, names in opened[kind].items() if not who[1] for name in names} - set(users)
        if outside:
            print(f"  databases that no test opened, only a web host or the set-up of a class: {len(outside)}")


def show_migrations():
    for (kind, database, (class_name, test)), steps in sorted(migrations.items(), key=lambda each: (each[0][2], each[0][0])):
        ups = [name for what, name in steps if what == "up"]
        downs = [name for what, name in steps if what == "down"]
        if database.startswith("template_"):
            print(f"  (the template the other tests copy, {kind}: {len(ups)} migrations, asked for first by {class_name})")
            continue
        who = f"{class_name}.{test}" if test else f"{class_name}, once for the whole class"
        twice = len(ups) - len(set(ups))
        print(f"  {who}\n    on {kind}, database {database}: {len(ups)} migrations, from {ups[0] if ups else 'none'} to {ups[-1] if ups else 'none'}"
              f"; run twice: {twice}; undone: {len(downs)}")
    everyone = {who for kind in opened for who in opened[kind] if who[1]}
    themselves = {who for _, database, who in migrations if not database.startswith("template_") and who[1]}
    without = sorted({re.sub(r"\(.*", "", ".".join(who)) for who in everyone - themselves})
    print(f"  tests of this run that opened a database and ran no migration on it: {len(without)}")
    for who in without:
        print(f"    {who}")


show_names() if view == "names" else show_migrations()
