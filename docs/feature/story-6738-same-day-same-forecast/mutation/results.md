# Mutation testing: 6738 (the same day gives the same forecast)

Gate: 80 % kill rate. Run on 2026-12-23, on c75fbd683. The frontend is untouched.

| Stack | Score | Scope |
| --- | --- | --- |
| Backend (Stryker.NET) | 79.33 % (119 of 150) in the run, **80.0 %** (120 of 150) after the fix below | 4 whole files, `stryker.6738.backend.json` |

The 80.0 % is worked out, not measured by a second run: the mutant below was applied by hand and now fails two tests.

- **Closed:** counting the draws that pick a Feature downwards instead of upwards survived. It puts such a draw in the
  place of the one for how much the Team delivers. `ForecastDrawCoordinatesTest` looks for exactly that, but its Teams
  finished one item a day, so no day ever drew twice for a Feature. They now finish two.
- **Left, on a line of this story:** the fallback for a Team without a name. No test has such a Team in a forecast.
- **Left, older code:** 20 of the other 29 only change a log message.
