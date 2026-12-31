# RED observed before the fix

Source: 23cdacc0c (the seam, same behaviour as before) plus the oracle file. 2026-12-31.

Command: `dotnet test --filter` on `Acceptance.Logging.LogLevelIsKeptInTheDatabaseTest` with the five tracker exclusions. Total 7, failed 6, passed 1.

| Test | Failure |
|---|---|
| A changed level applies at once ... after a restart | an entry "Error when setting log level to Warning"; after the restart `Information`, not `Warning` |
| A configured level is taken over once | after the restart `Error`, not `Debug` |
| No usable level anywhere (nothing, `Loud`) | `Information`, not `Warning` |
| A database that cannot be written is reported | no entry, because no save is tried |
| A database that cannot be read is reported | no entry, because no read is tried |

Green before the fix: a kept level that names no level gives way to the configured one. It fails when a saved value is applied unchecked.
