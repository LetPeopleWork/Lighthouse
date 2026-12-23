# Mutation testing: 6949 (Update All starts at the lowest level)

Gate: 80 % kill rate per stack. Run on 2026-12-23, on 33da3109f; the frontend again after its test was extended.

| Stack | Score | Scope |
| --- | --- | --- |
| Backend (Stryker.NET) | **92.73 %** (102 of 110) | 4 whole files, `stryker.6949.backend.json` |
| Frontend (StrykerJS) | **90.91 %** (10 of 11) | the changed lines of two files, `stryker.6949.frontend.json` |

Backend: none of the 5 survivors and 3 uncovered mutants is on a line this story wrote.

Frontend: the first run scored 72.73 % (8 of 11). Two survivors were real gaps in `useUpdateAll.test.tsx` and are closed:
the status shows right after a press, and a new attempt clears the error of an earlier one. The last survivor empties the
dependency list of the callback. The services it names do not change while the app runs, so nobody could notice.
