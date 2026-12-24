# Acceptance brief: story\-6760\-ship\-no\-tls\-certificate

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
Nothing a person gets from Lighthouse (the repository, the Docker image, the zip packages, the default settings, the examples) contains a TLS certificate or a private key for one.
```

```text
A check of repository files and settings does not see inside the built Docker image or the unpacked zip packages that a person downloads, or a certificate that a build or packaging step generates or copies in.
```

yes

None.

None.

#### E2

##### Promises

P2

```text
A new install with no certificate configured starts and answers over HTTP, opens no HTTPS address even when one is configured, and its start-up log says that HTTPS is off and how to turn it on.
```

```text
A check of the server started from a build does not see the packaged install: whether the log line is visible with the default log level, whether another start-up line or an opened browser window still sends the person to an https address, and whether a container or zip install behaves the same.
```

yes

None.

None.

#### E3

##### Promises

P3

```text
With their own certificate file configured, with its password if it has one, a person reaches Lighthouse over HTTPS, sees their own certificate presented, and still reaches it over HTTP as before.
```

```text
A check with a generated test certificate does not see the formats, file locations and mounted volumes a person really uses, or whether a browser on another machine accepts the chain that is served.
```

yes

None.

None.

#### E4

##### Promises

P4

```text
When the configured certificate file is missing, unreadable or opened with a wrong password, Lighthouse does not start, and the log names the file and the reason and never shows the password.
```

```text
A check of the one error message does not see the rest of the output: the password in an error trace or a settings dump, whether the reason is understandable to the person, or how a service manager or container that restarts it looks to them.
```

yes

None.

None.

#### E5

##### Promises

P5

```text
An install updated from an earlier version, whose settings still name certs/LighthouseCert.pfx (with its old password) but which no longer has the file, starts on HTTP only and logs that HTTPS is off.
```

```text
A check with hand-written settings does not see a real updated install: other spellings of the old path (Windows separators, absolute form), or a person whose https bookmark, port mapping or proxy target stops answering with only the log to tell them why.
```

yes

None.

None.

#### E6

##### Promises

P6

```text
An install updated from inside Lighthouse that kept its settings and the old certificate file keeps answering over HTTPS, and a start-up warning says that the private key of this certificate is public and that it should be replaced.
```

```text
A check that places the old file by hand does not see whether the in-app update really keeps the file and the settings, and a warning in the log does not reach a person who never reads it.
```

yes

None.

None.

#### E7

##### Promises

P7

```text
With authentication on and HTTPS off, the HTTPS-is-off log line also says that sign-in from another machine needs HTTPS, through an own certificate or a reverse proxy, and the session cookie stays HTTPS-only.
```

```text
A check of the log and the cookie does not see what the person at another machine sees when sign-in does not work over HTTP, or whether sign-in works behind a reverse proxy that provides HTTPS.
```

yes

None.

None.

#### E8

##### Promises

P8

```text
A Lighthouse installed or upgraded with the Kubernetes chart and the new image opens only the HTTP port that its service uses; nothing listens on an HTTPS port.
```

```text
Reading the rendered chart does not see what the running container really listens on, or an upgrade over an existing release with its old values. The 8443 setting line stays on purpose for older pinned images and is not judged here.
```

yes

None.

None.

#### E9

##### Promises

P9

```text
The documentation explains how to get HTTPS with an own certificate or behind a reverse proxy, states that authentication needs HTTPS, and says who chooses the key exchange for post-quantum TLS.
```

```text
A check that the topics are present does not see whether a reader can follow the steps with the setting names and ports as written, whether the statements are true, or whether another page or example still says that HTTPS works without a certificate of their own.
```

yes

None.

None.

#### E10

##### Promises

P10

```text
With a usable own certificate and no address configured, Lighthouse answers on http://localhost:5000 and on https://localhost:5001.
```

```text
A check of one way of starting does not see whether the zip package or other ways of running supply their own addresses, so that a person who configures only a certificate gets different ports than these.
```

yes

None.

None.

#### E11

##### Promises

P9

P5

P6

```text
A person who used the old shipped certificate finds in the documentation what changes for them: HTTPS is off when the file is gone, it keeps working with a warning when the file was kept, and how to replace it with their own.
```

```text
A check of the documentation page does not see whether an updating person finds it before or after their https address stops answering, or whether it covers their way of installing (Docker, zip, in-app update, chart).
```

yes

None.

None.

#### E12

##### Promises

P9

P2

P3

```text
A reader who copies a Docker command from the documentation as written gets a running Lighthouse at the address the text gives them: over HTTP when the command supplies no certificate, over HTTPS only when it supplies their own.
```

```text
Product checks do not run the documented commands, so they miss a published HTTPS port or an https link with nothing behind it, a wrong mount path or setting name, or an outdated command in another page or the README.
```

yes

None.

None.

### Waivers

None.

## Charter

None.

## Examination

None.
