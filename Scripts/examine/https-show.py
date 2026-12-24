"""Starts the real Lighthouse with different HTTPS settings and prints what an operator sees.

Usage: https-show <topic>
  new        a new install: no settings at all; an HTTPS address without a certificate; only HTTPS addresses
  own        an own certificate: with addresses, without any address, with a password
  broken     certificates that cannot be used: no file, not readable, not a certificate, wrong or missing password
  updated    installs of an earlier version: the old path without its file in several spellings, the old certificate
             still there, and an own certificate that replaces it
  sign-in    sign-in switched on, without and with a certificate: the log, and whether the session cookie needs HTTPS
  package    what the published package contains, and a start from it
  image      builds the Docker image, looks for certificates in it, runs it without and with a mounted certificate and
             with the settings of the Kubernetes chart (5 to 15 minutes)
  docs       prints the user pages about HTTPS and what other user pages say about it

Each start uses its own copy of the application and its own database, both removed at the end. Certificates are made
for the run; the certificate that earlier versions shipped is taken from the history of the repository.
"""
import base64
import json
import os
import re
import secrets
import shutil
import socket
import ssl
import subprocess
import sys
import tempfile
import time
import urllib.error
import urllib.request

REPO = sys.argv[1]
TOPIC = sys.argv[2] if len(sys.argv) > 2 else ""
BACKEND = f"{REPO}/Lighthouse.Backend/Lighthouse.Backend"
BUILD = f"{BACKEND}/bin/Debug/net11.0/linux-x64"
SHIPPED_IN = "81e783442"
PASSWORD = secrets.token_hex(12)
WRONG = secrets.token_hex(12)
HTTP = "http://localhost:18090"
HTTPS = "https://localhost:18490"
BOTH = {"Kestrel__Endpoints__Http__Url": HTTP, "Kestrel__Endpoints__Https__Url": HTTPS}
PAGES = ["docs/Installation/configuration.md", "docs/Installation/server.md", "docs/Installation/authentication.md", "README.md"]
OTHER_PAGES = ["docs/Installation/installation.md", "docs/Installation/kubernetes.md", "docs/Installation/standalone.md",
               "docs/security.md", "docs/compliance/cra-technical-file.md", "docs/compliance/cra-self-assessment.md"]
TOLD = re.compile(r"https|certificate|now listening|sign(ing)? in|overriding|\bUrl +:|- (ERROR|FATAL)|^FATAL", re.IGNORECASE)

work = tempfile.mkdtemp(prefix="lighthouse-show.")


def say(text=""):
    print(text, flush=True)


def run(*command, **options):
    return subprocess.run(command, check=True, capture_output=True, text=True, **options).stdout


def make_certificate(name, password="", with_key=True):
    path = f"{work}/{name}"
    run("openssl", "req", "-x509", "-newkey", "rsa:2048", "-nodes", "-keyout", f"{path}.key", "-out", f"{path}.crt",
        "-days", "2", "-subj", f"/CN={name.split('.')[0]}")
    source = ["-inkey", f"{path}.key"] if with_key else ["-nokeys"]
    run("openssl", "pkcs12", "-export", "-out", path, "-in", f"{path}.crt", *source, "-passout", f"pass:{password}")
    os.chmod(path, 0o644)
    return path


def fingerprint_of_file(path):
    return run("openssl", "x509", "-in", f"{path}.crt", "-noout", "-fingerprint", "-sha256").strip().split("=")[1]


def shipped_certificate(target):
    os.makedirs(os.path.dirname(target), exist_ok=True)
    with open(target, "wb") as file:
        file.write(subprocess.run(["git", "-C", REPO, "show", f"{SHIPPED_IN}:Lighthouse.Backend/Lighthouse.Backend/certs/LighthouseCert.pfx"],
                                  check=True, capture_output=True).stdout)


def is_open(address):
    port = int(re.search(r":(\d+)$", address).group(1))
    with socket.socket() as probe:
        probe.settimeout(2)
        return probe.connect_ex(("127.0.0.1", port)) == 0


def answer(address):
    if not is_open(address):
        return "nothing listens there"
    trust_all = ssl._create_unverified_context()
    try:
        status = urllib.request.urlopen(f"{address}/api/latest/auth/mode", timeout=10, context=trust_all).status
    except urllib.error.HTTPError as refused:
        status = refused.code
    except OSError as failed:
        return f"open, but no answer: {failed}"
    if not address.startswith("https"):
        return f"answers with status {status}"
    port = int(address.rsplit(":", 1)[1])
    with socket.create_connection(("127.0.0.1", port), 5) as plain, trust_all.wrap_socket(plain, server_hostname="localhost") as secured:
        served = secured.getpeercert(binary_form=True)
    shown = subprocess.run(["openssl", "x509", "-inform", "DER", "-noout", "-subject", "-fingerprint", "-sha256"],
                           input=served, capture_output=True, check=True).stdout.decode().split("\n")
    return f"answers with status {status}, certificate {shown[0]}, {shown[1]}"


def copy_of_the_application():
    target = f"{work}/app"
    if not os.path.isdir(target):
        shutil.copytree(BUILD, target, ignore=shutil.ignore_patterns("certs", "keys", "*.db*", "logs", "dev-keys"))
    return target


def show_start(title, settings, ask=(HTTP, HTTPS), secret=None, app=None, problems=False):
    app = app or copy_of_the_application()
    say(f"\n=== {title}")
    for name, value in settings.items():
        say(f"    {name}={value}")
    if not settings:
        say("    (no settings)")
    taken = [address for address in ask if is_open(address)]
    if taken:
        say(f"  NOT RUN: another program already uses {', '.join(taken)}")
        return
    data = tempfile.mkdtemp(dir=work)
    clean = {name: value for name, value in os.environ.items() if not re.match(r"(ASPNETCORE|DOTNET_URLS|Kestrel|Certificate|URLS)", name)}
    env = dict(clean, ASPNETCORE_ENVIRONMENT="Production", Database__Provider="sqlite",
               Database__ConnectionString=f"Data Source={data}/lighthouse.db", Encryption__KeyStorePath=f"{data}/keys",
               UsageData__CollectorBaseUrl="http://127.0.0.1:9", **settings)
    log_path = f"{data}/output.log"
    command = [f"{app}/Lighthouse"] if os.path.exists(f"{app}/Lighthouse") else ["dotnet", f"{app}/Lighthouse.dll"]
    with open(log_path, "w") as log:
        process = subprocess.Popen(command, cwd=app, env=env, stdout=log, stderr=log)
    try:
        started = False
        for _ in range(180):
            if process.poll() is not None:
                break
            if "Now listening on" in open(log_path).read():
                started = True
                time.sleep(1.5)
                break
            time.sleep(0.5)
        if started:
            say("  Lighthouse runs.")
            for address in ask:
                say(f"  {address}: {answer(address)}")
            if problems:
                recent = json.loads(urllib.request.urlopen(f"{ask[0]}/api/latest/logs/problems", timeout=10).read())
                say(f"  List of recent problems: {[entry.get('message', entry) for entry in recent]}")
        else:
            say(f"  Lighthouse did not start. Exit code: {process.poll()}")
    finally:
        if process.poll() is None:
            process.terminate()
            try:
                process.wait(20)
            except subprocess.TimeoutExpired:
                process.kill()
                process.wait()
    output = open(log_path).read()
    say("  What the log says about it:")
    for line in output.splitlines():
        if TOLD.search(line):
            say(f"    {line.strip()[:400]}")
    if secret:
        say(f"  The password appears somewhere in the whole output: {secret in output}")


def new():
    show_start("A new install, exactly as it comes", {}, ask=("http://localhost:5000", "https://localhost:5001"))
    show_start("An HTTP and an HTTPS address, no certificate", BOTH)
    show_start("Only an HTTPS address, no certificate", {"ASPNETCORE_URLS": HTTPS}, ask=("http://localhost:5000", HTTPS))


def own():
    path = make_certificate("own.pfx", PASSWORD)
    say(f"The own certificate has the SHA-256 fingerprint {fingerprint_of_file(path)}")
    settings = {"Certificate__Path": path, "Certificate__Password": PASSWORD}
    show_start("An own certificate with a password, both addresses set", {**settings, **BOTH}, secret=PASSWORD)
    show_start("An own certificate and no address", settings, ask=("http://localhost:5000", "https://localhost:5001"), secret=PASSWORD)


def broken():
    path = make_certificate("own.pfx", PASSWORD)
    show_start("No file at the path", {"Certificate__Path": f"{work}/not-there.pfx", "Certificate__Password": WRONG, **BOTH}, secret=WRONG)
    show_start("A wrong password", {"Certificate__Path": path, "Certificate__Password": WRONG, **BOTH}, secret=WRONG)
    show_start("The file has a password, but none is configured", {"Certificate__Path": path, **BOTH})
    locked = shutil.copy(path, f"{work}/locked.pfx")
    os.chmod(locked, 0)
    show_start("A file this user may not read", {"Certificate__Path": locked, "Certificate__Password": PASSWORD, **BOTH}, secret=PASSWORD)
    with open(f"{work}/text.pfx", "w") as other:
        other.write("this is not a certificate")
    show_start("A file that is not a certificate", {"Certificate__Path": f"{work}/text.pfx", **BOTH})
    show_start("A certificate without its private key",
               {"Certificate__Path": make_certificate("public-only.pfx", with_key=False), **BOTH})


def updated():
    app = copy_of_the_application()
    for old in ("certs/LighthouseCert.pfx", "certs\\LighthouseCert.pfx", "/app/certs/LighthouseCert.pfx"):
        show_start("Settings of an earlier version, the old file is gone",
                   {"Certificate__Path": old, "Certificate__Password": WRONG, **BOTH}, secret=WRONG)
    shipped_certificate(f"{app}/certs/LighthouseCert.pfx")
    old = {"Certificate__Path": "certs/LighthouseCert.pfx"}
    show_start("Settings of an earlier version, the old file is still there", {**old, **BOTH}, problems=True)
    show_start("The same without any address", old, ask=("http://localhost:5000", "https://localhost:5001"))
    path = make_certificate("own.pfx")
    shutil.copy(path, f"{app}/certs/LighthouseCert.pfx")
    show_start("The old file replaced by an own certificate under the same name", {**old, **BOTH}, problems=True)
    shutil.rmtree(f"{app}/certs")


def sign_in():
    signing_in = {"Authentication__Enabled": "true", "Authentication__Authority": "https://idp.example.test",
                  "Authentication__ClientId": "lighthouse", "Authentication__ClientSecret": "none",
                  "Authentication__AllowedOrigins__0": HTTP}
    show_start("Sign-in on, no certificate", {**signing_in, **BOTH})
    show_start("Sign-in on, own certificate", {**signing_in, **BOTH, "Certificate__Path": make_certificate("own.pfx")})
    say("\n=== The session cookie that the browser gets after signing in over plain HTTP")
    say("A test builds that cookie with the settings of the running server and requires the mark 'Secure', which tells the")
    say("browser to keep and send it only over HTTPS. Its result:")
    result = subprocess.run(["dotnet", "test", f"{REPO}/Lighthouse.Backend/Lighthouse.Backend.Tests", "--logger", "console;verbosity=normal",
                             "--filter", "FullyQualifiedName~S9_OrdinarySessionCookie_StillSameSiteLaxAndUnpartitioned"],
                            capture_output=True, text=True).stdout
    for line in result.splitlines():
        if re.search(r"^\s*(Passed|Failed|Total tests|error)", line):
            say(f"  {line.strip()}")


def certificates_in(folder):
    found = []
    for where, _, names in os.walk(folder):
        for name in names:
            path = os.path.join(where, name)
            with open(path, "rb") as file:
                content = file.read()
            if name.lower().endswith((".pfx", ".p12", ".key", ".pem", ".crt", ".cer")) or re.search(rb"-----BEGIN [A-Z ]*PRIVATE KEY-----\r?\n[A-Za-z0-9+/]{40}", content):
                found.append(os.path.relpath(path, folder))
    return found


def package():
    target = f"{work}/package"
    say("Publishing the application the way the packages are made (without the web pages) ...")
    run("dotnet", "publish", f"{BACKEND}/Lighthouse.Backend.csproj", "-c", "Release", "-r", "linux-x64", "--self-contained", "false",
        "-o", target, "-p:ArtifactsPath=" + f"{work}/artifacts")
    say(f"Files in the package: {sum(len(names) for _, _, names in os.walk(target))}")
    say(f"Certificates or private keys among them: {certificates_in(target) or 'none'}")
    say(f"The packaged settings mention a certificate: {'ertificate' in open(f'{target}/appsettings.json').read()}")
    show_start("The package as it comes", {}, ask=("http://localhost:5000", "https://localhost:5001"), app=target)


def docker_start(title, image, *arguments):
    say(f"\n=== {title}\n    docker run {' '.join(arguments)} <image>")
    # A folder of its own as the database place keeps the run away from any data of this machine.
    name = f"https-show-{os.getpid()}"
    run("docker", "run", "-d", "--name", name, "-p", "127.0.0.1:18090:80", "-p", "127.0.0.1:18490:443", "-p", "127.0.0.1:18091:8080",
        "-p", "127.0.0.1:18491:8443", "-e", "Database__Provider=sqlite", "-e", "UsageData__CollectorBaseUrl=http://127.0.0.1:9",
        "-e", "Database__ConnectionString=Data Source=/app/data/lighthouse.db", *arguments, image)
    try:
        output = ""
        for _ in range(90):
            shown = subprocess.run(["docker", "logs", name], capture_output=True, text=True)
            output = shown.stdout + shown.stderr
            running = run("docker", "inspect", "-f", "{{.State.Running}}", name).strip()
            if "Now listening on" in output or running != "true":
                break
            time.sleep(1)
        time.sleep(1.5)
        for inside, outside in ((80, HTTP), (443, HTTPS), (8080, "http://localhost:18091"), (8443, "https://localhost:18491")):
            try:
                said = answer(outside)
            except (OSError, ssl.SSLError):
                said = "nothing answers"
            say(f"  port {inside} of the container: {'nothing answers' if said.startswith('open, but') else said}")
        say("  What the log says about it:")
        for line in output.splitlines():
            if TOLD.search(line):
                say(f"    {line.strip()[:400]}")
    finally:
        subprocess.run(["docker", "rm", "-f", name], capture_output=True)


def image():
    source = f"{work}/source"
    os.makedirs(source)
    archive = subprocess.Popen(["git", "-C", REPO, "archive", "HEAD"], stdout=subprocess.PIPE)
    subprocess.run(["tar", "x", "-C", source, "--exclude=docs"], stdin=archive.stdout, check=True)
    archive.wait()
    # Docker without buildx does not know the platform variables, does not hand VERSION to a later stage, and leaves
    # /app to root. The image that is published is built with buildx; these three lines give the same result here.
    recipe = open(f"{source}/Dockerfile").read()
    recipe = re.sub(r"--platform=\$[A-Z]+PLATFORM ", "", recipe)
    recipe = recipe.replace("FROM build AS publish\n", "FROM build AS publish\nARG VERSION=0.0.1\n")
    recipe = recipe.replace("chown -R app:app /app/logs /app/data", "chown -R app:app /app/logs /app/data && chown app:app /app")
    open(f"{source}/Dockerfile", "w").write(recipe)
    name = f"https-show:{os.getpid()}"
    say("Building the Docker image from the committed version ...")
    built = subprocess.run(["docker", "build", "--build-arg", f"NODE_VERSION={open(f'{REPO}/.nvmrc').read().strip()}", "-t", name, source],
                           capture_output=True, text=True)
    if built.returncode:
        say("The image was not built. End of the output:\n" + (built.stdout + built.stderr)[-1500:])
        return
    try:
        found = run("docker", "run", "--rm", "--entrypoint", "sh", name, "-c",
                    "find /app \\( -name '*.pfx' -o -name '*.p12' -o -name '*.key' -o -name '*.crt' -o -name '*.pem' \\); "
                    "grep -rlE -e '-----BEGIN [A-Z ]*PRIVATE KEY-----' /app || true").strip()
        say(f"Certificates or private keys under /app in the image: {found or 'none'}")
        docker_start("The image as it comes", name)
        path = make_certificate("own.pfx", PASSWORD)
        say(f"\nThe own certificate has the SHA-256 fingerprint {fingerprint_of_file(path)}")
        docker_start("With an own certificate mounted, as the documentation describes", name, "-v", f"{path}:/app/certs/own.pfx:ro",
                     "-e", "Certificate__Path=/app/certs/own.pfx", "-e", f"Certificate__Password={PASSWORD}")
        rendered = run("helm", "template", "lighthouse", f"{REPO}/chart", "--show-only", "templates/configmap.yaml",
                       "--set", "postgresql.auth.password=example", "--set", f"encryption.key={base64.b64encode(os.urandom(32)).decode()}")
        addresses = re.findall(r'^\s+(Kestrel__\S+): "([^"]+)"', rendered, re.MULTILINE)
        docker_start("With the addresses that the Kubernetes chart sets", name,
                     *[part for setting, value in addresses for part in ("-e", f"{setting}={value}")])
    finally:
        subprocess.run(["docker", "rmi", "-f", name], capture_output=True)


def docs():
    for page in PAGES:
        text = open(f"{REPO}/{page}").read()
        parts = re.split(r"(?m)^(?=## )", text)
        say(f"\n##### {page}: every section that speaks of HTTPS, certificates or ports")
        for part in parts:
            if re.search(r"https\b(?!://)|certificate|:443|:80\b|500[012]", part, re.IGNORECASE):
                say(part.rstrip())
    say("\n##### Lines about HTTPS and certificates on other pages")
    for page in OTHER_PAGES:
        for number, line in enumerate(open(f"{REPO}/{page}"), 1):
            if re.search(r"https\b(?!://)|\bTLS\b|certificate", line, re.IGNORECASE):
                say(f"{page}:{number}: {line.strip()[:500]}")


TOPICS = {"new": new, "own": own, "broken": broken, "updated": updated, "sign-in": sign_in, "package": package, "image": image, "docs": docs}

if TOPIC not in TOPICS:
    say(__doc__)
    raise SystemExit(0 if TOPIC == "" else 2)
try:
    if TOPIC in ("new", "own", "broken", "updated", "sign-in") and "HTTPS_SHOW_NO_BUILD" not in os.environ:
        built = subprocess.run(["dotnet", "build", f"{BACKEND}/Lighthouse.Backend.csproj", "-v", "q"], capture_output=True, text=True)
        if built.returncode:
            say("The application does not build:\n" + built.stdout[-1500:])
            raise SystemExit(1)
    TOPICS[TOPIC]()
finally:
    shutil.rmtree(work, ignore_errors=True)
