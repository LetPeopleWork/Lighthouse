# Product brief: story\-6993\-run\-the\-tests\-of\-what\-changed

## Request

```text
As a developer or agent working on the backend, I want one command that runs only the tests I changed when only tests changed, so that I get an answer in seconds while working. Also: one repository variable switches all test-time tracking in CI off and on.
```

## Work

M

```text
An answer in seconds while working on backend tests, and never a run that silently tests too little
```

### Rework

None.

## Promises

### P1

Outcome

```text
Test-Fast.ps1 -Changed takes the uncommitted changes, staged, unstaged and untracked; with -Since <commit> it takes the changes since the point where the branch left that commit.
```

#### Amendment

None.

### P2

Outcome

```text
When only tests changed, only the changed test classes run. A test file used only inside its own folder runs that folder. A test file used outside its folder runs the whole fast set.
```

#### Amendment

None.

### P3

Outcome

```text
Any changed production file, and any changed file that counts as backend but is no C# test file, runs the whole fast set.
```

#### Amendment

None.

### P4

Outcome

```text
The command prints which tests it chose and why, before it runs them. With -WhatIf it prints the choice and runs nothing.
```

#### Amendment

None.

### P5

Outcome

```text
A run that executed no test never looks like a pass: the command ends with exit code 2, and any dotnet test run of the project whose filter matches no test fails.
```

#### Amendment

None.

### P6

Outcome

```text
The unused scripts dev-test.ps1 and dev-test.sh are gone, and nothing refers to them.
```

#### Amendment

None.

### P7

Outcome

```text
Deliberate breaks show that the command finds what it must, and the real run times are recorded. CLAUDE.md, the test-writing skill and ARCHITECTURE.md say what is true.
```

#### Amendment

None.

### P8

Outcome

```text
The repository variable LIGHTHOUSE_TEST_TIMINGS set to off skips all test-time tracking in CI, and the tests still run. Unset or any other value keeps everything on.
```

#### Amendment

None.

### P9

Outcome

```text
Whatever is chosen, the command reaches no real tracker and starts no web host and no container. A changed test outside the fast set is named as not run.
```

#### Amendment

None.

### P10

Outcome

```text
Package App and the macOS packaging job build and publish only what they ship, and the published files are the same as before.
```

#### Amendment

None.

## Scope

None.

```text
Choosing tests by module (M4).
```

```text
Splitting the backend tests in CI by what they need (M9).
```

```text
Any change of production code.
```

## Decisions

None.

## Journey

None.

## Slices

### S1

```text
Test-Fast.ps1 -Changed runs the changed tests alone, or the whole fast set when anything else changed, prints the choice, and a run without a match fails; the two dev-test scripts are gone
```

#### Promises

P1

P2

P3

P4

P5

P6

P9

#### Depends on

None.

#### Slice work

M

```text
Seconds instead of minutes when only tests changed
```

##### Rework

None.

### S2

```text
Four deliberate breaks are found by the command, the real run times are recorded, and the standing documents name the command
```

#### Promises

P7

#### Depends on

S1

#### Slice work

S

```text
Developers and agents know the command and can trust it
```

##### Rework

None.

### S3

```text
With LIGHTHOUSE_TEST_TIMINGS set to off, CI skips every step and job that tracks test times and still runs all tests
```

#### Promises

P8

#### Depends on

None.

#### Slice work

S

```text
The tracking can be switched off without a code change
```

##### Rework

None.

### S4

```text
Package App publishes only Windows and Linux, the macOS job only macOS, neither compiles the test project, and the published files are the same as before
```

#### Promises

P10

#### Depends on

None.

#### Slice work

S

```text
About a minute and a half less on the longest path of a CI run
```

##### Rework

None.
