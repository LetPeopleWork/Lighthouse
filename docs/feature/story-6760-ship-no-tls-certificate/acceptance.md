# Acceptance brief: story\-6760\-ship\-no\-tls\-certificate

## Slices

### S1

##### Covers

P1

```text
Read the content of every file tracked in the repository
```

```text
No file is a certificate container or a private key, whatever its name, and no file of the backend or the examples is a TLS certificate
```

```text
The repository, and the image, packages and examples built from it, carry no certificate and give away no private key
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/NoPublishedPrivateKeyTest\.cs

NoTrackedFileIsACertificateContainerOrAPrivateKey

```text
A binary private key that is encrypted, a Java key store or a key in base64 without its header is added
```

###### Obligations


##### Covers

P1

```text
Judge a key or container made during the test, in each of eight forms
```

```text
Every form is recognised
```

```text
A key cannot come back under another name or format unnoticed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/NoPublishedPrivateKeyTest\.cs

APrivateKeyIsRecognisedInEveryForm

None.

###### Obligations


##### Covers

P1

```text
Judge source code that only mentions the header of a key
```

```text
It is not taken for a key
```

```text
The check does not block harmless changes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/NoPublishedPrivateKeyTest\.cs

SourceCodeThatMentionsTheHeaderIsNotTakenForAPrivateKey

None.

###### Obligations


##### Covers

P1

```text
Read the settings a new install starts with
```

```text
They name no certificate
```

```text
A new install does not point at a file it does not have
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Startup\/HttpsAddressesTest\.cs

TheShippedSettings\_NameNoCertificate

None.

###### Obligations

None.

##### Covers

P2

```text
Start the host as the real application builds it, without a certificate: with no address, with HTTP and HTTPS addresses, with only an HTTPS address in each of the three places, with an HTTP port behind an HTTPS url, and with urls behind an HTTPS endpoint
```

```text
Only the HTTP address opens, or http://localhost:5000 when none is left; it answers; the information line is logged once
```

```text
Lighthouse runs over HTTP, wherever the HTTPS address was set, and says that HTTPS is off and how to turn it on
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Startup\/HttpsAddressesTest\.cs

NoCertificate\_OpensHttpOnlyAndSaysHttpsIsOff

None.

###### Obligations


##### Covers

P2

P8

```text
Start with the addresses the image and the chart set, and no certificate
```

```text
Only port 80 of the image and only port 8080 of the chart open; the information line is logged
```

```text
A container or a Kubernetes install starts and is reachable over HTTP
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Startup\/HttpsAddressesTest\.cs

TheImageAndTheChart\_OpenOnlyTheirHttpPort

None.

###### Obligations


##### Covers

P3

P10

```text
Start with an own certificate, with addresses in each of the three places and with no address
```

```text
HTTPS answers with that certificate beside HTTP; without an address on http://localhost:5000 and https://localhost:5001
```

```text
The operator gets HTTPS with their own certificate and keeps HTTP
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Startup\/HttpsAddressesTest\.cs

OwnCertificate\_AnswersOverHttpsBesideHttp

None.

###### Obligations


##### Covers

P3

```text
Start with an own certificate that has a password
```

```text
HTTPS answers with that certificate
```

```text
A certificate protected by a password works
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Startup\/HttpsAddressesTest\.cs

OwnCertificateWithAPassword\_AnswersOverHttps

None.

###### Obligations

None.

##### Covers

P3

P10

```text
Start with an own certificate and only an HTTP address, in each of the three places
```

```text
Only that HTTP address opens and the log does not say that no certificate is configured
```

```text
Lighthouse opens no address the operator did not choose
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Startup\/HttpsAddressesTest\.cs

OwnCertificateAndOnlyAnHttpAddress\_OpensNoOtherAddress

None.

###### Obligations


##### Covers

P3

```text
Start with a certificate for all addresses in the web server's own settings
```

```text
HTTPS answers with it beside HTTP
```

```text
A set-up that works today keeps working
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Startup\/HttpsAddressesTest\.cs

CertificateForEveryAddressOfTheWebServer\_AnswersOverHttpsBesideHttp

None.

###### Obligations


##### Covers

P2

P3

```text
Start with three HTTPS addresses: one with its own certificate, one with a certificate per host name, one without
```

```text
Only the one without a certificate stays closed; the other two answer with their certificates and HTTP stays
```

```text
One forgotten certificate neither stops Lighthouse nor closes the other addresses
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Startup\/HttpsAddressesTest\.cs

CertificateOnSomeHttpsAddresses\_ClosesOnlyTheOneWithoutACertificate

None.

###### Obligations


##### Covers

P2

```text
Start in development without a configured certificate
```

```text
The start succeeds, HTTP opens, and the log says that HTTPS is off exactly when no HTTPS address opened
```

```text
A developer can start Lighthouse on any machine
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Startup\/HttpsAddressesTest\.cs

DevelopmentWithoutACertificate\_StartsAndTheLogMatchesWhatOpened

```text
Development never uses the dev certificate and always runs over HTTP only
```

###### Obligations


##### Covers

P2

```text
Start in development on a machine with, and on one without, an ASP.NET dev certificate
```

```text
HTTPS opens with the dev certificate in the first case and stays closed in the second
```

```text
A developer gets HTTPS when the machine has a dev certificate
```

##### Disposition

NotTested

```text
The set-up reads the dev certificate from the user's certificate store, which a test may neither depend on nor write to. The crafter adds a unit test on the pure decision: dev certificate present or absent, in Development and elsewhere; elsewhere it is never used.
```

nw\-software\-crafter

##### Covers

P2

```text
Start with settings kept from an earlier version: the old default path without its file, the published certificate, an unusable certificate, or sign-in turned on
```

```text
As the other slice of this feature defines
```

```text
An updated or wrongly configured install behaves as announced
```

##### Disposition

NotTested

```text
These certificate sources and the sign-in sentence belong to slice S2 and are covered by its oracle
```

nw\-acceptance\-designer

##### Covers

P1

```text
Judge a certificate made during the test, as text and in binary form
```

```text
Both forms are recognised
```

```text
A certificate cannot come back into the product or its examples unnoticed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/NoPublishedPrivateKeyTest\.cs

ACertificateIsRecognisedInEveryForm

None.

###### Obligations

None.

##### Covers

P1

```text
Read the two examples that start Lighthouse in a container
```

```text
They configure no certificate and map a host port to port 80 of the container, never to 443
```

```text
Someone who follows an example reaches Lighthouse over HTTP and is sent to no dead port or missing file
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Startup\/HttpsAddressesTest\.cs

AnExampleWithoutACertificate\_MapsOnlyTheHttpPort

```text
The port is given through a variable instead of a number
```

###### Obligations

None.

##### Covers

P3

```text
Start with a certificate for all addresses in the web server's own settings and no address
```

```text
Only http://localhost:5000 opens and the log does not say that HTTPS is off
```

```text
Settings of the web server keep their meaning
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Startup\/HttpsAddressesTest\.cs

CertificateForEveryAddressOfTheWebServerButNoAddress\_OpensNoHttpsAddress

None.

###### Obligations


##### Covers

P2

```text
Start with an HTTPS address and no certificate, then reload the unchanged settings file
```

```text
No HTTPS address opens, the web server reports no problem, and HTTP keeps answering
```

```text
Changing the log level does not disturb a running Lighthouse
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Startup\/HttpsAddressesTest\.cs

HttpsThatIsOff\_StaysOffWhenTheSettingsAreReloaded

None.

###### Obligations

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
