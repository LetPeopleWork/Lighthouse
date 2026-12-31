# Acceptance brief: bug\-7035\-log\-level\-kept\-in\-the\-database

## Slices

### S1

##### Covers

P3

```text
Start with Debug configured and nothing saved, change the configuration to Error, restart
```

```text
The level is Debug at the first start and still Debug after the restart
```

```text
An installation keeps the level it had configured, and afterwards only the saved level counts
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Logging\/LogLevelIsKeptInTheDatabaseTest\.cs

A\_configured\_level\_is\_taken\_over\_once\_and\_later\_changes\_to\_the\_configuration\_are\_ignored

None.

###### Obligations

None.

##### Covers

P4

```text
Start with nothing saved and either no configured level or one that names no level
```

```text
The level is Warning
```

```text
A fresh installation runs at Warning
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Logging\/LogLevelIsKeptInTheDatabaseTest\.cs

An\_instance\_with\_no\_usable\_level\_anywhere\_runs\_at\_warning

None.

###### Obligations

None.

##### Covers

P3

```text
Start with a saved value that names no level and Debug configured
```

```text
The level is Debug
```

```text
A damaged saved value does not override the configured level
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Logging\/LogLevelIsKeptInTheDatabaseTest\.cs

A\_kept\_level\_that\_names\_no\_level\_gives\_way\_to\_the\_configured\_one

None.

###### Obligations

None.

##### Covers

P1

```text
Start on a database whose settings cannot be read, then choose Error
```

```text
Start and change both succeed, each reports an error, the level is Error after the change
```

```text
A database problem does not stop Lighthouse or block choosing a level
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Logging\/LogLevelIsKeptInTheDatabaseTest\.cs

A\_database\_that\_cannot\_be\_read\_is\_reported\_and\_stops\_neither\_the\_start\_nor\_a\_change

```text
the level reached by a start that could not read the database were any level, since none is promised
```

###### Obligations

None.

##### Covers

P5

```text
Start an installation whose saved level is Warning or higher
```

```text
The start-up output with the address Lighthouse listens on appears
```

```text
The address of Lighthouse is visible at start and the desktop app opens its window
```

##### Disposition

NotTested

```text
The start-up banner and its order relative to applying the saved level are outside the application-service port; covered by EXAMINE and the existing macOS CI job
```

EXAMINE and the existing macOS CI job

##### Covers

P1

P2

```text
Choose Warning on an installation that cannot write its settings file and has Information configured, then restart on the same database
```

```text
The request succeeds, no error is written, the level is Warning at once and after the restart
```

```text
The chosen level applies immediately, produces no error and is still chosen after a restart
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Logging\/LogLevelIsKeptInTheDatabaseTest\.cs

A\_changed\_level\_applies\_at\_once\_without\_an\_error\_and\_is\_still\_in\_force\_after\_a\_restart

```text
the level were remembered only inside the running process, which the restart in the test shares
```

###### Obligations

None.

##### Covers

P1

P3

```text
Start with Debug configured on a database that refuses writes, then choose Error
```

```text
Start and change both succeed, each reports an error, the level is Debug and then Error
```

```text
A level that cannot be saved still applies until the next start, and the log says so
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Logging\/LogLevelIsKeptInTheDatabaseTest\.cs

A\_database\_that\_cannot\_be\_written\_is\_reported\_and\_the\_level\_still\_applies

None.

###### Obligations

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
Changing the log level takes effect at once and the change reports no error, also when Lighthouse cannot write to its program folder.
```

```text
Does not show whether the new level survives a restart (see P2) or what a read-only program folder does to later start-ups.
```

yes

no

None.

#### E2

##### Promises

P2

```text
After a chosen log level is saved and Lighthouse is restarted on the same database, the level shown and applied is still the chosen one.
```

```text
Does not show a restart on a different database, or a restart after a change made while the instance was starting.
```

yes

yes

None.

#### E3

##### Promises

P3

```text
After a level has been saved, a later start ignores a different configured level and runs at the saved one.
```

```text
Does not show a start after the configured value was removed, nor a saved level changed from the settings page between two starts.
```

yes

yes

None.

#### E4

##### Promises

P4

```text
An instance with no saved level and no configured level runs at Warning.
```

```text
Does not show which entries Warning writes or doesn't write, only the level reported.
```

yes

no

None.

#### E5

##### Promises

P5

```text
The start-up output, including the address Lighthouse listens on, appears on every start, whatever level is saved.
```

```text
Does not show whether the printed address is reachable, nor output under a level that suppresses start-up messages in a non-public capture.
```

yes

no

None.

#### E6

##### Promises

P3

```text
On the first start with no saved level, Lighthouse runs at the log level the deployer configured for the instance.
```

```text
Does not show which configured source wins when two configured sources disagree, nor an invalid configured value.
```

yes

yes

None.

### Waivers

None.

## Charter

None.

## Examination

### E1

met

#### Observations

```text
log-level-show change: header states program folder read-only. Six level changes (Verbose, Debug, Information, Warning, Error, Fatal), each POST /api/latest/logs/level answered status 200 and reported level now equal to the new value before restart. Each restart on same database showed the same level, address http://localhost:18092 and 0 error entries. Serilog__MinimumLevel__Default unset throughout.
```

### E2

met

#### Observations

```text
log-level-show change: header states program folder read-only. Six level changes (Verbose, Debug, Information, Warning, Error, Fatal), each POST /api/latest/logs/level answered status 200 and reported level now equal to the new value before restart. Each restart on same database showed the same level, address http://localhost:18092 and 0 error entries. Serilog__MinimumLevel__Default unset throughout.
```

### E3

met

#### Observations

```text
log-level-show configured: start with Serilog__MinimumLevel__Default=Error gave level Error. Restart with setting unset gave Error (saved level). Restart with Information configured still gave Error. Admin set Debug (status 200), level now Debug. Restart with Error configured gave Debug. 0 error entries throughout.
```

### E4

met

#### Observations

```text
log-level-show new: no level saved, none configured. Start gave level Warning, address http://localhost:18092, 0 error entries, shipped settings files naming a level: none.
```

### E5

met

#### Observations

```text
log-level-show change and configured: every start printed the line address in the start-up output http://localhost:18092, including starts at Error and Fatal levels. No start lacked the address line.
```

```text
log-level-show change: header states program folder read-only. Six level changes (Verbose, Debug, Information, Warning, Error, Fatal), each POST /api/latest/logs/level answered status 200 and reported level now equal to the new value before restart. Each restart on same database showed the same level, address http://localhost:18092 and 0 error entries. Serilog__MinimumLevel__Default unset throughout.
```

```text
log-level-show new: no level saved, none configured. Start gave level Warning, address http://localhost:18092, 0 error entries, shipped settings files naming a level: none.
```

### E6

met

#### Observations

```text
log-level-show configured: start with Serilog__MinimumLevel__Default=Error gave level Error. Restart with setting unset gave Error (saved level). Restart with Information configured still gave Error. Admin set Debug (status 200), level now Debug. Restart with Error configured gave Debug. 0 error entries throughout.
```
