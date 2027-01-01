# Acceptance brief: story\-6966\-a\-set\-up\-once\-on\-graphql

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
When a System Admin with Premium changes a word under Settings, every signed-in person, admin or not, sees that word wherever the app used the old one (navigation, unit pages, Settings, dialogs, charts) after opening or reloading a page. Words that were not changed keep their value.
```

```text
Only the pages that are visited are seen. A page left open in another browser before a reload is not judged, and no rare dialog or tooltip is guaranteed to be reached.
```

None.

None.

None.

#### E2

##### Promises

P1

```text
When the words of the organisation cannot be read, each page still opens and stays usable with the built-in words. No page is blank, blocked by an error, or shows an empty label or an internal name in place of a word.
```

```text
Only a forced failure of the read is seen, not every way a network or server can fail, and not a very slow answer.
```

None.

None.

None.

#### E3

##### Promises

P2

```text
Trying to change a word, the calendar (a blackout day or a recurring rule) or a level name, a System Admin without Premium is refused and told that Premium is missing, and a person with Premium who is not a System Admin is refused and told that the System Admin right is missing. This holds in the app (control absent, disabled or refused with that reason) and in the public answer, the sentences are those of today, and nothing changes.
```

```text
A person who misses both may be told only one of the two. Sentences are compared with what the app or the REST address says now, so a sentence that was already unclear is not noticed.
```

None.

None.

None.

#### E4

##### Promises

P3

```text
Every signed-in person, including one with no admin right and one without Premium, can read the blackout days and recurring rules. A person who is not signed in cannot. Only people who could change them before can add, change or remove them; such a change is still there after a reload, and everyone else is refused with nothing changed.
```

```text
Not every role and membership combination is tried, and a date edge such as a time-zone day shift shows only if the chosen dates expose it.
```

None.

None.

None.

#### E5

##### Promises

P3

```text
After a blackout day or a recurring rule is added, changed or removed, the charts and forecasts that show or skip those days reflect the change as they did before: the days are marked and counted the same way, without needing a new sign-in.
```

```text
Only the charts and forecasts on the demo data are seen, and exact forecast numbers vary by chance, so only the marking and clear effects of the days are judged.
```

None.

None.

None.

#### E6

##### Promises

P4

```text
Settings shows data freshness for each level under the name of that level. A System Admin who changes it for one level sees the new value after a reload, the other levels keep their values, a person who may not change it cannot, and the units can still be refreshed from the same place.
```

```text
That data is really refreshed at the chosen rhythm is not seen, and a refresh that needs a real tracker can only be seen to start or to report its refusal.
```

None.

None.

None.

#### E7

##### Promises

P4

```text
Each switch in Settings, including Feature ordering, shows its true state and keeps a change after a reload. A switch that needed Premium still cannot be turned on without it, and the person is told so, while free switches work without Premium.
```

```text
What a switch does elsewhere in the product after it is turned on is seen only for effects that show at once.
```

None.

None.

None.

#### E8

##### Promises

P5

```text
A System Admin can add a level, rename a level and remove the top level when it is empty. Every page that names levels (navigation, overview, unit pages, Settings) then shows the current levels and names for everyone after a reload.
```

```text
Only visited pages are seen. Notes shown after an upgrade can be seen only if the running app has one to show.
```

None.

None.

None.

#### E9

##### Promises

P5

```text
Removing a level that is not the top one, removing a top level that still holds units, adding a third level without Premium, and any level change by a person without the right are each refused with a reason the person can read, and the levels stay as they were.
```

```text
Only the level set-ups that can be built from the demo data are tried, and two admins changing levels at the same moment is not seen.
```

None.

None.

None.

#### E10

##### Promises

P6

```text
A System Admin can add an item type to a level of a connection and remove one. Before a removal is confirmed the dialog names the units that will stop reading that type; cancelling changes nothing, confirming removes it, and the result is still there after a reload, also for a connection that was just created.
```

```text
Type suggestions and reading items of the new type from a real tracker are not seen. A unit that reads the type in a way the demo data does not have is not tried.
```

None.

None.

None.

#### E11

##### Promises

P6

```text
When someone else changed the item types of a level after the admin opened them, the change by that admin is refused with a message that says so, and the change of the other person is kept, not overwritten.
```

```text
Only one order of the two changes is tried, not two saves arriving at the same instant.
```

None.

None.

None.

#### E12

##### Promises

P6

```text
When the units that read a type cannot be loaded, the removal dialog says so, offers Retry and does not allow the removal. After a successful Retry it lists the units and the removal becomes possible.
```

```text
Only a forced load failure is seen. A slow load is not timed, and other dialogs on the same screen are not judged.
```

None.

None.

None.

#### E13

##### Promises

P7

```text
Saving the defaults of a level with several invalid entries and some valid changes saves nothing at all, and the admin is shown every reason against the save together, not only the first one. A fully valid save stores every change and shows it after a reload.
```

```text
Only the reasons the examiner can provoke are seen. A failure half-way through storing cannot be produced from outside.
```

None.

None.

None.

#### E14

##### Promises

P8

```text
From a connection, a System Admin can preview the mapping of another connection of the same kind, which changes nothing, and then copy it, after which the connection shows what the preview announced, also after a reload. A connection of another kind is not offered and cannot be copied from.
```

```text
Only connections that can be set up without a live tracker are tried, so a mapping that depends on values of a real tracker is not seen.
```

None.

None.

None.

#### E15

##### Promises

P9

```text
Each REST address of the words, switches, data freshness, calendar, levels, item types, defaults and mapping still answers a caller as before, with the same data, the same refusals for the same people with and without Premium, and it agrees with what the app shows after a change made in the app.
```

```text
Before and after answers are compared only for the calls that are made, and clients that depend on a rare field or error case are not exercised.
```

None.

None.

None.

#### E16

##### Promises

P9

```text
In the published API description, each REST address of this part that now has a replacement is marked deprecated, and an address without a replacement is not marked.
```

```text
A mark shows that an address is flagged, not that the replacement offers everything the old address did; that depends on which replacements the examiner can try.
```

None.

None.

None.

### Waivers

None.

## Charter

None.

## Examination

None.
