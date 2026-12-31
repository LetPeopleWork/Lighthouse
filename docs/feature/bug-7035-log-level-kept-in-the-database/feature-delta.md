# Bug 7035: changing the log level writes an error, and the level is lost at the next start

Route: `/nw-bugfix`, full nwdes route, one slice, size S. Rigor `standard`: Sonnet writes, Haiku reviews and examines.

## The defect

`SerilogLogConfiguration.SetLogLevel` switched the level in memory and then wrote it into `appsettings.json` in the program folder. The
program folder is read-only for Lighthouse in Docker (the files belong to root, Lighthouse runs as `app`) and in the Linux standalone app
(a mounted AppImage). There the write fails: an Error entry with a stack trace, and the level is gone after a restart.

## Maintainer decisions (2026-12-31)

- D1. The chosen level is kept in the database.
- D2. Changing the level takes effect at once, without a restart.
- D3. `appsettings.json` and the environment variable `Serilog__MinimumLevel__Default` stop being the place of the level. An instance that has
  a level there and none in the database takes it over once. After that the database alone decides.
- D4. An instance with no level anywhere starts out with Warning.
- D5. Rigor `standard`.

## What follows from them

- The shipped `appsettings.json` and `appsettings.Development.json` lose `Serilog:MinimumLevel:Default`. The overrides for the framework stay.
- An upgraded Docker or AppImage instance gets the new settings file, so it has no level to take over and starts out with Warning, unless the
  environment variable is set. An automatic update on Windows or Linux keeps the settings file, so its level is taken over.
- Start-up always logs at Information, and the saved level applies right after the start-up banner. The desktop shell and the macOS CI job read
  Lighthouse's address from that banner. At Warning they would never find it, and the standalone app would never open its window.
- A failure to read or keep the level never stops Lighthouse. It is logged, and a level that was just chosen still applies until the next start.
- No migration: the level is one row in the existing `AppSettings` table, with the key `Logging:Level`.
- `ConfigFileUpdater` goes. Lighthouse no longer writes to its settings files.
- The Windows performance harness reads Information lines of our own code, so it asks for them with a category override.

## Answers the waves owe

- Context map: the log level already belongs to the platform lane (`Platform.Logging`). No new context, term, event or edge.
- UI: nothing changes. Settings, System, Logs keeps its select.
- Usage data: N/A, because a repaired setting has no outcome to count.
- RBAC: unchanged, the endpoint stays with the System Admin.
- Expensive tests in the area: none. The logging classes run in milliseconds and start no host.
- Lighthouse-Clients: N/A, because the API does not change.
