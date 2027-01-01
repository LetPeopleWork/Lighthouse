"""A git host for made-up card repositories, for the examine commands: git itself answers, over https with a certificate
made for the run. It notes what it is asked and can be told to refuse, to break off or to send a caller elsewhere.
"""
import base64
import os
import secrets
import shutil
import ssl
import subprocess
import tempfile
import threading
import time
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from urllib.parse import urlsplit

# Names that lead to this machine only.
HOST, OTHER_HOST = "cards.localhost", "elsewhere.localhost"


def workflow(key, *states, text="At most three at a time. Done means released."):
    """A workflow file. Each state is given as 'id, name, category'."""
    lines = [f"  - {{ id: {one[0]}, name: {one[1]}, category: {one[2]} }}" for one in (state.split(", ") for state in states)]
    return "\n".join(["---", f"key: {key}", "states:", *lines, "---", "", text, ""])


def card(number, title, moves, status=None, text="What we want and why.", **fields):
    """A card. Each move is given as (state, time); the status is the last state unless another one is given."""
    header = [f"id: {number}"] + ([f"title: {title}"] if title is not None else [])
    header += [f"status: {status or moves[-1][0]}"] + [f"{name}: {value}" for name, value in fields.items()]
    return "\n".join(["---", *header, "transitions:", *[f"  - {{ to: {to}, at: {at} }}" for to, at in moves], "---", "", text, ""])


def write_files(folder, files):
    """Writes files that are given as {path: content}, and removes those whose content is None."""
    for path, content in files.items():
        file = f"{folder}/{path}"
        if content is None:
            os.remove(file)
            continue
        os.makedirs(os.path.dirname(file), exist_ok=True)
        with open(file, "wb") as written:
            written.write(content if isinstance(content, bytes) else content.encode())


class Repository:
    """A repository of files that are given as {path: content}. Every change is one commit."""

    def __init__(self, host, name, branch="main", object_format="sha1", needs_token=False):
        self.name, self.needs_token = name, needs_token
        self.folder = f"{host.folder}/{name}"
        self.address, self.http_address = f"{host.https}/{name}", f"{host.http}/{name}"
        os.makedirs(self.folder)
        self.git("init", "--quiet", f"--initial-branch={branch}", f"--object-format={object_format}")
        # As the well-known hosts do: the list of files without the files, and then single files.
        self.git("config", "uploadpack.allowFilter", "true")
        self.git("config", "uploadpack.allowAnySHA1InWant", "true")

    def git(self, *arguments, feed=None):
        # Nothing of whoever runs the command may change what git does here.
        kept = {name: value for name, value in os.environ.items() if not name.startswith("GIT_")}
        person = {f"GIT_{role}_{what}": value for role in ("AUTHOR", "COMMITTER")
                  for what, value in (("NAME", "Made Up"), ("EMAIL", "made-up@example.test"))}
        ran = subprocess.run(["git", *arguments], cwd=self.folder, capture_output=True, input=feed,
                             env={**kept, **person, "GIT_CONFIG_NOSYSTEM": "1", "GIT_CONFIG_GLOBAL": "/dev/null"})
        if ran.returncode:
            raise SystemExit(f"git {' '.join(arguments)} failed in a made-up repository: {ran.stderr.decode()[-600:]}")
        return ran.stdout.decode().strip()

    def add_history(self, commits, size, path="pictures/poster.bin"):
        """Adds this many commits, each of which replaces one file by other random content of this size."""
        stream = []
        for number in range(commits):
            stream += [f"commit refs/heads/main\ncommitter Made Up <made-up@example.test> {1700000000 + number} +0000\ndata 9\nA change\n\n".encode(),
                       b"from refs/heads/main^0\n" if number == 0 else b"", f"M 100644 inline {path}\ndata {size}\n".encode(), os.urandom(size), b"\n"]
        self.git("fast-import", "--quiet", "--force", feed=b"".join(stream))
        self.git("reset", "--quiet", "--hard")

    def commit(self, files, message="A change"):
        """Writes the files, or removes those whose content is None, and commits."""
        write_files(self.folder, files)
        self.git("add", "--all")
        self.git("commit", "--quiet", "--message", message)
        return self

    def switch(self, branch, new=False):
        self.git("switch", "--quiet", *(["--create"] if new else []), branch)
        return self


class CardHost:
    """Serves the same repositories at an https address, at the https address of another host and at an http address."""

    def __init__(self, port):
        self.folder = os.path.realpath(tempfile.mkdtemp(prefix="card-host."))
        self.ports = {"https": port, "elsewhere": port + 1, "http": port + 2}
        self.https = f"https://{HOST}:{port}"
        self.elsewhere = f"https://{OTHER_HOST}:{port + 1}"
        self.http = f"http://{HOST}:{port + 2}"
        self.token = "made-up-token-" + secrets.token_hex(8)
        self.repositories, self.requests, self.servers = {}, [], {}
        self.behaviour = None
        self._make_certificate()
        for name in self.ports:
            self.start(name)

    def _make_certificate(self):
        self.certificate, key = f"{self.folder}/certificate.pem", f"{self.folder}/key.pem"
        subprocess.run(["openssl", "req", "-x509", "-newkey", "rsa:2048", "-nodes", "-keyout", key, "-out", self.certificate, "-days", "2",
                        "-subj", f"/CN={HOST}", "-addext", f"subjectAltName=DNS:{HOST},DNS:{OTHER_HOST}"], check=True, capture_output=True)
        self.tls = ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER)
        self.tls.load_cert_chain(self.certificate, key)

    def add(self, name, files=None, **how):
        repository = self.repositories[name] = Repository(self, name, **how)
        return repository.commit(files) if files else repository

    def start(self, name="https"):
        host = self

        class Handler(_Handler):
            owner, server_name = host, name

        server = ThreadingHTTPServer(("127.0.0.1", self.ports[name]), Handler)
        server.daemon_threads = True
        if name != "http":
            # The handshake is done by the thread of the request, so a caller who breaks it off holds up nobody.
            server.socket = self.tls.wrap_socket(server.socket, server_side=True, do_handshake_on_connect=False)
        server.handle_error = lambda *_: None
        threading.Thread(target=server.serve_forever, kwargs={"poll_interval": 0.1}, daemon=True).start()
        self.servers[name] = server

    def stop(self, name="https"):
        server = self.servers.pop(name)
        server.shutdown()
        server.server_close()

    def remove(self):
        for name in list(self.servers):
            self.stop(name)
        shutil.rmtree(self.folder, ignore_errors=True)

    def forget_requests(self):
        self.requests = []

    def describe_requests(self):
        """One line per request, in the order they came. The token itself is never shown."""
        return [f"{one['method']} {one['address']} | token sent: {one['token']} | answered {one['status']}, {one['bytes']:,} bytes"
                for one in self.requests]


class _Handler(BaseHTTPRequestHandler):
    owner, server_name = None, ""

    def do_GET(self):
        self._answer(b"")

    def do_POST(self):
        self._answer(self.rfile.read(int(self.headers.get("Content-Length") or 0)) if "chunked" not in self.headers.get("Transfer-Encoding", "")
                     else self._read_chunks())

    def _read_chunks(self):
        read = b""
        while size := int(self.rfile.readline().split(b";")[0], 16):
            read += self.rfile.read(size)
            self.rfile.readline()
        self.rfile.readline()
        return read

    def _token(self):
        """Whether a sign-in came along: 'no', 'yes', or 'yes, but another one'."""
        sent = self.headers.get("Authorization")
        if not sent:
            return "no"
        try:
            password = base64.b64decode(sent.removeprefix("Basic ")).decode().partition(":")[2]
        except ValueError:
            password = ""
        return "yes" if password == self.owner.token else "yes, but another one"

    def _answer(self, body):
        scheme = "http" if self.server_name == "http" else "https"
        noted = {"method": self.command, "address": f"{scheme}://{self.headers.get('Host')}{self.path}", "token": self._token(),
                 "status": 0, "bytes": 0, "server": self.server_name}
        self.owner.requests.append(noted)
        name = urlsplit(self.path).path.strip("/").split("/")[0]
        repository, behaviour = self.owner.repositories.get(name), self.owner.behaviour
        cut = False
        if isinstance(behaviour, tuple) and behaviour[0] == "hold":
            time.sleep(behaviour[1])
        if self.server_name != "elsewhere" and isinstance(behaviour, tuple) and behaviour[0] == "redirect":
            status, headers, answer = 302, {"Location": f"{behaviour[1]}{self.path}"}, b""
        elif isinstance(behaviour, int):
            status, headers, answer = behaviour, {"Content-Type": "text/plain"}, b"refused on purpose"
        elif repository is None:
            status, headers, answer = 404, {"Content-Type": "text/plain"}, b"Not found"
        elif repository.needs_token and noted["token"] != "yes":
            status, headers, answer = 401, {"Content-Type": "text/plain", "WWW-Authenticate": 'Basic realm="cards"'}, b"Sign in"
        else:
            status, headers, answer = self._ask_git(body)
            cut = behaviour == "cut" and self.command == "POST"
        noted["status"] = status
        self.send_response(status)
        for header, value in headers.items():
            self.send_header(header, value)
        self.send_header("Content-Length", str(len(answer)))
        self.end_headers()
        sent = answer[:len(answer) // 2] if cut else answer
        self.wfile.write(sent)
        noted["bytes"] = len(sent)
        if cut:
            noted["status"] = f"{status}, but broke off half way"
            self.close_connection = True

    def _ask_git(self, body):
        asked = urlsplit(self.path)
        environment = {"PATH": os.environ["PATH"], "GIT_PROJECT_ROOT": self.owner.folder, "GIT_HTTP_EXPORT_ALL": "1", "GIT_CONFIG_NOSYSTEM": "1",
                       "GIT_CONFIG_GLOBAL": "/dev/null", "PATH_INFO": asked.path, "QUERY_STRING": asked.query, "REQUEST_METHOD": self.command,
                       "CONTENT_TYPE": self.headers.get("Content-Type", ""), "CONTENT_LENGTH": str(len(body)), "REMOTE_ADDR": "127.0.0.1",
                       "HTTP_CONTENT_ENCODING": self.headers.get("Content-Encoding", ""), "GIT_PROTOCOL": self.headers.get("Git-Protocol", "")}
        ran = subprocess.run(["git", "http-backend"], input=body, capture_output=True, env=environment)
        head, _, answer = ran.stdout.partition(b"\r\n\r\n")
        headers = dict(line.split(": ", 1) for line in head.decode().split("\r\n") if ": " in line)
        return int(headers.pop("Status", "200").split()[0]), headers, answer

    def log_message(self, *_):
        pass
