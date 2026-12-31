"""Changes the log level of a real Lighthouse that cannot write to its program folder, and prints what an admin sees.

Usage: log-level-show <topic>
  change      changes the level, then restarts on the same database; every level once
  configured  the level comes from the settings: taken over at the first start, and what a later setting still does
  new         a new installation without any level, and an address in the start-up output whatever level is saved
  docs        prints what the user pages say about the log level

Every topic uses its own folder and database, and removes them at the end.
"""
import json
import os
import re
import shutil
import subprocess
import sys
import tempfile
import time
import urllib.error
import urllib.request

REPO = sys.argv[1]
TOPIC = sys.argv[2] if len(sys.argv) > 2 else ""
BUILD = f"{REPO}/Lighthouse.Backend/Lighthouse.Backend/bin/Debug/net11.0/linux-x64"
URL = "http://localhost:18092"
LEVEL = f"{URL}/api/latest/logs/level"
SETTING = "Serilog__MinimumLevel__Default"
PAGES = ["docs/settings/logs.md", "docs/Installation/configuration.md"]


def say(text=""):
    print(text, flush=True)


def build(project, *options):
    built = subprocess.run(["dotnet", "build", f"{REPO}/Lighthouse.Backend/{project}", *options], capture_output=True, text=True)
    if built.returncode != 0:
        raise SystemExit(f"{project} does not build:\n{built.stdout[-3000:]}")


class Instance:
    def __init__(self):
        self.folder = tempfile.mkdtemp(prefix="log-level-show.")
        self.program = f"{self.folder}/program"
        self.output = f"{self.folder}/output.log"
        self.process = None
        shutil.copytree(BUILD, self.program, ignore=shutil.ignore_patterns("certs", "keys", "*.db*", "logs", "dev-keys"))
        self.allow_writing(False)

    def allow_writing(self, allowed):
        for place, _, files in os.walk(self.program):
            os.chmod(place, 0o755 if allowed else 0o555)
            for file in files:
                os.chmod(f"{place}/{file}", 0o755 if allowed else 0o555)

    def start(self, configured=None):
        say(f"\n--- Lighthouse starts, {SETTING}={configured}" if configured else f"\n--- Lighthouse starts, {SETTING} is not set")
        env = {name: value for name, value in os.environ.items() if not re.match(r"(ASPNETCORE|DOTNET_URLS|Kestrel|Serilog|URLS)", name)}
        env.update(ASPNETCORE_ENVIRONMENT="Production", Database__Provider="sqlite", Kestrel__Endpoints__Http__Url=URL,
                   Database__ConnectionString=f"Data Source={self.folder}/data/lighthouse.db",
                   Encryption__KeyStorePath=f"{self.folder}/keys", UsageData__CollectorBaseUrl="http://127.0.0.1:9",
                   Serilog__WriteTo__0__Args__path=f"{self.folder}/logs/log-.txt")
        if configured:
            env[SETTING] = configured
        with open(self.output, "w") as log:
            self.process = subprocess.Popen([f"{self.program}/Lighthouse"], cwd=self.program, env=env, stdout=log, stderr=log)
        for _ in range(180):
            if self.process.poll() is not None:
                break
            try:
                urllib.request.urlopen(LEVEL, timeout=2).read()
                # The saved level applies just after the address starts to answer.
                time.sleep(2)
                self.show_start()
                return
            except OSError:
                time.sleep(0.5)
        say("Lighthouse did not start. End of its output:")
        say(self.text()[-4000:])
        raise SystemExit(1)

    def text(self):
        with open(self.output, errors="replace") as log:
            return log.read()

    def show_start(self):
        address = re.search(r"Url\s+:\s+(http://\S+)", self.text())
        say(f"address in the start-up output: {address.group(1) if address else 'NONE'}")
        self.show_level()
        self.show_errors()

    def show_level(self):
        say(f"level now: {urllib.request.urlopen(LEVEL, timeout=10).read().decode()}")

    def show_errors(self):
        found = re.findall(r"^.* - (?:ERROR|FATAL) - .*(?:\n(?!\d\d:\d\d:\d\d ).*)?", self.text(), re.MULTILINE)
        say(f"error entries in the log since this start: {len(found)}")
        for entry in found:
            say(f"  {entry}")

    def change(self, level):
        request = urllib.request.Request(LEVEL, json.dumps({"level": level}).encode(), {"Content-Type": "application/json"})
        try:
            status = urllib.request.urlopen(request, timeout=10).status
        except urllib.error.HTTPError as refused:
            status = refused.code
        time.sleep(1)
        say(f"\n--- the admin changes the level to {level}: answered with status {status}")
        self.show_level()
        self.show_errors()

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
        self.allow_writing(True)
        shutil.rmtree(self.folder, ignore_errors=True)


def change(instance):
    instance.start()
    for level in ("Verbose", "Debug", "Information", "Warning", "Error", "Fatal"):
        instance.change(level)
        instance.stop()
        instance.start()


def configured(instance):
    say("A first start with a configured level, then without the setting, then with another one:")
    instance.start("Error")
    instance.stop()
    instance.start()
    instance.stop()
    instance.start("Information")
    say("\nThe admin picks a level while the setting still names another one:")
    instance.change("Debug")
    instance.stop()
    instance.start("Error")


def new(instance):
    instance.start()
    mentions = [name for name in ("appsettings.json", "appsettings.Development.json")
                if os.path.exists(f"{instance.program}/{name}")
                and "Default" in json.load(open(f"{instance.program}/{name}", encoding="utf-8-sig")).get("Serilog", {}).get("MinimumLevel", {})]
    say(f"shipped settings files that name a level: {mentions or 'none'}")


def docs():
    for page in PAGES:
        with open(f"{REPO}/{page}") as file:
            paragraphs = re.split(r"\n\s*\n", file.read())
        say(f"\n=== {page}")
        for paragraph in paragraphs:
            if re.search(r"log level|loglevel|MinimumLevel|\*Warning\*|\*Information\*", paragraph, re.IGNORECASE):
                say(paragraph + "\n")


topics = {"change": change, "configured": configured, "new": new}
if TOPIC == "docs":
    docs()
elif TOPIC in topics:
    # In this order: the program copies the two migration libraries from where they are built.
    for project in ("Lighthouse.Migrations.Sqlite", "Lighthouse.Migrations.Postgres", "Lighthouse.Backend"):
        build(project)
    # A first build compiles the program before the libraries exist, and leaves them out until it is built again in full.
    with open(f"{BUILD}/Lighthouse.deps.json") as dependencies:
        complete = "Lighthouse.Migrations.Sqlite" in dependencies.read()
    if not complete:
        build("Lighthouse.Backend", "--no-incremental")
    shown = Instance()
    try:
        say(f"The program folder is read-only: writing to it is {'possible' if os.access(shown.program, os.W_OK) else 'refused'}")
        topics[TOPIC](shown)
    finally:
        shown.remove()
else:
    raise SystemExit(__doc__)
