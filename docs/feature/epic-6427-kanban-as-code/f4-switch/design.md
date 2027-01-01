# F4: switch away from ADO (outline)

Story #6982. Not part of Epic #6427 any more (D35): the maintainer starts it once they are happy with F1 to F3. This is an outline on purpose: the details depend on how F3 works in daily use. It gets its full design when F3 is delivered.

| Uses ADO today | Becomes | Slice |
|---|---|---|
| `board-sync.md` and `scripts/update-card.sh` | the command stays and works on the cards directly, with the skill `kanban-as-code`; the script goes away | S1 |
| `afk.md`, skills `sleepy-time`, `guided-review`, `feature-checklists` | the same steps with cards | S1 |
| `release-notes.md`, `release.md` | reads done cards with the label `Release Notes` and the reporter field | S2 |
| `continuous-improvement.md` | reads Epics with the label `Continuous Improvement`, in card order | S3 |
| `CLAUDE.md` | points to the skill and the workflow files; "ADO Work-Item Sync", the definition of a Feature and an Epic, and "each Epic ships on its own" move out | S4 |
| Lighthouse's own connection to our ADO project | the git connection from F2 | S4 |

**What Lighthouse will not carry over:** item numbers change from `6870` to `LH1-6870`, so our own Deliveries lose their
chosen Features and are set up again. History comes back from the cards. Snapshots taken for the old items stay with them.
F4's design lists the open Deliveries first.

**The day of the switch:** nobody moves anything in ADO; last backfill; compare counts per state; change `mapping.yaml` so that the
backfill refuses to run; set ADO to read-only; push the new `CLAUDE.md`.
**Way back:** until the first card is moved by hand, ADO is still complete. After that there is no way back without
copying moves by hand, so a week of F3 on the trial workflow comes first.
**Before the switch:** old links `#1234` in code and docs still point to ADO. They stay readable as long as the project exists,
so it is set to read-only and not deleted.
