# Mutation testing: Bug 7035 (the log level is kept in the database)

Run 2026-12-31 on the examined candidate, whole files. The gate is an 80 % kill rate. Config: `stryker.7035.backend.json`.

| File | First run | After the added test |
| --- | --- | --- |
| `LogLevelSetting.cs` | 76.5 % (13 of 17) | **88.2 %** (15 of 17) |
| `LogLevelStore.cs` | 100 % (10 of 10) | not repeated |
| `LogLevelRegistration.cs` | 100 % (2 of 2) | not repeated |
| `SerilogLogConfiguration.cs` | 85.7 % (42 of 49) | not repeated |
| Together | 85.9 % (67 of 78) | **88.5 %** (69 of 78) |

Frontend: N/A, because no frontend file changed. The filter names `LogLevelIsKeptInTheDatabaseTest`, an acceptance class, on purpose: it
starts no host and holds the rules of this correction. The whole run took about 4 minutes.

## What the first run found

Nothing proved that the configured level applies when the saved one cannot be read.
`UseSavedLevel_TheSavedLevelCannotBeRead_AppliesTheConfiguredLevel` in `LogLevelSettingTest` now does.

## Survivors

- `LogLevelSetting.cs`, the texts of the two error entries. The tests prove that an error is logged, not its wording.
- `SerilogLogConfiguration.cs`, the switch without its start level: Serilog starts at Information by itself, so nothing differs.
- `SerilogLogConfiguration.cs`, six in the older code that reads the log file, which this correction does not touch: two early answers that
  end in the same text anyway, two about which log file is the newest, one about a tail without a line break, and an empty path. That the
  newest file is the one shown is not proven by any test.
