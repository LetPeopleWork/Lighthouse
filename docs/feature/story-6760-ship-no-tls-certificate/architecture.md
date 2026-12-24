# Architecture brief: story\-6760\-ship\-no\-tls\-certificate

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
One decision is taken once, before the web server binds: HttpsPosture.Decide(settings, certificate, development certificate) answers Off, On with a certificate, or On left to the web server's own settings. It is pure; reading files and the certificate store stays outside it.
```

#### D2

```text
Configured means one of: Certificate:Path; Kestrel:Certificates:Default; a Certificate or Sni section on an HTTPS endpoint. The last two are the web server's own settings, work today, and stay untouched, per endpoint.
```

#### D3

```text
Off removes only the HTTPS addresses, wherever they come from: Kestrel:Endpoints, urls and https_ports. HTTP addresses stay as they are. If no address is left, the web server's default http://localhost:5000 applies.
```

#### D4

```text
When nothing has to be removed, the web server's configuration is not touched at all.
```

#### D5

```text
The old default is recognised in two ways. File missing: the path ends in certs/LighthouseCert.pfx, with either slash and any case, so /app/certs/LighthouseCert.pfx counts too. File present: its public key is on a closed list of two published keys, so a renamed copy still warns and an own certificate stored under the old name does not.
```

#### D6

```text
M7: an own certificate with no address configured at all opens https://localhost:5001 beside http://localhost:5000. A certificate with a published key never opens an address that was not configured.
```

#### D7

```text
Development without a configured certificate uses the ASP.NET dev certificate when a valid one is in the user's store, and is HTTP only when there is none. Outside Development a dev certificate is never used; today it is.
```

#### D8

```text
HTTPS is off is logged as Information, because Warnings are listed to administrators as problems and HTTP behind a proxy is a normal set-up. The published key is logged as Warning, so it also appears in that list.
```

#### D9

```text
M8: The chart keeps its 8443 setting for good, so that older pinned images still start. The listener itself is gone with the first image that ships no certificate.
```

### Constraints

#### K1

```text
A certificate password never appears in a log line or in a refusal.
```

#### K2

```text
An expired own certificate is served as today.
```

#### K3

```text
The chart always installs the last released image. Removing its 8443 setting while that image still ships a certificate makes a non-root pod bind 443 and fail.
```

#### K4

```text
The commit that removes the certificate also moves the image check in ci_docker.yml from port 443 to port 80. That job runs only on main, after the image is pushed, and it blocks the release.
```

#### K5

```text
Going back to an earlier image needs no step: no data changes, and the earlier image brings its own certificate.
```

#### K6

```text
The desktop app never reaches this code: it only uses HTTP on the same machine.
```

#### K7

```text
M1: Lighthouse only stops shipping the certificate. An install that still has the old file keeps its HTTPS and gets a start-up warning.
```

#### K8

```text
M2: Settings that name the old default path without a file there count as no certificate.
```

#### K9

```text
M3: A configured own certificate that cannot be used stops the start.
```

#### K10

```text
M4: The session cookie stays HTTPS-only. The documentation and the start-up log say that sign-in needs HTTPS.
```

#### K11

```text
M5: CI gets no certificate and no HTTPS run. A backend test makes its own certificate. This replaces that sentence of the Story.
```

#### K12

```text
M7: An own certificate is enough. When no address is configured, Lighthouse opens https://localhost:5001 beside http://localhost:5000.
```

#### K13

```text
M9: CI checks the new image over HTTP only. HTTPS is proven by the backend test.
```

#### K14

```text
The web server's own certificate setting without any HTTPS address opens no address of its own and writes no line that HTTPS is off: those settings are left to the web server.
```

### Reuse

ConfigureHttps

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:1524

Extend

```text
Already the one place that sets the certificate; it becomes a thin caller
```

Application terminated unexpectedly

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:137

Reuse

```text
A thrown start-up error already ends as FATAL on the error output with exit code 1
```

RecentProblemsSink

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Logging\/RecentProblemsSink\.cs\:21

Reuse

```text
Already shows start-up warnings to administrators
```

HttpsPosture

Lighthouse\.Backend\/Lighthouse\.Backend\/Startup\/HttpsPosture\.cs

CreateNew

```text
No type decides whether HTTPS opens; the framework decides it implicitly and refuses to start
```

ConfiguredCertificate

Lighthouse\.Backend\/Lighthouse\.Backend\/Startup\/ConfiguredCertificate\.cs

CreateNew

```text
Reads the file, words the refusal and knows the published keys; keeps input and output out of the decision
```

### Impact

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs

Changed

```text
Calls the decision and logs it
```

settings

Lighthouse\.Backend\/Lighthouse\.Backend\/appsettings\.json

Changed

```text
The Certificate section goes
```

build

Lighthouse\.Backend\/Lighthouse\.Backend\/Lighthouse\.Backend\.csproj

Changed

```text
No certificate is copied to the output
```

image

Dockerfile

Changed

```text
No certificate is copied; the HTTPS address setting stays, so a mounted certificate works as documented
```

examples

examples

Changed

```text
Certificates and key removed; both examples run HTTP only
```

ignore

\.gitignore

Changed

```text
The two exceptions go, so *.pfx is ignored everywhere
```

chart

chart\/templates\/configmap\.yaml

Changed

```text
Its HTTPS address opens nothing without a certificate. The line stays for good, so that older pinned images still start; only a comment that says so is added
```

documentation

docs\/Installation\/configuration\.md

Changed

```text
Addresses and Certificate sections
```

documentation

docs\/Installation\/server\.md

Changed

```text
Docker command and update notes
```

documentation

README\.md

Changed

```text
Docker command maps the HTTP port only
```

pipeline

\.github\/workflows\/ci\_docker\.yml

Changed

```text
Its check of every new image goes through port 443 with the shipped certificate; it moves to port 80
```

tooling

Lighthouse\.EndToEndTests\/package\.json

Changed

```text
The local docker scripts reach the image through its HTTPS port; they move to the HTTP port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/StartupAddressSourceCollisionTest\.cs

UnchangedCompatible

```text
The image and the chart keep their endpoint settings
```

### Agreement

Operator settings for HTTPS

Lighthouse\.Backend\/Lighthouse\.Backend\/appsettings\.json

Producer

Migrated

```text
No longer names a certificate
```

Operator settings for HTTPS

Dockerfile

Producer

UnchangedCompatible

```text
Keeps naming the HTTPS address
```

Operator settings for HTTPS

chart\/templates\/configmap\.yaml

Producer

UnchangedCompatible

```text
Works with the old and the new image
```

Operator settings for HTTPS

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs

Consumer

Migrated

```text
Reads the same setting names; kept settings of earlier versions stay valid
```

### Not applicable

contract_tests

```text
Producer and consumer of these settings ship together; settings kept from earlier versions are covered by the oracle of S2
```

### Boundaries

```text
Program.ConfigureHttps at start-up, through the settings an operator writes
```

#### Driven ports

```text
the certificate file
```

```text
the user's certificate store, for the dev certificate
```

```text
the start-up log
```

```text
Program calls the reader and the decision; the decision knows neither files, nor the store, nor the web server
```

#### Failures

##### B1

```text
The configured certificate is missing, unreadable, has a wrong password, or has no private key
```

Refusal

```text
Exit code 1; FATAL names the file and the reason
```

##### B2

```text
Port 5001 is taken when an own certificate opens it by default
```

Refusal

```text
The web server's own address-in-use message; setting an HTTPS address avoids it
```

### Observations

None.

### Equality

None.

### Constructors

None.

### Laws

#### L1

```text
Every combination has exactly one outcome: no certificate opens no HTTPS address; HTTP addresses are never changed; a published key never opens an address that was not configured; only an unusable own certificate stops the start
```

Invariant

Domain

HttpsPosture

##### Treatment

Finite

###### Cases

```text
certificate source: none, old path without file, published key, own, unusable, web server's own settings, dev certificate
```

```text
HTTPS address: none, endpoint, urls, https_ports
```

```text
environment: Development, other
```

```text
The combinations are few and are listed in full. Letting a published key open the default address must turn a case red.
```

##### Evidence

None.

### Refuted

None.

### Claims

None.

### States

None.

### Models

None.

### Closure

None.

### Risks

#### Y1

Stressor

```text
An operator reaches Lighthouse only through the Docker HTTPS port
```

```text
The instance runs and answers over HTTP
```

```text
The HTTPS port stops answering
```

```text
A failed start
```

```text
Bookmarks, Lighthouse:BaseUrl, Authentication:AllowedOrigins and the identity provider's redirect address may still name https; release note and docs list them
```

Product

#### Y2

Stressor

```text
The settings file is rewritten while Lighthouse runs, as the log level switch does
```

```text
HTTPS stays off
```

```text
Address changes need a restart
```

```text
A failed or reopened HTTPS address
```

```text
None
```

Design

#### Y3

Bypass

```text
The published certificate is configured through the web server's own settings
```

```text
HTTPS works as today
```

```text
No warning
```

```text
A failed start
```

```text
The published key stays in use unnoticed; nobody is known to do this
```

Product

### Architectural tests

#### T1

```text
No tracked file in the repository is a certificate container or a private key, whatever its name
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/NoPublishedPrivateKeyTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~NoPublishedPrivateKeyTest
```

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Startup\/HttpsPosture\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Startup\/ConfiguredCertificate\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/appsettings\.json

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Lighthouse\.Backend\.csproj

Extend

None.

Dockerfile

Extend

None.

\.gitignore

Extend

None.

examples\/postgres\/docker\-compose\.yml

Extend

None.

examples\/sqlite\/run\.bat

Extend

None.

Lighthouse\.EndToEndTests\/package\.json

Extend

None.

\.github\/workflows\/ci\_docker\.yml

Extend

None.

chart\/templates\/configmap\.yaml

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Startup\/HttpsAddressesTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~HttpsAddressesTest|FullyQualifiedName~NoPublishedPrivateKeyTest
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/NoPublishedPrivateKeyTest\.cs

None.

None.

#### Public oracle

```text
Start the web server on free local ports through Program.ConfigureHttps with no certificate, with a certificate the test makes, and with that certificate but no address
```

```text
The reported addresses and answers: HTTP only with the log line; HTTPS with that certificate beside HTTP; https://localhost:5001 as the default address
```

```text
Keep the HTTPS address when no certificate is configured: the start fails
```

##### Promises

P1

P2

P3

P8

P10

#### Prefactoring

None.

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

None.

##### Impact

None.

##### Agreement

None.

##### Not applicable

prefactoring

```text
Program.cs holds one type, and the new files hold one type or one closed choice each; the change replaces the body of ConfigureHttps
```

##### Boundaries

None.

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

None.

##### Refuted

None.

##### Claims

None.

##### States

None.

##### Models

None.

##### Closure

None.

##### Risks

None.

##### Architectural tests

None.

##### Contract tests

None.

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Startup\/HttpsPosture\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Startup\/ConfiguredCertificate\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Startup\/PublishedKeys\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs

Extend

None.

docs\/Installation\/configuration\.md

Extend

None.

docs\/Installation\/server\.md

Extend

None.

docs\/Installation\/authentication\.md

Extend

None.

docs\/compliance\/cra\-technical\-file\.md

Extend

None.

README\.md

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Startup\/HttpsConfigurationProblemsTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~HttpsConfigurationProblemsTest
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Call Program.ConfigureHttps with a missing file, a wrong password, the old default path with and without its file, and authentication on
```

```text
A refusal that names file and reason without the password; HTTP only; HTTPS with a warning; the sign-in hint
```

```text
Treat a missing own certificate as none: the refusal disappears
```

##### Promises

P4

P5

P6

P7

P9

#### Prefactoring

None.

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

None.

##### Impact

None.

##### Agreement

None.

##### Not applicable

prefactoring

```text
Program.cs holds one type, and the new files hold one type or one closed choice each; the change replaces the body of ConfigureHttps
```

##### Boundaries

None.

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

None.

##### Refuted

None.

##### Claims

None.

##### States

None.

##### Models

None.

##### Closure

None.

##### Risks

None.

##### Architectural tests

None.

##### Contract tests

None.

## ADRs

- 018 HTTPS opens only with a configured certificate\, and Lighthouse ships none — Accepted
