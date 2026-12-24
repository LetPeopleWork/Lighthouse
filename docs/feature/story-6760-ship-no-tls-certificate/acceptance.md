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

### S2

##### Covers

P4

```text
Start with an own certificate and an HTTPS address, where the file is missing, is a folder, holds something else, is opened with a wrong password, needs a password that is not configured, or has no private key
```

```text
Each start is refused with the agreed text, which names the file and a reason; the password is neither in the text, nor in anything that caused it, nor in the log of the refused start
```

```text
Lighthouse does not start, and the log tells the operator which file is wrong, why, and what to do
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Startup\/HttpsConfigurationProblemsTest\.cs

OwnCertificateThatCannotBeUsed\_StopsTheStartAndNamesTheFileAndTheReason

```text
The reason describes the wrong mistake, as long as every mistake keeps a reason of its own
```

###### Obligations



##### Covers

P4

```text
Compare the reasons of these six refusals
```

```text
No two of them read the same
```

```text
The operator can tell from the reason what to correct
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Startup\/HttpsConfigurationProblemsTest\.cs

EachReasonACertificateCannotBeUsed\_ReadsDifferently

None.

###### Obligations


##### Covers

P4

```text
Start with a certificate that has no private key and with only an HTTP address
```

```text
The start is refused with the agreed text
```

```text
A broken certificate is noticed at once, not on the day HTTPS is turned on
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Startup\/HttpsConfigurationProblemsTest\.cs

OwnCertificateThatCannotBeUsed\_StopsTheStartAlsoWhenNoHttpsAddressIsConfigured

None.

###### Obligations


##### Covers

P4

```text
Start in development with an own certificate whose file is missing
```

```text
The start is refused with the agreed text
```

```text
A developer is not quietly given another certificate
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Startup\/HttpsConfigurationProblemsTest\.cs

OwnCertificateThatCannotBeUsed\_StopsTheStartAlsoInDevelopment

None.

###### Obligations



##### Covers

P4

P5

```text
Start with a missing file whose path only resembles the old default: another ending, a longer file name, another folder, a folder whose name only ends in certs
```

```text
The start is refused with the agreed text
```

```text
An own certificate is never mistaken for the old default
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Startup\/HttpsConfigurationProblemsTest\.cs

PathThatOnlyResemblesTheOldDefault\_IsAnOwnCertificateAndStopsTheStart

None.

###### Obligations


##### Covers

P5

```text
Start with the old default path and no such file: relative, below /app, with backslashes, in other case, and with a password left behind
```

```text
Only the HTTP address opens; the information line is logged once; nothing is logged as a warning
```

```text
An install with settings from an earlier version starts over HTTP and says that HTTPS is off
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Startup\/HttpsConfigurationProblemsTest\.cs

OldDefaultWithoutItsFile\_RunsOverHttpOnlyAndSaysHttpsIsOff

None.

###### Obligations



##### Covers

P5

```text
Start with the old default path, no such file and no address
```

```text
Only http://localhost:5000 opens; the information line is logged
```

```text
No HTTPS address opens by itself
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Startup\/HttpsConfigurationProblemsTest\.cs

OldDefaultWithoutItsFileAndNoAddress\_OpensOnlyTheHttpDefault

None.

###### Obligations


##### Covers

P5

```text
Start with the old default path, no such file, and a usable certificate in the settings of the web server
```

```text
HTTPS opens beside HTTP; no line says that HTTPS is off
```

```text
A left-over setting does not turn off HTTPS that works
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Startup\/HttpsConfigurationProblemsTest\.cs

OldDefaultWithoutItsFile\_LeavesTheCertificateOfTheWebServerInUse

None.

###### Obligations



##### Covers

P6

```text
Start with a certificate at the old path whose key is on the list of published keys and which has a password, with the HTTPS address set as endpoint, as url or as port
```

```text
HTTP and HTTPS open; the warning is logged exactly once; the password is not in the log
```

```text
HTTPS keeps working after an update, and the operator is told that its key is public
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Startup\/HttpsConfigurationProblemsTest\.cs

OldCertificateThatIsStillThere\_KeepsHttpsOpenAndWarnsOnce

```text
The start of the application does not hand over the real list of published keys: their private halves may not be used in a test
```

###### Obligations




##### Covers

P6

```text
Start with the same certificate under another file name, in production and in development
```

```text
HTTPS opens; the warning is logged exactly once
```

```text
Renaming the old file does not hide that its key is public
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Startup\/HttpsConfigurationProblemsTest\.cs

OldCertificateUnderAnotherName\_StillWarns

None.

###### Obligations



##### Covers

P6

```text
Connect over HTTPS to an install whose old certificate has expired, in production and in development
```

```text
The connection is answered with that certificate
```

```text
HTTPS keeps working after an update, and no other certificate of the machine takes its place
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Startup\/HttpsConfigurationProblemsTest\.cs

OldCertificateThatIsStillThere\_IsTheOneThatAnswersAlthoughItExpired

None.

###### Obligations



##### Covers

P6

```text
Start with the old certificate and with no address, or with only an HTTP address
```

```text
Only HTTP opens, on http://localhost:5000 or the configured address, never on 5001; neither the warning nor the line that HTTPS is off is logged
```

```text
A public key never opens an address nobody asked for, and the log says nothing untrue
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Startup\/HttpsConfigurationProblemsTest\.cs

OldCertificateThatNoAddressUses\_OpensNoHttpsAndSaysNothingUntrue

None.

###### Obligations



##### Covers

P6

```text
Start with the old certificate and one HTTPS address that brings its own certificate
```

```text
That address opens; no warning is logged
```

```text
No false alarm about a connection that is protected
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Startup\/HttpsConfigurationProblemsTest\.cs

OldCertificateBesideAnAddressWithItsOwn\_DoesNotWarn

None.

###### Obligations


##### Covers

P6

```text
Start with an own certificate stored under the old name and with no address
```

```text
http://localhost:5000 and https://localhost:5001 open; no warning is logged
```

```text
Replacing the old file in place is enough
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Startup\/HttpsConfigurationProblemsTest\.cs

OwnCertificateUnderTheOldName\_OpensHttpsWithoutAWarning

None.

###### Obligations



##### Covers

P6

```text
Compare the list of published keys with the public keys of the shipped certificate and of the example certificate
```

```text
The list holds exactly these two
```

```text
Both certificates whose private key was published are recognised
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Startup\/HttpsConfigurationProblemsTest\.cs

TheKeysThatLighthousePublished\_AreExactlyThatOfTheShippedAndOfTheExampleCertificate

None.

###### Obligations


##### Covers

P7

```text
Start without a certificate, with authentication on and with authentication off
```

```text
The information line ends with the sentence about signing in only when authentication is on
```

```text
An operator with sign-in learns that other machines need HTTPS
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Startup\/HttpsConfigurationProblemsTest\.cs

HttpsIsOff\_TheLogMentionsSigningInOnlyWhenPeopleSignIn

None.

###### Obligations


##### Covers

P7

```text
Start with authentication on and with a usable certificate
```

```text
HTTPS opens; the sentence about signing in is absent
```

```text
No advice that is already followed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Startup\/HttpsConfigurationProblemsTest\.cs

HttpsIsOn\_TheLogDoesNotMentionSigningIn

None.

###### Obligations


##### Covers

P7

```text
Build the session cookie for a request that came over HTTP
```

```text
The cookie is marked HTTPS-only
```

```text
A sign-in is never sent in the open
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Security\/S9\_EmbedCookiePolicyTests\.cs

S9\_OrdinarySessionCookie\_StillSameSiteLaxAndUnpartitioned

None.

###### Obligations

None.

##### Covers

P2

```text
Start with only an HTTPS url, which stands in the settings file of the installation, and no certificate
```

```text
Only http://localhost:5000 opens; the information line is logged
```

```text
Lighthouse starts wherever the HTTPS address was written
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Startup\/HttpsConfigurationProblemsTest\.cs

OnlyAnHttpsUrlInTheSettingsFile\_RunsOverHttpOnly

None.

###### Obligations



##### Covers

P9

```text
Read the installation documentation about HTTPS
```

```text
It explains an own certificate and a reverse proxy, that authentication needs HTTPS, what changes for users of the old certificate, and who chooses the key exchange for post-quantum TLS
```

```text
An operator can set up HTTPS and knows what the update changes
```

##### Disposition

NotTested

```text
The promise is prose; a test could only pin its wording. The independent examination reads it.
```

The examiner of the whole candidate

##### Covers

P4

P5

```text
Start with something unusable at the old default path: a folder, or a certificate opened with a wrong password
```

```text
The start is refused with the agreed text; the password is in neither the refusal nor the log
```

```text
Only a path with nothing behind it counts as no certificate; anything else that cannot be used is reported
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Startup\/HttpsConfigurationProblemsTest\.cs

SomethingUnusableAtTheOldDefaultPath\_StopsTheStartLikeAnyOther

None.

###### Obligations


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

#### E7

```text
Maintainer
```

```text
2026-12-24T15:42:07Z
```

```text
The log line was seen. The examiner could not watch a real sign-in, and the maintainer decided on 2026-12-24 to accept that instead of building one for the examination.
```

```text
S9_OrdinarySessionCookie_StillSameSiteLaxAndUnpartitioned builds the session cookie for a plain HTTP request with the settings of the running server and requires the Secure mark; HttpsConfigurationProblemsTest holds the log line.
```

## Charter

None.

## Examination

### E1

met

#### Observations

```text
https-show package: published app (without web pages), 237 files, certificates or private keys among them: none; packaged settings mention a certificate: False. https-show image: certificates or private keys under /app of the built image: none.
```

```text
Extra names-only check of the repository, outside the declared commands: git ls-files for names *.pfx/p12/pem/crt/cer/der/key/jks/keystore/snk gives only Licensing/public_key.pem (a public key) and tools/codesign/SSL_COM_CODE_SIGNING_INTERMEDIATE_CA_ECC_R2.crt (public code-signing intermediate, not TLS); git grep for PEM PRIVATE KEY or CERTIFICATE blocks: no file. examples/: no certificate file; reverse-proxy uses 'tls: {}' with no certificate; keycloak/realm-export.json holds RSA private keys and certificates of the Keycloak realm for token signing and encryption, not for TLS.
```

### E2

met

#### Observations

```text
https-show new: with no settings, with HTTP and HTTPS addresses, and with only an HTTPS address, no certificate: Lighthouse runs, HTTP answers 200 (5000 or 18090), the HTTPS port has nothing listening, log at INFORMATION: 'HTTPS is off because no certificate is configured. Set Certificate:Path to turn it on, or put a reverse proxy with HTTPS in front of Lighthouse.' The startup banner shows only the http Url. https-show package as it comes and image as it comes: same (image: port 80 answers 200, 443 nothing).
```

### E3

met

#### Observations

```text
https-show own: own .pfx with password, both addresses: http 18090 answers 200, https 18490 answers 200 presenting CN=own with the same SHA-256 fingerprint; password nowhere in output. https-show image with the .pfx mounted read-only and Certificate__Path/Password as the docs write: port 80 answers 200, port 443 answers 200 with the own certificate.
```

### E4

met

#### Observations

```text
https-show broken: no file, wrong password, password missing, no read permission, not a certificate, no private key: each 'Lighthouse did not start. Exit code: 1' with 'FATAL: The certificate <path> cannot be used: <reason>. Correct Certificate:Path and Certificate:Password, or remove both to run without HTTPS.' A stack trace follows; the output lines that report on the password all say it appears nowhere.
```

### E5

met

#### Observations

```text
https-show updated: old setting certs/LighthouseCert.pfx (also with a backslash, and /app/certs/LighthouseCert.pfx) with old password, file gone, both addresses: runs, http 200, https nothing listens, log says HTTPS is off and how to turn it on; password nowhere in output.
```

### E6

met

#### Observations

```text
https-show updated: old file still there with HTTPS address: https answers 200 with the old letpeople.work certificate, http 200, log WARNING 'HTTPS uses the certificate that earlier versions of Lighthouse shipped. Its private key is public, so this connection is not protected. Replace it with your own certificate.' also listed in recent problems. Own certificate under the old name: HTTPS with CN=own, no such warning.
```

### E7

unmet

#### Observations

```text
https-show sign-in: Authentication enabled, no certificate: runs, https port closed, log line ends 'Signing in from another machine needs HTTPS.' and names own certificate (Certificate:Path) or reverse proxy. With an own certificate the line is absent and HTTPS answers.
```

```text
https-show sign-in, cookie part: no sign-in was done and no Set-Cookie header was printed; the output only reports one test (S9_OrdinarySessionCookie_StillSameSiteLaxAndUnpartitioned, 1 passed) that is said to require the Secure mark.
```

observation_gap

#### Waiver

```text
Maintainer
```

```text
2026-12-24T15:42:07Z
```

```text
The log line was seen. The examiner could not watch a real sign-in, and the maintainer decided on 2026-12-24 to accept that instead of building one for the examination.
```

```text
S9_OrdinarySessionCookie_StillSameSiteLaxAndUnpartitioned builds the session cookie for a plain HTTP request with the settings of the running server and requires the Secure mark; HttpsConfigurationProblemsTest holds the log line.
```

### E8

met

#### Observations

```text
helm template of chart/ with dummy secrets, outside the declared commands: Lighthouse Deployment declares only containerPort 8080, Service port 80 -> http, Ingress -> http; ConfigMap sets Http http://+:8080 and Https https://+:8443. https-show image with those two addresses: port 8080 answers 200; 8443, 443, 80 nothing answers; log says HTTPS is off.
```

### E9

met

#### Observations

```text
examine read and https-show docs: configuration.md 'Certificate' explains own .pfx (settings, Docker mount, openssl steps) or a reverse proxy, says who chooses the key exchange (OS TLS library or the proxy; OpenSSL 3.5+ offers X25519MLKEM768); authentication.md 'Signing In Needs HTTPS' says sign-in from another machine works only over HTTPS.
```

### E10

met

#### Observations

```text
https-show own: own certificate, no address: http://localhost:5000 answers 200 and https://localhost:5001 answers 200 with the own certificate.
```

### E11

met

#### Observations

```text
examine read and https-show docs: server.md 'Updating from a Version with a built-in Certificate' covers Docker, in-app update, files replaced by hand and Helm; configuration.md 'The Certificate of earlier Versions' says it keeps working with a warning if kept and an HTTPS address is used, HTTP only if gone, and how to replace it.
```

### E12

met

#### Observations

```text
Public docs Docker commands: README, server.md, configuration.md, authentication.md publish only HTTP port mappings (-p 80:80, -p 8080:80, keycloak 38080:8080) without a certificate; the only -p 443:443 command mounts the reader's own .pfx; examine read over the public pages found no https link to Lighthouse without a certificate. https-show image ran both forms: as it comes HTTP on port 80 only; with own certificate mounted HTTPS on 443 and HTTP on 80.
```

```text
https-show own: own .pfx with password, both addresses: http 18090 answers 200, https 18490 answers 200 presenting CN=own with the same SHA-256 fingerprint; password nowhere in output. https-show image with the .pfx mounted read-only and Certificate__Path/Password as the docs write: port 80 answers 200, port 443 answers 200 with the own certificate.
```
