# Mutation testing — Story 6983 (cards from a folder)

Run 2027-01-01 on `22134aac5c`, before the rebase onto the trunk. The gate is 80 % on each module, on both stacks.

| Module | Score | Mutants | Killed | Survived | No coverage |
|---|---|---|---|---|---|
| Backend, Tracker integration | **86.56 %** | 506 | 438 | 45 | 23 |
| Backend, Organisation setup (one file) | **83.33 %** | 6 | 5 | 1 | 0 |
| Frontend, `components/Common/Connection` | **88.27 %** | 162 | 143 | 19 | 0 |
| Frontend, `pages/Settings` | **94.44 %** | 54 | 51 | 3 | 0 |
| Frontend, `hooks` | **90.32 %** | 31 | 28 | 3 | 0 |
| Frontend, `modules/connections`, `ItemListManager`, `models` | **100 %** | 18 | 18 | 0 | 0 |

How the backend numbers come about: the first run had the unit tests only and gave 75.78 % over whole files, 76.81 % on the lines of this Story. The
second run took the files with survivors again, with three wider classes and five new tests, and gave 87.24 %, and 90.16 % on the lines of this Story.
The table joins them: the second run for its files, the first for the rest. The three tests written after the second run are not counted in it.

| Run | Config | Time |
|---|---|---|
| Backend, unit tests | `stryker.6983.backend.json` | 5 min 15 s |
| Backend, with wider tests | `stryker.6983.from-outside.backend.json` | 13 min 35 s |
| Frontend | `stryker.6983.frontend.json`, `vitest.stryker.6983.mutation.ts` | 7 min 38 s |
| Frontend, after the new tests | `stryker.6983.killround.frontend.json`, `vitest.stryker.6983.killround.mutation.ts` | about 5 min |

**Why three slow classes are in the second backend run:** `AUnitShowsTheCardsOfAFolderTest`, `CardRepositoriesAtThePortTest` and
`CreatingCheckingAndEditingConnectionsOverGraphQlTest` are the approved tests of this Story at the service port. The sentences for a folder that cannot be
read, the GraphQL fields and the way from the connection to the folder are proven there and nowhere else. They start no web host and no container.

## Closed by this pass

- The whole path of a file that is no card, and the header of a card, count towards the memory a read may take.
- The files come in the order of their paths, whatever order the disk lists them in.
- A file that cannot be read says why: a link, or not to be opened.
- A file another program is reading is read all the same.
- A workflow file in a folder is compared with "the connected folder", not with a repository.
- The folder of a connection is no secret, so the edit form can show it. A deliberate break of these last two turned all three tests red.
- The form marks a folder that is no longer allowed and offers it as the current choice, and does neither otherwise.
- A Linux folder with a colon in its name is no Windows drive, and another Windows drive is not inside an allowed folder.
- The list of allowed folders locks its input during a change, has a sentence for a failure without a reason, and stays away where only other trackers
  are offered.
- The form does not say "No folder is allowed yet." where some are, and shows the folder of a form that is filled anew. These two (`AllowedFolderFields` 44
  and 62) came after the last run, so the table still counts them as open. A deliberate break of both lines turned both tests red.
- While the browser is offline and nothing was asked yet, the list counts as on its way, not as there.

## Accepted survivors

- **Same answer either way:** `CardFolderReader` 61 (the folder is opened when the listing starts) and 175 (the method then returns null as well),
  `AllowedFolderFields` 109 (an empty line) and 126 (the field is locked then), `useAllowedCardFolders` 53 and 56.
- **Only on Windows:** `AllowedCardFolders` 74, how the system compares paths.
- **Cannot be reached:** `AllowedCardFolders` 54 and `KanbanAsCodeConnector` 136 ("no sentence is written for"), `AllowedFolders` 20 (a stored `null`).
- **Not to be seen from outside:** `CardFolderReader` 119 stops the thread in the background; the caller has its answer already.
- **The path field while no folder is chosen:** `AllowedFolderFields` 123 and 124 (it is locked and empty). Typing there changes nothing even without the lock.
- **Styling and a focus setting:** the other ones in the frontend.
- **Code this Story did not change:** the names and keys of other trackers in `AuthenticationMethodSchema` and `WorkTrackingSystemFactory`, and the codes of
  older reasons in `KanbanAsCodeReadException`.
