# Acceptance brief: story\-6966\-a\-set\-up\-once\-on\-graphql

## Slices

### S1

##### Covers

P1

```text
A signed-in user without a role reads the organisation's words
```

```text
Same words and fields as over REST, the stored own word included
```

```text
Every page shows the organisation's words
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/WordsSwitchesAndFreshnessOverGraphQlTest\.cs

A\_signed\_in\_reader\_is\_told\_the\_same\_words\_as\_over\_REST

```text
Anonymous callers are answered: sign-in is enforced at the address, not observable at the schema
```

###### Obligations

None.

##### Covers

P1

```text
The app shows a word, and the words cannot be read
```

```text
Own word shown and kept under the same key for the same time; built-in word when the read fails
```

```text
Own words, or the built-in ones
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/organisation\/wordsSwitchesAndFreshness\.test\.ts

shows the organisation\'s own words\, kept as long as before\; shows the built\-in words when the organisation\'s words cannot be read

```text
The words are also re-read on window focus or mount
```

###### Obligations

None.

##### Covers

P2

```text
System Admin with Premium saves a word, over the schema and in Settings
```

```text
Word stored and answered by REST; Settings says saved, or not saved when refused
```

```text
A changed word is used
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/WordsSwitchesAndFreshnessOverGraphQlTest\.cs

A\_System\_Admin\_with\_Premium\_changes\_a\_word\_that\_REST\_then\_answers\; frontend\: saves a changed word\, says a word was not saved when the change is refused

```text
Settings sends the change but does not re-read the words afterwards
```

###### Obligations

None.

##### Covers

P2

```text
System Admin without Premium saves a word; anyone without the right changes anything, with and without Premium
```

```text
Refusal NOT_PREMIUM with today's sentence for the System Admin; not allowed for a missing right whatever the licence; nothing stored, no unit asked
```

```text
The refusal says which of the two is missing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/WordsSwitchesAndFreshnessOverGraphQlTest\.cs

Without\_Premium\_no\_word\_is\_changed\_and\_the\_answer\_says\_Premium\_is\_missing\; Someone\_without\_the\_right\_changes\_nothing\_with\_or\_without\_Premium

```text
The right is asked after a lookup that changes nothing
```

###### Obligations

None.

##### Covers

P2

```text
System Admin saves a word that names a level
```

```text
Refused as NOT_ACCEPTED with today's sentence without the REST address; no word of the request stored
```

```text
Level words are only changed by renaming the level
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/WordsSwitchesAndFreshnessOverGraphQlTest\.cs

A\_word\_that\_names\_a\_level\_is\_refused\_and\_nothing\_of\_the\_request\_is\_stored

None.

###### Obligations

None.

##### Covers

P4

```text
Read and change switches with and without Premium
```

```text
Switches as over REST; allowed ones stored; Premium one without Premium refused as NOT_PREMIUM and unchanged; unknown key refused in the answer as NOT_FOUND
```

```text
Switches keep their Premium rule
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/WordsSwitchesAndFreshnessOverGraphQlTest\.cs

A\_signed\_in\_reader\_is\_told\_the\_same\_switches\_as\_over\_REST\; A\_switch\_the\_licence\_allows\_is\_switched\_and\_REST\_then\_answers\_it\; A\_Premium\_switch\_without\_Premium\_stays\_as\_it\_is\; A\_switch\_that\_does\_not\_exist\_is\_refused

```text
The refusal of an unknown switch carries any sentence: the design declares none
```

###### Obligations

None.

##### Covers

P4

```text
Switch who orders the Features; read that switch in the app when it is on and then off; switch a switch off in the app
```

```text
The order change is announced once; the app orders by the switch in both states; an accepted switch stays, a refused one returns
```

```text
Forecasts follow the chosen order and the switch shows the truth
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/WordsSwitchesAndFreshnessOverGraphQlTest\.cs

Switching\_who\_orders\_the\_Features\_has\_them\_forecast\_again\; frontend\: orders the Features as the switch says\, on and then off\; a switch turned off

```text
The app restores a refused switch only by re-reading it
```

###### Obligations

None.

##### Covers

P4

```text
System Admin reads and saves the freshness of one level; a viewer reads it
```

```text
As over REST; only that level changes, 1 minute accepted without Premium; viewer refused; below 1 refused as NOT_ACCEPTED and a missing level as NOT_FOUND with today's sentence, nothing stored
```

```text
Each level keeps its own freshness
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/WordsSwitchesAndFreshnessOverGraphQlTest\.cs

A\_System\_Admin\_is\_told\_the\_freshness\_of\_every\_level\_as\_over\_REST\; Someone\_without\_the\_right\_is\_not\_told\_the\_freshness\; The\_freshness\_of\_one\_level\_is\_saved\_and\_the\_other\_keeps\_its\_own\; A\_freshness\_that\_cannot\_be\_kept\_is\_refused\_with\_the\_sentence\_of\_today

```text
The app reads the level number from another member
```

###### Obligations

None.

##### Covers

P4

```text
Change a level's freshness on the settings page
```

```text
New value stays when accepted and returns to the stored one when refused
```

```text
The page never shows an unsaved value as saved
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/organisation\/wordsSwitchesAndFreshness\.test\.ts

a changed freshness

```text
The page re-reads all levels after a save
```

###### Obligations

None.

##### Covers

P2

```text
Update every unit, with and without Premium, over the schema and in the app
```

```text
Each unit asked once, leaf units first; without Premium NOT_PREMIUM and none asked; the app shows a failure when refused
```

```text
One click updates everything, or says it did not
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/WordsSwitchesAndFreshnessOverGraphQlTest\.cs

Updating\_every\_unit\_asks\_for\_each\_once\_and\_the\_leaf\_units\_first\; Without\_Premium\_no\_unit\_is\_updated\_and\_the\_answer\_says\_Premium\_is\_missing\; frontend\: updating every unit

```text
Two leaf units are asked in either order
```

###### Obligations

None.

##### Covers

P9

```text
Read the published API description
```

```text
Each replaced address is published and marked deprecated
```

```text
Script writers see what is going
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/WordsSwitchesAndFreshnessOverGraphQlTest\.cs

The\_published\_API\_marks\_a\_replaced\_address\_deprecated

```text
A marked address answers differently; the existing controller tests guard that
```

###### Obligations

None.

##### Covers

P1

```text
Check who imports the frontend module
```

```text
Only its entry is imported from outside; components and hooks import no module
```

```text
No change for the user
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/layerBoundaries\.enforcement\.test\.ts

layerBoundaries

None.

###### Obligations


##### Covers

P9

```text
Check the module boundaries of organisation set-up
```

```text
Boundaries hold
```

```text
No change for the user
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs

OrganisationSetupModuleBoundariesArchUnitTest

None.

###### Obligations


##### Covers

P9

```text
Compare the committed schema with the built one
```

```text
Equal, every field says how it checks access, no Team or Portfolio name
```

```text
No change for the user
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/CommittedGraphQlSchemaTest\.cs

CommittedGraphQlSchemaTest

None.

###### Obligations


### S2

##### Covers

P3

```text
A signed-in person without any role and without Premium asks for the blackout days and the recurring rules
```

```text
Both lists are the same as over REST, earliest first, with the rule summary
```

```text
Everyone signed in sees the calendar
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/BlackoutCalendarOverGraphQlTest\.cs

BlackoutCalendarOverGraphQlTest

```text
A request without any sign-in is answered too, or rules that start the same day come in another order than over REST
```

###### Obligations

None.

##### Covers

P2

```text
A signed-in person with no role tries each of the six calendar changes, with and without Premium
```

```text
Not allowed, nothing stored, nothing announced
```

```text
Only a System Admin changes the calendar
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/BlackoutCalendarOverGraphQlTest\.cs

Someone\_without\_the\_right\_changes\_nothing\_with\_or\_without\_Premium

```text
Some role below System Admin other than no role at all is let through
```

###### Obligations

None.

##### Covers

P2

```text
A System Admin without Premium tries each of the six calendar changes
```

```text
Refused as missing Premium with the sentence of today, nothing stored or announced
```

```text
The admin learns Premium is missing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/BlackoutCalendarOverGraphQlTest\.cs

Without\_Premium\_a\_System\_Admin\_changes\_nothing\_and\_is\_told\_why

```text
The REST address loses its own Premium check
```

###### Obligations

None.

##### Covers

P3

```text
A System Admin with Premium adds, edits and deletes a blackout period and a recurring rule
```

```text
Each change is what REST then answers and is announced exactly once
```

```text
Forecasts and charts follow the change
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/BlackoutCalendarOverGraphQlTest\.cs

BlackoutCalendarOverGraphQlTest

```text
A handler of the announcement is broken, or a create answers nothing about what it made
```

###### Obligations

None.

##### Covers

P3

```text
A System Admin with Premium sends dates in the wrong order, no weekday, an interval of zero weeks, or changes an entry that does not exist
```

```text
Refused as not accepted or not found with the sentence of today, nothing stored or announced
```

```text
The admin reads what to change
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/BlackoutCalendarOverGraphQlTest\.cs

BlackoutCalendarOverGraphQlTest

```text
An edit of an unknown entry that also has wrong dates answers another of the two sentences
```

###### Obligations

None.

##### Covers

P9

```text
The published REST document is read
```

```text
The eight calendar operations are marked deprecated
```

```text
Script writers learn the addresses are going
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/BlackoutCalendarOverGraphQlTest\.cs

The\_published\_API\_marks\_a\_replaced\_address\_deprecated

```text
The marked action answers differently than before; the existing controller tests watch that
```

###### Obligations

None.

##### Covers

P3

```text
An admin opens the calendar in Settings, with the server answering and with it failing
```

```text
Entries are listed on the named day without any REST call; a failure shows the could-not-load message
```

```text
Settings shows the calendar or says it could not
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/organisation\/blackoutCalendar\.test\.ts

lists the days and rules the server holds\; says the calendar could not be loaded

```text
A day is shifted only in a time zone west of UTC, or only one of the two lists fails and its message is lost
```

###### Obligations

None.

##### Covers

P3

```text
An admin adds, edits and deletes a period and a rule in Settings
```

```text
Exactly one change is sent with the entered days and weekdays, and the list is read again
```

```text
The list shows what the server holds
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/organisation\/blackoutCalendar\.test\.ts

sends each change and lists what the server then holds

```text
The list is read again for only one of periods and rules when both changed
```

###### Obligations

None.

##### Covers

P2

```text
The server refuses each of the six changes made in Settings
```

```text
The failure message of today is shown and no success follows
```

```text
The admin sees the change was not made
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/organisation\/blackoutCalendar\.test\.ts

says each change was not made when the server refuses it

```text
A refusal is turned into another error status while its sentence is kept
```

###### Obligations

None.

##### Covers

P3

```text
A unit's charts are opened
```

```text
The blackout days they hold are the ones the server answers, without the REST address
```

```text
Charts mark the days of the calendar
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/organisation\/blackoutCalendar\.test\.ts

gives the charts of a unit the blackout days of the server

```text
The chart itself fails to draw the days it holds, which the existing chart tests watch
```

###### Obligations

None.

##### Covers

P3

```text
The layer check runs
```

```text
No code outside a frontend module reaches past its entry
```

```text
No visible change
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/layerBoundaries\.enforcement\.test\.ts

layerBoundaries

```text
A crossing already on the allowed list is added to
```

###### Obligations


##### Covers

P3

```text
The module boundary check runs
```

```text
OrganisationSetup keeps its boundaries
```

```text
No visible change
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs

OrganisationSetupModuleBoundariesArchUnitTest

```text
A boundary the existing law does not name is crossed
```

###### Obligations


##### Covers

P3

```text
The committed schema is compared with the built one
```

```text
Byte equal and every field says how access is checked
```

```text
No visible change
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/CommittedGraphQlSchemaTest\.cs

CommittedGraphQlSchemaTest

```text
The app queries a field the committed schema lacks; the type build catches that
```

###### Obligations


### S3

##### Covers

P5

P9

```text
A signed-in person asks for the levels of an organisation with two and with three levels
```

```text
The same levels, words, order and unit counts as today
```

```text
Everyone reads the same level names
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/LevelsOverGraphQlTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/LevelsOverGraphQlTest\.cs

```text
the schema names a level from built-in words that happen to equal the stored ones; levels read only for someone with a licence is seen, one read needing a role is seen
```

###### Obligations

None.

##### Covers

P5

P9

```text
A signed-in person asks which connections map each level
```

```text
The same connection names per level as today
```

```text
An admin sees which level needs set-up
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/LevelsOverGraphQlTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/LevelsOverGraphQlTest\.cs

```text
a connection with no stored mapping is counted differently, because both sides share one query
```

###### Obligations

None.

##### Covers

P5

```text
Levels are read, added and removed before the start-up step, then read after it
```

```text
Ordinary errors first, the levels afterwards
```

```text
Pages fall back to built-in words
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/LevelsOverGraphQlTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/LevelsOverGraphQlTest\.cs

```text
rename before the levels are built is not asked
```

###### Obligations

None.

##### Covers

P9

```text
A System Admin and a person without the right ask for the upgrade notes
```

```text
All three lists as today for the admin, refused for the other
```

```text
Only an admin sees the notes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/LevelsOverGraphQlTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/LevelsOverGraphQlTest\.cs

```text
a unit whose connection is gone is not seeded, so its empty connection name is not seen
```

###### Obligations

None.

##### Covers

P5

```text
A person without the right adds, renames, removes and dismisses, with and without Premium
```

```text
Refused for the right, nothing stored; the same request goes through for an admin with Premium
```

```text
Nobody else changes the levels
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/LevelsOverGraphQlTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/LevelsOverGraphQlTest\.cs

```text
a right asked after the input is judged, for input that is valid
```

###### Obligations

None.

##### Covers

P5

```text
An admin with Premium adds a named level
```

```text
A third level with those four names
```

```text
The new level is there
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/LevelsOverGraphQlTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/LevelsOverGraphQlTest\.cs

```text
none declared
```

###### Obligations

None.

##### Covers

P2

P5

```text
An admin without Premium adds a second level, then a third
```

```text
The second is added, the third refused with today's sentence and nothing stored
```

```text
A third level needs Premium
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/LevelsOverGraphQlTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/LevelsOverGraphQlTest\.cs

```text
none declared
```

###### Obligations

None.

##### Covers

P5

```text
An add is sent without names, then with them
```

```text
The one without names is not taken
```

```text
No level appears unnamed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/LevelsOverGraphQlTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/LevelsOverGraphQlTest\.cs

```text
none declared
```

###### Obligations

None.

##### Covers

P5

```text
An add and a rename with blank names
```

```text
Refused with today's sentence naming the fields, nothing stored
```

```text
The admin learns which name is missing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/LevelsOverGraphQlTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/LevelsOverGraphQlTest\.cs

```text
only two of the four fields are tried blank
```

###### Obligations

None.

##### Covers

P2

P5

```text
An admin renames a level with and without Premium
```

```text
Renamed with it; without it refused as missing Premium, nothing stored
```

```text
Renaming needs Premium
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/LevelsOverGraphQlTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/LevelsOverGraphQlTest\.cs

```text
none declared
```

###### Obligations

None.

##### Covers

P5

```text
An admin renames a level that does not exist
```

```text
Not found, today's sentence without a REST address, nothing stored
```

```text
The admin learns the level is not there
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/LevelsOverGraphQlTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/LevelsOverGraphQlTest\.cs

```text
any wording that keeps the phrase about renaming one of the levels
```

###### Obligations

None.

##### Covers

P5

```text
The empty top level of two and of three levels is removed without Premium
```

```text
Exactly the top level is gone
```

```text
An empty top level can be removed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/LevelsOverGraphQlTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/LevelsOverGraphQlTest\.cs

```text
none declared
```

###### Obligations

None.

##### Covers

P5

```text
Removal of the leaf level, a level below the top, an unknown one and one holding units
```

```text
Each refused with today's sentence, nothing changed
```

```text
Only the empty top level goes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/LevelsOverGraphQlTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/LevelsOverGraphQlTest\.cs

```text
none declared
```

###### Obligations

None.

##### Covers

P5

```text
Add, rename and removal that lose to another admin
```

```text
Refused with today's sentence, nothing stored
```

```text
A change on stale levels does nothing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/LevelsOverGraphQlTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/LevelsOverGraphQlTest\.cs

```text
the other writer is simulated by a save that reports it was lost
```

###### Obligations

None.

##### Covers

P5

P9

```text
An admin dismisses one type note
```

```text
That line is gone, the others stay
```

```text
A dismissed note does not come back
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/LevelsOverGraphQlTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/LevelsOverGraphQlTest\.cs

```text
none declared
```

###### Obligations

None.

##### Covers

P5

```text
An admin dismisses a note that is not there
```

```text
Not found with today's sentence, nothing stored
```

```text
Nothing is hidden by mistake
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/LevelsOverGraphQlTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/LevelsOverGraphQlTest\.cs

```text
an unknown connection is not asked
```

###### Obligations

None.

##### Covers

P9

```text
The published REST description is read
```

```text
The seven replaced level addresses are deprecated
```

```text
Script writers learn the addresses are going
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/LevelsOverGraphQlTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/LevelsOverGraphQlTest\.cs

```text
none declared
```

###### Obligations

None.

##### Covers

P9

```text
A page needs the levels
```

```text
Read over GraphQL under the same query key, kept as long, none over REST
```

```text
Pages name the levels as before
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/organisation\/levelsAndUpgradeNotes\.test\.ts

Lighthouse\.Frontend\/src\/modules\/organisation\/levelsAndUpgradeNotes\.test\.ts

```text
a second component outside useLevels still asking REST
```

###### Obligations

None.

##### Covers

P9

```text
The levels cannot be read, then can
```

```text
The failure look, then the levels after Try again
```

```text
The page never looks like it has no levels
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/organisation\/levelsAndUpgradeNotes\.test\.ts

Lighthouse\.Frontend\/src\/modules\/organisation\/levelsAndUpgradeNotes\.test\.ts

```text
none declared
```

###### Obligations

None.

##### Covers

P9

```text
The levels table is opened
```

```text
Connection names or not set up yet per level, read over GraphQL
```

```text
An admin sees what needs set-up
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/organisation\/levelsAndUpgradeNotes\.test\.ts

Lighthouse\.Frontend\/src\/modules\/organisation\/levelsAndUpgradeNotes\.test\.ts

```text
none declared
```

###### Obligations

None.

##### Covers

P5

```text
An admin renames a level, accepted and refused
```

```text
New name shown after a re-read; could not save when refused
```

```text
The admin sees whether it was saved
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/organisation\/levelsAndUpgradeNotes\.test\.ts

Lighthouse\.Frontend\/src\/modules\/organisation\/levelsAndUpgradeNotes\.test\.ts

```text
the words of the app are not read again after a rename
```

###### Obligations

None.

##### Covers

P2

P5

```text
An admin adds a level, accepted and refused
```

```text
New level shown; the server's sentence when refused; levels read again both times
```

```text
The admin sees why an add was refused
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/organisation\/levelsAndUpgradeNotes\.test\.ts

Lighthouse\.Frontend\/src\/modules\/organisation\/levelsAndUpgradeNotes\.test\.ts

```text
none declared
```

###### Obligations

None.

##### Covers

P5

```text
An admin removes the top level, accepted and refused, also without choosing a row
```

```text
Row gone; could not save when refused; levels read again only when it holds units
```

```text
The count shown is current after a refusal
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/organisation\/levelsAndUpgradeNotes\.test\.ts

Lighthouse\.Frontend\/src\/modules\/organisation\/levelsAndUpgradeNotes\.test\.ts

```text
none declared
```

###### Obligations

None.

##### Covers

P5

```text
A viewer and then an admin open the page
```

```text
The viewer asks nothing; the admin sees all three kinds of note
```

```text
Only an admin sees the notes
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/organisation\/levelsAndUpgradeNotes\.test\.ts

Lighthouse\.Frontend\/src\/modules\/organisation\/levelsAndUpgradeNotes\.test\.ts

```text
the level number of a moved note is not involved
```

###### Obligations

None.

##### Covers

P9

```text
The notes cannot be read, then can
```

```text
The failure look, then the notes after Try again
```

```text
A failed load is not taken for no notes
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/organisation\/levelsAndUpgradeNotes\.test\.ts

Lighthouse\.Frontend\/src\/modules\/organisation\/levelsAndUpgradeNotes\.test\.ts

```text
the levels test of the same title covers the levels box, this one the notes box
```

###### Obligations

None.

##### Covers

P5

```text
An admin dismisses a type line, accepted and refused
```

```text
Line gone and notes read again; stays with could not save
```

```text
The admin sees whether the dismissal held
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/organisation\/levelsAndUpgradeNotes\.test\.ts

Lighthouse\.Frontend\/src\/modules\/organisation\/levelsAndUpgradeNotes\.test\.ts

```text
none declared
```

###### Obligations

None.

##### Covers

P9

```text
The frontend import rules are checked
```

```text
Only index.ts is imported from outside a module; components and hooks import no module
```

```text
No change the user sees
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/layerBoundaries\.enforcement\.test\.ts

Lighthouse\.Frontend\/src\/layerBoundaries\.enforcement\.test\.ts

```text
the module is not used at all; the level rows see that
```

###### Obligations


##### Covers

P9

```text
The set-up module boundaries are checked
```

```text
Every boundary law of the module holds
```

```text
No change the user sees
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs

```text
the fields are not built yet; the level rows see that
```

###### Obligations


##### Covers

P9

```text
The committed schema is compared with the built one
```

```text
Byte for byte equal, every field says how it checks access, no Team or Portfolio named
```

```text
No change the user sees
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/CommittedGraphQlSchemaTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/CommittedGraphQlSchemaTest\.cs

```text
the fields are not built yet; the level rows see that
```

###### Obligations


### S4

##### Covers

P6

```text
Someone signed in without a role asks for the mapping of a filled connection with a unit and three different default fields, on three levels, and of an untouched connection of each tracker
```

```text
The same types, unit counts (one of them above zero), versions, offered settings and defaults as the REST answer, each field in its own place, and whether the tracker uses item types
```

```text
Everybody sees how a connection is mapped
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/ItemTypesAndLevelDefaultsOverGraphQlTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/ItemTypesAndLevelDefaultsOverGraphQlTest\.cs

```text
the order of the offered settings differs
```

###### Obligations

None.

##### Covers

P6

```text
The mapping, or the units that read a type, are asked for a connection that does not exist, and the units are asked for a level that does not exist
```

```text
An error with the code for not found; for the level it names the level in today's words, without the REST address
```

```text
The page does not show an empty mapping, or nobody reading a type, for something that is gone
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/ItemTypesAndLevelDefaultsOverGraphQlTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/ItemTypesAndLevelDefaultsOverGraphQlTest\.cs

```text
the words for a missing connection change
```

###### Obligations

None.

##### Covers

P6

```text
Someone signed in without a role asks which types each tracker proposes
```

```text
The same levels and types as the REST answer for every tracker
```

```text
A new connection starts with the types the tracker knows
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/ItemTypesAndLevelDefaultsOverGraphQlTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/ItemTypesAndLevelDefaultsOverGraphQlTest\.cs

```text
none declared
```

###### Obligations

None.

##### Covers

P6

```text
Someone without the right asks who reads a type and tries each of the four changes, on an existing connection and on a missing one
```

```text
Not allowed every time, and nothing stored
```

```text
Only a System Admin changes a mapping, and nobody learns which connections exist
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/ItemTypesAndLevelDefaultsOverGraphQlTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/ItemTypesAndLevelDefaultsOverGraphQlTest\.cs

```text
the right is asked after a lookup that changes nothing and leaks nothing
```

###### Obligations

None.

##### Covers

P6

```text
A System Admin adds a type, asks who reads another one, and removes that one for the unit named
```

```text
The added type is listed, the removed one is gone, the unit is named with level, number and name and no longer reads the type
```

```text
The admin knows who stops reading before it happens
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/ItemTypesAndLevelDefaultsOverGraphQlTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/ItemTypesAndLevelDefaultsOverGraphQlTest\.cs

```text
the page is not told to read the mapping again
```

###### Obligations

None.

##### Covers

P6

```text
Types are chosen for a new connection, then chosen again
```

```text
The first choice is stored, the second is refused as changed meanwhile
```

```text
Types an admin stored are never replaced by a second start
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/ItemTypesAndLevelDefaultsOverGraphQlTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/ItemTypesAndLevelDefaultsOverGraphQlTest\.cs

```text
a blank type in the start list is refused with other words
```

###### Obligations

None.

##### Covers

P6

```text
A type is added or removed on a missing connection, a missing level, without a name, twice, where it is not listed, on a connection to cards, above the reach of the tracker, with an older version, or with other units than the ones found; a removal with the right units but an older version too
```

```text
Each is refused with its reason and today's sentence, without the REST address, and nothing is stored
```

```text
The admin reads what to do, and a change by someone else is never overwritten
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/ItemTypesAndLevelDefaultsOverGraphQlTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/ItemTypesAndLevelDefaultsOverGraphQlTest\.cs

```text
a refusal nobody named in this row changes its words
```

###### Obligations

None.

##### Covers

P7

```text
A System Admin saves defaults that leave some settings out and send others empty, then moves size, owner and dependency to three different fields, then sends size and owner empty, and saves the first defaults of an untouched level
```

```text
Left-out settings stay, empty ones are cleared, each field is read back in its own place, the estimation keeps its four parts
```

```text
Editing one setting never loses or swaps another
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/ItemTypesAndLevelDefaultsOverGraphQlTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/ItemTypesAndLevelDefaultsOverGraphQlTest\.cs

```text
the units that follow are told twice
```

###### Obligations

None.

##### Covers

P7

```text
A System Admin changes the parent sources and chooses to update now or only to save
```

```text
The units that follow are told to update only when that was chosen
```

```text
The admin decides when units update
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/ItemTypesAndLevelDefaultsOverGraphQlTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/ItemTypesAndLevelDefaultsOverGraphQlTest\.cs

```text
which units are told is wrong; the service tests cover that
```

###### Obligations

None.

##### Covers

P7

```text
Three defaults are sent together and none of them can be kept
```

```text
One refusal with the same three sentences as the REST answer, and nothing stored
```

```text
The admin corrects all reasons at once
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/ItemTypesAndLevelDefaultsOverGraphQlTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/ItemTypesAndLevelDefaultsOverGraphQlTest\.cs

```text
none declared
```

###### Obligations

None.

##### Covers

P7

```text
Defaults are saved on an older version, without the version, on a missing connection and on a missing level
```

```text
Changed meanwhile for the first two, not found for the others, and nothing stored
```

```text
Nobody overwrites a newer default
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/ItemTypesAndLevelDefaultsOverGraphQlTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/ItemTypesAndLevelDefaultsOverGraphQlTest\.cs

```text
none declared
```

###### Obligations

None.

##### Covers

P9

```text
The published schema is read
```

```text
The defaults of a connection speak of leaf and non-leaf units; the old word is gone
```

```text
One word for one thing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/ItemTypesAndLevelDefaultsOverGraphQlTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/ItemTypesAndLevelDefaultsOverGraphQlTest\.cs

```text
the order of the names changes
```

###### Obligations

None.

##### Covers

P9

```text
The published REST document is read
```

```text
The seven replaced addresses are still there and marked deprecated; the addresses for copying are not part of this row
```

```text
Script writers learn what is going while their scripts still work
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/ItemTypesAndLevelDefaultsOverGraphQlTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/ItemTypesAndLevelDefaultsOverGraphQlTest\.cs

```text
a copying address is marked too early
```

###### Obligations

None.

##### Covers

P6

```text
An admin opens the mapping of a connection in Settings
```

```text
Types per level, only the settings each level offers, write-back only where a level writes back; asked over GraphQL only, kept under the same key for the same time
```

```text
The screen looks as before
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/organisation\/itemTypesAndDefaults\.test\.ts

Lighthouse\.Frontend\/src\/modules\/organisation\/itemTypesAndDefaults\.test\.ts

```text
the mapping is asked once more than needed
```

###### Obligations

None.

##### Covers

P6

```text
The mapping cannot be read, then can
```

```text
The failure line, then the types after Try again
```

```text
The page never looks as if nothing were mapped
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/organisation\/itemTypesAndDefaults\.test\.ts

Lighthouse\.Frontend\/src\/modules\/organisation\/itemTypesAndDefaults\.test\.ts

```text
none declared
```

###### Obligations

None.

##### Covers

P6

```text
The server says a connection named Jira uses no item types, and one named Linear does
```

```text
Nothing to map for the first, the types for the second
```

```text
The screen follows the server, not the name of the tracker
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/organisation\/itemTypesAndDefaults\.test\.ts

Lighthouse\.Frontend\/src\/modules\/organisation\/itemTypesAndDefaults\.test\.ts

```text
the wizard still decides its step by the name
```

###### Obligations

None.

##### Covers

P6

```text
An admin adds a type; the change is accepted or refused
```

```text
The level, the type and the version are sent; a refusal keeps the dialog open with the could-not-save line; the mapping is read again either way
```

```text
The next change is decided on what is stored now
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/organisation\/itemTypesAndDefaults\.test\.ts

Lighthouse\.Frontend\/src\/modules\/organisation\/itemTypesAndDefaults\.test\.ts

```text
none declared
```

###### Obligations

None.

##### Covers

P6

```text
An admin removes a type after seeing who reads it; the removal is accepted or refused
```

```text
Exactly the units shown are confirmed; a refused removal says could not save and asks again who reads the type; the mapping is read again either way
```

```text
Nobody stops reading a type unseen
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/organisation\/itemTypesAndDefaults\.test\.ts

Lighthouse\.Frontend\/src\/modules\/organisation\/itemTypesAndDefaults\.test\.ts

```text
none declared
```

###### Obligations

None.

##### Covers

P6

```text
The units that read a type cannot be loaded, then can
```

```text
A line that they could not be loaded in the level's own word, with Retry; Remove stays off until the units are shown; no could-not-save line
```

```text
The admin knows nothing was saved or tried, and can go on
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RemoveItemTypeDialog\.couldNotLoad\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RemoveItemTypeDialog\.couldNotLoad\.test\.tsx

```text
Retry shows no spinner while it loads
```

###### Obligations

None.

##### Covers

P7

```text
An admin saves the parent sources, the estimation or a dependency field left empty
```

```text
Only that setting is sent, with the version it was read at and the answer to the update question; the mapping is read again
```

```text
Other settings of the level stay
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/organisation\/itemTypesAndDefaults\.test\.ts

Lighthouse\.Frontend\/src\/modules\/organisation\/itemTypesAndDefaults\.test\.ts

```text
an unchanged save is sent although nothing changed
```

###### Obligations

None.

##### Covers

P7

```text
A default is refused because someone changed it, or because it cannot be kept
```

```text
The reason is shown at that setting and the edit stays open; the first has the page's own sentence, the second the server's
```

```text
The admin sees where to correct what
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/organisation\/itemTypesAndDefaults\.test\.ts

Lighthouse\.Frontend\/src\/modules\/organisation\/itemTypesAndDefaults\.test\.ts

```text
none declared
```

###### Obligations

None.

##### Covers

P6

```text
An admin creates a connection and drops one proposed type; storing the types is accepted or refused
```

```text
The proposal for that tracker is shown; the chosen types are stored after the connection exists; a refusal is shown and the wizard does not finish
```

```text
A new connection starts with the chosen types
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/organisation\/itemTypesAndDefaults\.test\.ts

Lighthouse\.Frontend\/src\/modules\/organisation\/itemTypesAndDefaults\.test\.ts

```text
none declared
```

###### Obligations

None.

##### Covers

P6

```text
The wizard that creates a connection decides whether to show the step with the item types
```

```text
It follows what the server says about the tracker, not its name
```

```text
The step appears for the trackers that use item types
```

##### Disposition

NotTested

```text
The design gives no answer about a tracker before a connection exists, and the server counts CSV among the trackers with item types, so following it would add a step for CSV that the user does not have today
```

architect

##### Covers

P9

```text
The imports of all frontend code are read
```

```text
Code outside a module imports only its entry file, and components and hooks import no module
```

```text
Later changes stay in one place
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/layerBoundaries\.enforcement\.test\.ts

Lighthouse\.Frontend\/src\/layerBoundaries\.enforcement\.test\.ts

```text
a screen still asks REST; the screen rows of this slice see that
```

###### Obligations


##### Covers

P9

```text
The dependencies of the set-up module are read
```

```text
The module keeps its boundaries
```

```text
Later changes stay in one place
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs

```text
a field answers wrong values; the other rows of this slice see that
```

###### Obligations


##### Covers

P9

```text
The committed schema and the schema the code builds are compared
```

```text
They are the same, every field says how it checks access, and no name speaks of Teams or Portfolios
```

```text
The app asks for what the server answers, on any level
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/CommittedGraphQlSchemaTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/CommittedGraphQlSchemaTest\.cs

```text
a field of this slice is missing from both; the other rows of this slice see that
```

###### Obligations


### S5

##### Covers

P8

```text
Preview the copy over GraphQL, with a copy that changes lists and one that is already the same
```

```text
The preview names the same versions, lists, removed types, units that stop reading and units left with none as the REST answer
```

```text
The admin sees exactly what a copy would change
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/MappingCopyOverGraphQlTest\.cs

The\_preview\_of\_a\_copy\_says\_what\_REST\_says

None.

###### Obligations

None.

##### Covers

P8

```text
Copy over GraphQL with the previewed versions and named units
```

```text
The target lists what was previewed, its defaults stay, the named units are narrowed
```

```text
The copy applies exactly what was shown
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/MappingCopyOverGraphQlTest\.cs

A\_copy\_stores\_exactly\_the\_previewed\_lists\_and\_leaves\_the\_rest\_of\_the\_target\_alone

None.

###### Obligations

None.

##### Covers

P8

```text
Preview and copy onto itself, across tracker kinds, and on a tracker without item types
```

```text
Both are refused with today's sentence and nothing is stored
```

```text
The admin learns why nothing can be copied
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/MappingCopyOverGraphQlTest\.cs

A\_pair\_that\_cannot\_be\_copied\_is\_refused\_for\_the\_preview\_and\_the\_copy

None.

###### Obligations

None.

##### Covers

P8

```text
Copy when already the same, with an older target or source version, or for other units
```

```text
Refused with its reason and today's sentence, nothing stored
```

```text
Nothing is copied that the admin did not see
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/MappingCopyOverGraphQlTest\.cs

A\_copy\_that\_no\_longer\_holds\_is\_refused\_and\_stores\_nothing

None.

###### Obligations

None.

##### Covers

P8

```text
Copy while another save of a narrowed unit lands between the copy reading it and saving it
```

```text
Refused as changed meanwhile with today's sentence, and nothing stored
```

```text
The admin is asked to look again, not shown an unexpected error
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/MappingCopyOverGraphQlTest\.cs

A\_copy\_that\_another\_save\_overtakes\_is\_refused\_as\_changed\_meanwhile

```text
A second database connection behaved differently; the other save goes through the copy's own connection
```

###### Obligations

None.

##### Covers

P8

```text
Preview and copy with a missing target, a missing source and both missing
```

```text
The refusal names the target when it is missing, else the source
```

```text
The admin knows which connection to pick again
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/MappingCopyOverGraphQlTest\.cs

The\_refusal\_names\_the\_connection\_that\_does\_not\_exist

None.

###### Obligations

None.

##### Covers

P8

```text
A signed-in person without the right previews and copies, with existing and missing connections
```

```text
Not allowed every time, nothing stored
```

```text
Nobody else learns which connections exist or changes a mapping
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/MappingCopyOverGraphQlTest\.cs

Only\_a\_System\_Admin\_previews\_or\_copies\_whether\_or\_not\_the\_connections\_exist

None.

###### Obligations

None.

##### Covers

P8

```text
Open the copy dialog and copy; see an already-same, a refused preview and a refused copy
```

```text
The dialog shows the preview, copies with both versions and the named units, offers no copy when already the same, says Could not copy when refused, reads the preview again after a refused copy, and calls no REST mapping address
```

```text
Copying looks and behaves as before
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/organisation\/mappingCopy\.test\.ts

copying the mapping of a connection

None.

###### Obligations

None.

##### Covers

P9

```text
Read the published API document
```

```text
The preview and copy addresses are marked deprecated
```

```text
Script writers learn the addresses are going
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/MappingCopyOverGraphQlTest\.cs

The\_published\_API\_marks\_a\_replaced\_address\_deprecated

None.

###### Obligations

None.

##### Covers

P8

```text
Check which frontend code reaches into a module
```

```text
Code outside a module imports only its entry, and components and hooks import no module
```

```text
Copying stays wired through the module's one entry
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/layerBoundaries\.enforcement\.test\.ts

the frontend layers

None.

###### Obligations


##### Covers

P8

```text
Check what the set-up module's code reaches
```

```text
The module keeps its boundaries
```

```text
No change the user sees; the module stays separate
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs

OrganisationSetupModuleBoundariesArchUnitTest

None.

###### Obligations


##### Covers

P8

```text
Compare the committed schema with the one the code builds
```

```text
They are equal and the schema names no Team or Portfolio
```

```text
The app and the server agree on the fields for preview and copy
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/CommittedGraphQlSchemaTest\.cs

CommittedGraphQlSchemaTest

None.

###### Obligations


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

#### E17

##### Promises

P2

```text
Trying to change a word, the calendar (a blackout day or a recurring rule) or a level name, a System Admin without Premium is refused and told that Premium is missing, and a person with Premium who is not a System Admin is refused. This holds in the app (control absent, disabled or refused) and in the public answer, and nothing changes.
```

```text
Neither public answer says which right a person without the System Admin right is missing: GraphQL says "You are not allowed to do this." and REST answers 403 without a text, as it did before. A person who misses both may be told only one of the two.
```

None.

None.

None.

#### E18

##### Promises

P6

```text
When someone else changed the item types of a level after the admin opened them, the change by that admin is refused and the admin is told that it was not saved, the public answer says that somebody else changed them in the meantime, and the change of the other person is kept, not overwritten.
```

```text
The dialog in the app does not say why: it says "Could not save. Try again.", as the user documentation states. Only one order of the two changes is tried, not two saves arriving at the same instant.
```

None.

None.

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
re-exam on 7d6e7827ff, probe words: after Blocked->Stuck and Cycle Time->Lap Time, Sam (view right on one unit only) sees in the browser Stuck and Lap Time Percentiles on that unit's metrics and 'Stuck Work Items' / 'Stuck since' in the dialog of its items; admin sees the same plus Lap Time and Stuck in unit settings and the same dialog; none of Sam's or the admin's visited unit pages still shows the old word (editor field labels on Structure & terms aside); untouched words unchanged.
```

### E2

met

#### Observations

```text
probe words section 4: every terminology read answered 500. Overview, unit page, unit metrics, unit settings, Structure & terms and Connection mapping opened with built-in words (Blocked, Cycle Time); no blank label or key; terminology editor section says Failed to load terminology configuration, rest of page usable.
```

### E4

met

#### Observations

```text
re-exam, probe calendar, Premium and sign-in on: nobody signed in gets 401 from the GraphQL calendar query, terminology, levels and connectionChoices queries, both REST reads and all seven calendar mutations; admin and Sam read both lists; Sam's changes all refused, nothing changed; admin's app and GraphQL changes stored and still there after reload. Without Premium (sign-in off) everyone reads. This supersedes the earlier observation of an anonymous GraphQL 200: the command had sent an administrator key on that read (stated by the coordinator, commit 7d6e7827ff subject 'the examine command asks without a key when nobody is signed in').
```

```text
probe calendar: admin added day and rule in app, still there after reload; Sam and no-Premium users read both; Sam all changes refused, nothing changed; admin create/edit/delete stored; invalid range refused 'Start date must be on or before end date.'; without Premium entries remain readable and Add buttons greyed.
```

### E5

met

#### Observations

```text
probe calendar-in-charts: after adding period+weekly rule the run charts, PBCs and cycle time scatterplot mark the days (0 to 7), after editing (11-12 days) and after deleting (0 again); forecast likelihood and dates moved and returned; no new sign-in.
```

### E6

met

#### Observations

```text
probe freshness-and-switches: fields named Teams/Portfolios/Programs; Portfolios set to 777 persisted after reload, others 240; Sam refused setDataFreshness, setOptionalFeature, refreshEveryUnit and REST refresh (403); admin started refresh from that page (refusal null); FeatureOrdering switch turned on, persisted; without Premium greyed with tooltip 'This feature requires a premium license.' and GraphQL NOT_PREMIUM for FeatureOrdering and UsageData. Public doc usagedata.md says Never send usage data is not in the Settings switch list; no free switch exists.
```

### E7

met

#### Observations

```text
probe freshness-and-switches: fields named Teams/Portfolios/Programs; Portfolios set to 777 persisted after reload, others 240; Sam refused setDataFreshness, setOptionalFeature, refreshEveryUnit and REST refresh (403); admin started refresh from that page (refusal null); FeatureOrdering switch turned on, persisted; without Premium greyed with tooltip 'This feature requires a premium license.' and GraphQL NOT_PREMIUM for FeatureOrdering and UsageData. Public doc usagedata.md says Never send usage data is not in the Settings switch list; no free switch exists.
```

### E8

met

#### Observations

```text
probe levels: top empty level removed in app, level added and renamed (Guilds/Aims) in app; after reload overview, Structure & terms and connection mapping show the current names for admin and for Sam (overview shows Guilds). Refused over GraphQL with readable reason and levels unchanged: non-top level ('Level 2 has a level above it...'), leaf level, top level with units ('Delete the 3 Programs first...'), Sam add/rename/remove ('You are not allowed to do this.'), third level without Premium ('More than two levels need a Premium license...', REST 403 same). Sam with view right opening /levels/1/units/1/settings by URL sees 'Error loading data. Please try again later.'
```

### E9

met

#### Observations

```text
probe levels: top empty level removed in app, level added and renamed (Guilds/Aims) in app; after reload overview, Structure & terms and connection mapping show the current names for admin and for Sam (overview shows Guilds). Refused over GraphQL with readable reason and levels unchanged: non-top level ('Level 2 has a level above it...'), leaf level, top level with units ('Delete the 3 Programs first...'), Sam add/rename/remove ('You are not allowed to do this.'), third level without Premium ('More than two levels need a Premium license...', REST 403 same). Sam with view right opening /levels/1/units/1/settings by URL sees 'Error loading data. Please try again later.'
```

### E10

met

#### Observations

```text
probe item-types: add in app persists after reload; remove dialog names Team Zenith and Team Voyager ('These Teams stop reading it'); Cancel changes nothing; confirm removes, persists; same on just-created CSV and Jira connections ('No Teams read it.'); Sam refused.
```

### E12

met

#### Observations

```text
probe item-types-trouble section 3: readers read refused: dialog 'The Teams that read it couldn't be loaded.' with Retry, Remove greyed; after Retry lists Team Zenith and Team Voyager, Remove enabled and removal works.
```

### E13

met

#### Observations

```text
probe defaults: GraphQL save of level 2 with four invalid entries beside a valid estimation answers one refusal listing all four reasons and stores nothing; on screen a single invalid save shows the reason and stores nothing; valid saves persist after reload. REST PUT .../levels/2/defaults with nonexistent field ids 987654 answers 204 and stores nothing.
```

### E14

met

#### Observations

```text
probe mapping-copy: dialog on Jira target offers only Jira source (not the CSV kind, not itself); preview lists types, removed Chore and Team Zenith stops reading, stored mapping unchanged; other kind, same connection, missing connection 987654, stale versions and Sam refused over GraphQL and REST; copy applies the previewed types, persists after reload, REST agrees.
```

### E15

met

#### Observations

```text
probe rest: 144 REST calls (Sam and admin with Premium, without Premium) answer the same as recorded from the commit before the GraphQL fields; app changes of word, blackout day and freshness read back equal over REST and GraphQL; all 34 listed addresses of this part are marked deprecated and their GraphQL replacement exists in the schema, none unmarked.
```

```text
probe freshness-and-switches: fields named Teams/Portfolios/Programs; Portfolios set to 777 persisted after reload, others 240; Sam refused setDataFreshness, setOptionalFeature, refreshEveryUnit and REST refresh (403); admin started refresh from that page (refusal null); FeatureOrdering switch turned on, persisted; without Premium greyed with tooltip 'This feature requires a premium license.' and GraphQL NOT_PREMIUM for FeatureOrdering and UsageData. Public doc usagedata.md says Never send usage data is not in the Settings switch list; no free switch exists.
```

### E16

met

#### Observations

```text
probe rest: 144 REST calls (Sam and admin with Premium, without Premium) answer the same as recorded from the commit before the GraphQL fields; app changes of word, blackout day and freshness read back equal over REST and GraphQL; all 34 listed addresses of this part are marked deprecated and their GraphQL replacement exists in the schema, none unmarked.
```

### E17

met

#### Observations

```text
re-exam, probe words-refused: Sam with Premium is refused for word, blackout day, recurring rule and level name (GraphQL 'You are not allowed to do this.', REST 403 empty, controls absent in app); admin without Premium refused with 'Access Denied: Premium Features Required' (GraphQL NOT_PREMIUM, REST 403) and greyed controls with a premium reason; stored words, calendar and levels unchanged.
```

### E18

met

#### Observations

```text
re-exam, probe item-types-trouble section 1-2: someone else adds Chore while the admin's page is open; admin's add of Spike is refused, dialog says 'Could not save. Try again.', GraphQL answers CHANGED_MEANWHILE 'The mapping or the units reading it changed since you looked. Load the mapping again and confirm.', REST 409 'Mapping changed meanwhile'; after reload Chore is there and Spike is not.
```
