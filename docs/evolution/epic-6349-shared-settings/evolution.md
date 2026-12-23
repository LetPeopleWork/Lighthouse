# Epic 6349: shared settings live on Connection mapping (finalize of the whole Epic)

The Epic moved what a connection gives its units to one place: Organization, Connection mapping, by level. The connection
page keeps the name, the address and the sign-in. The Epic ships in one release with Epic 6455. Workspace:
`docs/feature/epic-6349-shared-settings/`. Code finished at `fc5322c42` (2026-12-22).

## What the Epic delivered

| Item | Delivered | Record |
|---|---|---|
| Story 6923 | Shared defaults per connection and level; "Level default" on the unit pages | `../story-6923-level-defaults/evolution.md` |
| Story 6750 | A new connection starts with its tracker's own types per level; "not set up yet" in the Levels table | `../story-6750-wizard-types-per-level/evolution.md` |
| Story 6924 | Additional fields on Connection mapping, one list for all levels | `../story-6924-fields-on-mapping/evolution.md` |
| Story 6925 | Write-back on Connection mapping; units further up than the level right above the Teams write nothing back | `../story-6925-write-back-on-mapping/evolution.md` |
| Story 6926 | A changed address needs the secret again; an OAuth connection is signed out | `../story-6926-secret-on-address-change/evolution.md` |
| Bug 6950 (Epic 6455) | An answer names only what the reader may open | `../rights-on-answers/evolution.md` |

Decision records: ADR-299 (a default per connection and level) and ADR-300 (a stored secret and its address), both in
`docs/feature/epic-6349-shared-settings/design/`.

## Maintainer decisions against the code

Every decision M1 to M69 of `feature-delta.md` was compared with the code at `fc5322c42` and the docs on this branch.
Where a later decision replaced an earlier one, the later one counts. Paths are shortened: `OS` is
`Modules/OrganisationSetup` and `TI` is `Modules/TrackerIntegration` in the backend.

**No departure is open.** The maintainer kept the question before an update as it was built (M37, 2026-12-22). The docs departed from M20; fixed in this finalize.

| Decision | Followed | Where seen |
|---|---|---|
| M1 followed live, or an own value | yes | `Models/UnitOnItsConnection.cs` reads the level's default at each read |
| M2 first step with Closed Items Cutoff | replaced by M25, M26 | - |
| M3 wizard as a Story of its own | yes | Story 6750 |
| M4 most common value becomes the default | moved to #6927 by M26 | - |
| M5 edited on Connection mapping | yes | `ConnectionMappingPanel.tsx`, `LevelDefaultsBlock.tsx` |
| M6 go on to DIVERGE | yes (process) | `feature-delta.md` |
| M7 not every setting on every level | yes, in the form of M27 | `OS/Application/LevelDefaults/SharedSettingCatalogue.cs` |
| M8 follow or own per setting | yes; its count was dropped by M23 | `ParentSourcesSetting.tsx`, `ConnectionDefaultFieldSelect.tsx` |
| M9, M10 first scope and fields per level | replaced by M25, M26 | - |
| M11 the secret on every save | replaced by M28 | - |
| M12 #6540 and #6869 first | process; #6869 removed by M38 | - |
| M13 order of the Stories | replaced by M25 | - |
| M14 first Story stays one | yes | one feature, three slices |
| M15, M16 upgrade rules of the cutoff | moved to #6927 by M26 | - |
| M17 fixed list of types per tracker | yes | `OS/Domain/Mapping/ProposedItemTypes.cs` |
| M18 parent sources further up as a Story | replaced by M25 | - |
| M19 OAuth signs in again after an address change | yes | `OS/Application/Connections/ConnectionSaveService.cs` calls `SignOut` |
| M20 "Level default" on unit pages and in the docs | yes, the docs since this finalize | Pages: `ParentSourcesSetting.tsx`, `ConnectionDefaultFieldSelect.tsx`. Docs: `docs/teams/edit.md`, `docs/portfolios/edit.md`, `docs/settings/connectionmapping.md` |
| M21 the tracker's own error text: not now | yes | nothing built |
| M22 host allowlist: later | yes | nothing built |
| M23 no count on Connection mapping | yes | no count in `LevelDefaultsBlock.tsx`, `ConnectionMappingLevels.tsx` |
| M24 marker "not set up yet" | yes; built with Story 6750 (M25) | `LevelsBox.tsx` |
| M25 move what exists | yes | the five Stories above |
| M26 the rest is a follow-up Epic | yes | #6927; nothing of it built |
| M27, M29 further up only Parent sources and Estimation | yes | `SharedSettingCatalogue.cs`; a unit there reads no other default |
| M28 the backend asks for the secret on an address change | yes | `TI/Adapters/Connectors/ConnectionCredentials.cs`, asked by the save and by `ConnectionValidationService.cs` |
| M30 no ServiceNow type on level 2 | yes | `ProposedItemTypes.cs` |
| M31 texts of the connection page | yes, as changed by M68 | `connectionFormRules.ts`. The page has one button, Save, which checks first; there is no separate Validate button |
| M32 no line about the levels further up | yes | `ConnectionWriteBack.tsx` |
| M33 a level added later starts empty | yes | `OS/Adapters/Startup/LevelDefaultsSeeder.cs` fills only a connection with no level row |
| M34 units further up write nothing back | yes | `WriteBackTriggerService.cs` asks `IsRightAboveTheLeaf` |
| M35 one restart accepted | yes | no code |
| M36 no new usage event; 25 and 19 move | yes | `UsageDataEventName.cs` ends at 36; `LevelDefaultsBlock.tsx`, `ConnectionAdditionalFields.tsx` |
| M37 sketch U1 as shown | yes, with the question before an update as built (kept by the maintainer, 2026-12-22) | Levels from the top down, and Parent sources on the top level: yes. The heading was replaced by M62. The question before an update differs from the sketch: it gives no number of followers, and its buttons read "Cancel", "Save only", "Save and update". The number was taken out because it also counted units with an own value (`d9c4e53da`). For Estimation it offers no update, because none is needed (`UpdateQuestion.tsx`) |
| M38 #6869 removed, reason in ADR-291 | yes | ADR-291 rows 8 and 10 |
| M39 fields on top of the tab | yes | `ConnectionMappingPanel.tsx` |
| M40 write-back under the defaults of the two lowest levels | yes | `ConnectionMappingLevels.tsx`, `LevelsInReach.WriteBackScopeOf` |
| M41 sketch U4, and the refusal of a save | yes, as changed by M68 and M69 | `ConnectionSaveService.cs`, `connectionFormRules.ts` |
| M42 sketch U5 | yes, with the change of M45 | `ItemTypesPerLevelStep.tsx`, `LevelsBox.tsx` |
| M43 rigor per Story | recorded (process) | the Story records |
| M44 reminder merged into #6937 | not visible in the repository (ADO) | - |
| M45 ServiceNow shows only the Teams' row | yes | `LevelsInReach.Proposal` lists only levels the tracker fills |
| M46, M49 waivers | yes (process) | the `handoff.json` files |
| M47 Story 6750 finishes before 6923 resumes | process | - |
| M48 fields save at once | yes | `ConnectionAdditionalFields.tsx` |
| M50 no lock while a refresh runs | yes | `ConnectionWriteBack.tsx` is busy only while it saves or reads |
| M51 publishing a Delivery's forecast unchanged | yes | pinned by `cab40bc8d` |
| M52 children left out and counted; names left out | yes | `FeaturesController.cs`, `UnitsOpenToReader.cs`, `HiddenItemsLine.tsx` |
| M53 clients are no constraint | yes | no client change |
| M54 "and 2 more Teams" | yes | `outlookReasonLines.ts` |
| M55 Team work items stay unfiltered | yes | `FeaturesController.WorkItemsOfTeamsBelow` |
| M56, M58 Team lists leave out and count | yes | `TeamMetricsController.cs`, `TeamFeatureSizeMetricsController.cs`, `FeatureSizeScatterPlotChart.tsx` |
| M57 a Bug of its own | yes | #6951, not part of this release |
| M59 the item picker leaves out without a count | yes | `TeamMetricsController.GetForecastInputCandidates` |
| M60 the status colour judges only what the reader may open | yes | `widgetFooters.ts` gets only the Features of the answer |
| M61 "Features Worked On" shows 0 when it could not load | yes | unchanged |
| M62 one box per level, label "Defaults" | yes | `ConnectionMappingLevels.tsx`, `LevelSectionLabel` |
| M63 the copy takes types only | yes | `CopyMappingDialog.tsx` |
| M64 without Premium only delete | yes | `WriteBackMappingsAdministrationService.cs`, `WriteBackMappingsEditor.tsx` |
| M65 backups are a later Story | yes | nothing built |
| M66 a sign-in that was already under way counts | yes | nothing built |
| M67 the block says "write-back" | yes | `MappingEditDialog.tsx`, `WriteBackMappingsEditor.tsx`; the docs dropped the former name, old release notes keep it |
| M68 the text names the field | yes | `connectionFormRules.ts`, `ConnectionValidationService.cs` |
| M69 the link stands below all options | yes | `ModifyConnectionSettings.tsx`; a refusal can show between the link and the button |

## Finalize checklist

| Item | Answer |
|---|---|
| Maintainer decisions | See the table: all followed. M37 was confirmed as built; M20 was fixed in the docs. |
| Docs prose | Done for both Epics in the joint pass: `b94eb640c`, `4a0239962`, `0873047c8`, `5ce0823a5`. |
| Screenshots | Done in `8114ac9f8`, also those Story 6750 and Epic 6455 had deferred. Not retaken: `rbac_systemwiderules_notice`, because it needs an instance with authentication, and the hand-made pictures of the create wizard. |
| Demo data | No change needed: demo connections get their level defaults from the start-up step. |
| Website assets | Pictures under `docs/assets` changed in `8114ac9f8`, and the website reads them from `main`. The check of the website belongs to the release. |
| Clients (CLI, MCP) | N/A, because the clients are not a constraint (M53). |
| Context map, `ARCHITECTURE.md` | Updated in this finalize: glossary rows "Level default" and "Address of a connection", the "target only" marks, the edge from Organisation set-up to Tracker integration, the table `ConnectionLevelDefaults`, §4 modules 1 and 4. No new context and no new event. |
| Usage-data event | No new event (M36). Events 25 and 19 moved with their settings and are listed in `docs/settings/usagedata.md`. |
| Expensive tests in the area | Six classes left `HostUsersStillToMove`: two with Story 6924, three with 6926, one with Bug 6950. The Story records name what stays. |
| Mutation | Per feature, see the records. Two figures are below 80 % without a second run: 78.86 % on the frontend of Story 6925 and 72.31 % on the changed backend lines of Bug 6950. Their survivors were closed or accepted by name. |
| Release notes | Drafted on this branch at the maintainer's request (`68f9e1172`), instead of waiting for `/release`. |

## Knowingly open

- Follow-up Epic #6927: additional fields, write-back and more settings per level; copying them (M26, M63).
- Story #6937: drop the former default columns and the old members of the connection API one release later (M44).
- Bug #6951 for the release after this one (M57).
- An integrity check for backups (M65) and a host allowlist (M22), each a later Story.
- The "Knowingly open" lists of the records above.
