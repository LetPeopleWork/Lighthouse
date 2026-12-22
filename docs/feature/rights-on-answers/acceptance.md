# Acceptance brief: rights\-on\-answers

## Slices

### S1

##### Covers

P1

P2

```text
A reader who may open only the third-level unit opens an item of that unit with four children: one in that unit, one in no unit, two only in units they may not open.
```

```text
The two children they may open are listed, 2 are counted as left out, and neither the name nor the reference of the other two is anywhere in the answer.
```

```text
The reader sees their two children and learns that two more exist, not which.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/RightsOnAnswers\/ChildrenTheReaderMayOpenTest\.cs

The\_children\_the\_reader\_may\_not\_open\_are\_counted\_and\_not\_named\_under\_an\_item\_of\_a\_unit\_they\_may\_open

```text
An answer that also gives the number of a hidden child without its name or reference.
```

###### Obligations




##### Covers

P1

P2

```text
The same four children below an item that belongs to no unit.
```

```text
The same two children, 2 counted as left out, none of the hidden ones named.
```

```text
An item in no unit shows no more than any other item.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/RightsOnAnswers\/ChildrenTheReaderMayOpenTest\.cs

The\_children\_the\_reader\_may\_not\_open\_are\_counted\_and\_not\_named\_under\_an\_item\_in\_no\_unit

```text
A leak that needs a deeper parent chain than one item and its direct children.
```

###### Obligations


##### Covers

P1

```text
A child is held by one unit the reader may open and by one they may not.
```

```text
The child is listed and nothing is counted as left out.
```

```text
The reader keeps every child they have a right to.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/RightsOnAnswers\/ChildrenTheReaderMayOpenTest\.cs

A\_child\_held\_by\_a\_unit\_the\_reader\_may\_open\_and\_by\_one\_they\_may\_not\_is\_listed

```text
A rule that hides a child held by three or more units, only one of them open.
```

###### Obligations


##### Covers

P1

P2

```text
All children of the item are only in units the reader may not open, and a Team has a Work Item with the same parent.
```

```text
Nothing is listed, both children are counted, and neither the children nor the Work Item of the Team is named.
```

```text
The reader learns that there are children, and sees nothing else in their place.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/RightsOnAnswers\/ChildrenTheReaderMayOpenTest\.cs

An\_item\_whose\_children\_are\_all\_closed\_to\_the\_reader\_lists\_nothing\_and\_counts\_them\_all\_without\_falling\_back\_to\_Work\_Items\_of\_Teams

```text
A fall-back to something other than the Work Items of Teams that carries none of the names checked.
```

###### Obligations


##### Covers

P1

```text
Access rules are off and the item has the same four children.
```

```text
All four are listed and 0 are counted as left out.
```

```text
Everyone sees everything, as before.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/RightsOnAnswers\/ChildrenTheReaderMayOpenTest\.cs

Every\_child\_is\_listed\_and\_none\_is\_counted\_as\_left\_out\_when\_access\_rules\_are\_off

```text
A wrong decision, inside the rights service itself, on whether access rules are off: the service is replaced here and has its own tests.
```

###### Obligations


##### Covers

P1

```text
The item has no children but a Work Item of a Team the reader may not read.
```

```text
The Work Item is listed as before and 0 are counted as left out.
```

```text
The dialog of a Feature still shows its Work Items.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/RightsOnAnswers\/ChildrenTheReaderMayOpenTest\.cs

An\_item\_with\_only\_Work\_Items\_of\_Teams\_below\_it\_lists\_them\_and\_counts\_none\_as\_left\_out

```text
A change to a Work Item field other than its reference.
```

###### Obligations


##### Covers

P1

```text
The reader opens an item with four children in three units.
```

```text
The rights are asked at most twice: for the item and for all its children together.
```

```text
An item with many children opens as fast as one with few.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/RightsOnAnswers\/ChildrenTheReaderMayOpenTest\.cs

The\_readers\_rights\_are\_asked\_at\_most\_twice\_however\_many\_children\_there\_are

```text
One call that asks for units the item and its children do not belong to.
```

###### Obligations


##### Covers

P2

```text
From the Team's Feature list, the Portfolio's Feature list and a Delivery, the reader opens the children: two may be opened, three are hidden.
```

```text
The two rows, and below the table the plain text "3 more items you can't open", neither a link nor with an icon.
```

```text
The reader knows on each page that the list is not the whole.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/featureChildItemsDialog\.hiddenItems\.test\.tsx

\"3 more items you can\'t open\" stands as plain text under the children the reader may open

```text
The right line in an unsuitable colour or size.
```

###### Obligations


##### Covers

P2

```text
One child is hidden.
```

```text
The line reads "1 more item you can't open".
```

```text
The line reads as correct English for one item.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/featureChildItemsDialog\.hiddenItems\.test\.tsx

one hidden child reads \"1 more item you can\'t open\"

```text
The line for one hidden child above the table; the position is checked for three.
```

###### Obligations


##### Covers

P2

```text
All three children are hidden.
```

```text
Only "3 more items you can't open": no table and no "No items to display".
```

```text
The reader is not told that the item is empty.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/featureChildItemsDialog\.hiddenItems\.test\.tsx

only \"3 more items you can\'t open\" shows when the reader may open none of them\, without \"No items to display\"

```text
Another sentence beside the line that also claims emptiness in other words.
```

###### Obligations


##### Covers

P2

```text
None of the two children is hidden.
```

```text
The two rows and no line.
```

```text
Someone who may open everything sees the dialog as before.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/featureChildItemsDialog\.hiddenItems\.test\.tsx

no line shows under the children when none is hidden

```text
A line for zero in wording other than the agreed one.
```

###### Obligations


##### Covers

P2

```text
The Feature has no children at all.
```

```text
"No items to display" and no line.
```

```text
An empty Feature still says so.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/featureChildItemsDialog\.hiddenItems\.test\.tsx

a Feature with no children at all still reads \"No items to display\"\, with no line

```text
A line for zero in wording other than the agreed one.
```

###### Obligations


##### Covers

P2

```text
After an answer with three hidden children the reader closes the dialog, opens it again, and the new request first waits and then fails.
```

```text
While waiting: the spinner and no line. After the failure: "These Work Items couldn't be loaded. Close and reopen to try again." and no line.
```

```text
The reader never takes an old number for the current one.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/featureChildItemsDialog\.hiddenItems\.test\.tsx

the line of the last answer is gone while the children load again and when they couldn\'t be loaded

```text
An old count shown for a moment between two states, before the screen settles.
```

###### Obligations



##### Covers

P2

```text
The page reads an answer with one child and three left out.
```

```text
The child with its dates and estimate, and the number three.
```

```text
The dialog has every column it had and the number.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/services\/Api\/FeatureService\.test\.ts

should read the children the reader may open and how many were left out

```text
A child field that neither this child nor the released dialog uses being dropped.
```

###### Obligations

None.

##### Covers

P2

```text
The page reads an answer that lists a child without saying how many were left out.
```

```text
The answer is refused as unexpected.
```

```text
The reader sees that the children could not be loaded instead of a list passed off as whole.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/services\/Api\/FeatureService\.test\.ts

should refuse children that come without how many were left out

```text
A number that is present but negative.
```

###### Obligations

None.

##### Covers

P1

```text
The reader opens the children of an item that lies only in a unit they may not open.
```

```text
The item answers as not found.
```

```text
The reader does not learn that the item exists.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeaturesControllerTest\.cs

GetFeatureWorkItems\_WhenFeatureHasNoReadablePortfolio\_ReturnsNotFound

```text
A refusal whose message names the item: the test checks the kind of the answer only.
```

###### Obligations

None.

##### Covers

P1

```text
The reader opens the children of an item that does not exist.
```

```text
The answer is not found.
```

```text
The reader cannot tell a missing item from a closed one.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeaturesControllerTest\.cs

GetFeatureWorkItems\_FeatureDoesNotExist\_ReturnsNotFound

```text
A message that tells a missing item from a closed one: the test checks the kind of the answer only.
```

###### Obligations

None.

##### Covers

P2

```text
The reader may not open the unit that holds both children of an item, one of them done.
```

```text
The progress of the item stays 1 of 2.
```

```text
Progress is the same for every reader.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpperItemsReadTheirUnitsBelowTest\.cs

A\_unit\_the\_reader\_may\_not\_open\_is\_not\_named\_on\_the\_Change\_while\_its\_Epics\_still\_count\_in\_the\_whole

```text
A wrong progress on an item whose children are only partly hidden.
```

###### Obligations

None.

##### Covers

P1

```text
The published description of the interface is compared with the one the code builds.
```

```text
They are the same.
```

```text
Whoever builds on the interface reads what it really answers.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/OpenApiCommittedDocumentTest\.cs

Committed\_document\_equals\_the\_document\_the\_code\_builds

```text
A description that matches the code but explains the answer badly.
```

###### Obligations


### S2

##### Covers

P4

P5

```text
The reader opens each answer that lists items: work in progress, cycle times and size chart of a higher unit, work in progress and size chart of a Team, both Delivery previews, the item lists on three levels, the details of an item, of the item above it alone and of both together, an active and an archived Delivery.
```

```text
Each names Atlas and the readable higher unit where it carries one, never Comet or the other higher unit, and each Team reason counts 2 and names Atlas.
```

```text
Readers learn no unit name they may not read and still learn how many Teams hold an item back.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/RightsOnAnswers\/NamesTheReaderMayReadTest\.cs

An\_answer\_that\_lists\_items\_names\_only\_what\_the\_reader\_may\_read\_and\_counts\_every\_Team\_without\_history

```text
An answer reveals a hidden unit by its number only.
```

###### Obligations






##### Covers

P3

```text
The reader saves the settings of a unit that Comet owns as they were opened, and creates a unit owned by Comet.
```

```text
Neither answer names Comet; the saved settings still name Atlas.
```

```text
Saving settings shows no more names than opening them.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/RightsOnAnswers\/NamesTheReaderMayReadTest\.cs

The\_answer\_to\_saving\_settings\_does\_not\_name\_a\_Team\_the\_reader\_may\_not\_read

```text
The answer reveals the owning Team by its number only.
```

###### Obligations


##### Covers

P3

```text
The reader saves the settings of a unit whose owning Team they may not read.
```

```text
The unit still stores Comet as its owning Team.
```

```text
A save never clears an owner the person saving could not see.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/RightsOnAnswers\/NamesTheReaderMayReadTest\.cs

Saving\_the\_settings\_keeps\_an\_owning\_Team\_the\_reader\_may\_not\_read

```text
A reader who may read the owner can no longer clear it.
```

###### Obligations


##### Covers

P3

P4

P5

```text
With access rules off, the same answers are read, settings included.
```

```text
Every answer names both Teams and both higher units as before, and every Team reason counts 2 and names both.
```

```text
Without access rules nothing disappears from any answer.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/RightsOnAnswers\/NamesTheReaderMayReadTest\.cs

Every\_answer\_shows\_every\_name\_when\_access\_rules\_are\_off

```text
A single field that repeats a name found elsewhere in the same answer is empty.
```

###### Obligations




##### Covers

P4

```text
A system admin reads the work in progress of a higher unit, then a key of theirs limited to Atlas and that unit reads it.
```

```text
The admin sees every name; the key sees Atlas and that unit only.
```

```text
A limited key is no way around the names its limits hide.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/RightsOnAnswers\/NamesTheReaderMayReadTest\.cs

A\_key\_limited\_to\_Atlas\_and\_Storefront\_is\_shown\_no\_other\_name\_although\_its\_owner\_may\_read\_everything

```text
Another answer asks for the rights of someone other than the caller through a path the reader rows do not take.
```

###### Obligations





##### Covers

P4

```text
The reader opens a size chart with two items.
```

```text
The rights are asked once or twice in total.
```

```text
Long lists stay quick to open.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/RightsOnAnswers\/NamesTheReaderMayReadTest\.cs

The\_readers\_rights\_are\_asked\_at\_most\_twice\_however\_many\_items\_are\_listed

```text
A different answer asks once per item.
```

###### Obligations

None.

##### Covers

P5

```text
Atlas has a forecast and only Comet has none; the reader opens the Delivery.
```

```text
The Delivery and its item each count 1 Team and name none.
```

```text
Readers still learn that a Team holds the item back.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/RightsOnAnswers\/NamesTheReaderMayReadTest\.cs

An\_item\_of\_a\_Delivery\_held\_back\_only\_by\_a\_Team\_the\_reader\_may\_not\_read\_still\_says\_that\_one\_Team\_does

```text
The reason is lost on an archived Delivery only.
```

###### Obligations


##### Covers

P5

```text
The rights refuse Comet, the only Team without history of an item in the list.
```

```text
The row counts 1 Team and names none.
```

```text
The list tells a reader why there is no date without naming the Team.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperItemDatesAndProgressTest\.cs

A\_Team\_the\_reader\_may\_not\_read\_counts\_on\_an\_Epic\_row\_but\_is\_not\_named

```text
Only a row with several Teams names a hidden one.
```

###### Obligations


##### Covers

P5

```text
The rights refuse Comet, the only Team without history of a Delivery.
```

```text
The Delivery counts 1 Team and names none.
```

```text
The Delivery tells a reader why there is no date without naming the Team.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperItemDatesAndProgressTest\.cs

A\_Team\_the\_reader\_may\_not\_read\_counts\_on\_the\_Delivery\_but\_is\_not\_named

```text
Only a Delivery with several Teams names a hidden one.
```

###### Obligations


##### Covers

P5

```text
An archived Delivery stored only Comet.
```

```text
It counts 1 Team and names none.
```

```text
Old records reveal no hidden Team.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/RightsOnAnswers\/NamesTheReaderMayReadTest\.cs

An\_archived\_Delivery\_counts\_a\_stored\_Team\_the\_reader\_may\_not\_read\_without\_naming\_it

```text
The hidden name appears once a readable name is stored beside it.
```

###### Obligations


##### Covers

P5

```text
An archived Delivery stored Atlas and Nova; no Team is called Nova any more.
```

```text
It counts 2 Teams and names Atlas.
```

```text
A name nobody can check rights for is counted, not shown.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/RightsOnAnswers\/NamesTheReaderMayReadTest\.cs

An\_archived\_Delivery\_counts\_a\_stored\_Team\_that\_no\_longer\_exists\_without\_naming\_it

```text
Names are compared without regard to upper and lower case.
```

###### Obligations


##### Covers

P5

```text
Someone who may read every Team opens the archived Delivery that stored Atlas and Nova.
```

```text
It counts 2 Teams and names both.
```

```text
Those who may read everything keep the full record.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/RightsOnAnswers\/NamesTheReaderMayReadTest\.cs

An\_archived\_Delivery\_names\_a\_stored\_Team\_that\_no\_longer\_exists\_to\_a\_reader\_of\_every\_Team

```text
Reading every Team is recognised only while access rules are off.
```

###### Obligations


##### Covers

P5

```text
An archived Delivery stored no Team.
```

```text
Its list of reasons is there and empty.
```

```text
A Delivery that closed with a forecast does not read as one without.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/RightsOnAnswers\/NamesTheReaderMayReadTest\.cs

An\_archived\_Delivery\_that\_stored\_no\_Team\_gives\_no\_reason

```text
A stored empty list is treated differently from no list.
```

###### Obligations



##### Covers

P5

```text
The reader archives a Delivery that waits on Atlas and Comet.
```

```text
The stored record holds both names.
```

```text
Later readers with more rights still see the full record.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/RightsOnAnswers\/NamesTheReaderMayReadTest\.cs

Archiving\_a\_Delivery\_stores\_every\_Team\_without\_history\_also\_those\_the\_reader\_may\_not\_read

```text
Reading the archived Delivery rewrites the record.
```

###### Obligations


##### Covers

P5

```text
The page shows an item in the start column, the likelihood and the timeline, and an archived Delivery, that wait on 2 Teams, none of which may be named.
```

```text
Each still says there is no forecast and explains it with "No throughput history for 2 Teams."
```

```text
No blank tooltip, no start date and no bar for an item that cannot be forecast.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/teamsTheReaderMayNotRead\.test\.tsx

says \"\$says\" in the \$place and \"No throughput history for 2 Teams\.\" when no Team may be named

```text
The explanation is on the page but not reachable by keyboard.
```

###### Obligations


##### Covers

P5

```text
The same places show 3 Teams of which only Atlas may be named.
```

```text
Each says "No throughput history for Atlas and 2 more Teams."
```

```text
The reader does not take Atlas for the only Team without history.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/teamsTheReaderMayNotRead\.test\.tsx

says \"No throughput history for Atlas and 2 more Teams\.\" in the \$place when only Atlas may be named

```text
Another place that explains a missing forecast uses other words.
```

###### Obligations


##### Covers

P5

```text
The organisation calls its Teams Crews; Atlas and 1 or 2 more are without history.
```

```text
The words are "Atlas and 1 more Crew" and "Atlas and 2 more Crews".
```

```text
The sentence uses the words of the organisation, one or many.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/teamsTheReaderMayNotRead\.test\.tsx

are \"\%s\" where Teams are called Crews

```text
The sentence for no named Team ignores the words of the organisation.
```

###### Obligations


##### Covers

P5

```text
A Delivery with an item that waits on 2 Teams, none of which may be named, is exported.
```

```text
All four forecast dates of the item read "Cannot forecast".
```

```text
An exported report shows no unexplained empty dates.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/teamsTheReaderMayNotRead\.test\.tsx

exports \"Cannot forecast\" for each forecast date

```text
The likelihood of the item is exported wrongly.
```

###### Obligations


##### Covers

P5

```text
The start column shows an item whose only reason is that it has no Work Items.
```

```text
It keeps its forecast start and does not say "Cannot forecast".
```

```text
Only Teams without history take a start date away.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/teamsTheReaderMayNotRead\.test\.tsx

keeps the forecast start of an item that only has no Work Items yet

```text
The same item is treated wrongly on the timeline.
```

###### Obligations


##### Covers

P5

```text
The code that builds the view of an archived Delivery is checked for what it can reach.
```

```text
It reaches nothing it could work a number out from again.
```

```text
An archived Delivery keeps saying what it said on the day it closed.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ArchivedDeliveryReadPathArchUnitTest\.cs

ArchivedReadPath\_CannotReachAnythingItCouldRecalculateFrom

```text
The view reads the current names of the Teams through what it is handed.
```

###### Obligations


##### Covers

P4

```text
The entry points of the metrics are checked for how they gather forecasts.
```

```text
Each still gathers them through the one shared read.
```

```text
Every metrics list shows the same forecast for the same item.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsControllersHoldOnlyHttpConcernsArchUnitTest\.cs

EveryMetricsControllerGathersFeatureForecastsThroughTheFeatureForecastContext

```text
An entry point also asks for forecasts a second way.
```

###### Obligations


##### Covers

P5

```text
The published description of the interface is compared with the one the code builds.
```

```text
They are the same, the two added fields included.
```

```text
Whoever builds on the interface reads what it really answers.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/OpenApiCommittedDocumentTest\.cs

Committed\_document\_equals\_the\_document\_the\_code\_builds

```text
The fields were never added; the rows about item reasons and archived Deliveries fail then.
```

###### Obligations


##### Covers

P5

```text
The likelihood of an item waits on 3 Teams of which Atlas and Borealis may be named.
```

```text
It says "No throughput history for Atlas, Borealis and 1 more Team."
```

```text
The reader sees every name they may read and that one more Team is missing.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/teamsTheReaderMayNotRead\.test\.tsx

says \"No throughput history for Atlas\, Borealis and 1 more Team\.\" for the likelihood when two of three Teams may be named

```text
Three or more named Teams are joined wrongly with the number of the others.
```

###### Obligations


##### Covers

P3

```text
Atlas owns the unit; the reader opens its settings and saves them unchanged.
```

```text
Both answers show Atlas as the only Team at work and as the owner.
```

```text
The form looks the same after a save as before it.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/RightsOnAnswers\/NamesTheReaderMayReadTest\.cs

Saving\_the\_settings\_answers\_with\_the\_Teams\_and\_the\_owner\_the\_reader\_was\_shown

```text
A save that changes another setting answers with other Teams.
```

###### Obligations



##### Covers

P3

```text
Comet owns the unit; the reader opens its settings and saves them unchanged.
```

```text
Both answers show Atlas as the only Team at work and no owner.
```

```text
A save shows no Team that opening the settings left out.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/RightsOnAnswers\/NamesTheReaderMayReadTest\.cs

Saving\_the\_settings\_answers\_without\_the\_owner\_the\_reader\_was\_not\_shown

```text
The answer to creating a unit differs from opening it afterwards.
```

###### Obligations



##### Covers

P3

```text
Atlas owns the unit; the reader takes the owner away and saves.
```

```text
The unit stores no owning Team.
```

```text
Someone who sees the owner can still remove it.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/RightsOnAnswers\/NamesTheReaderMayReadTest\.cs

Saving\_the\_settings\_without\_an\_owning\_Team\_clears\_an\_owner\_the\_reader\_may\_read

```text
Clearing works only while access rules are on.
```

###### Obligations


##### Covers

P3

```text
Comet owns the unit, which the reader is not shown; the reader chooses Atlas and saves.
```

```text
The unit stores Atlas as its owning Team.
```

```text
A chosen owner is always the one that is stored.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/RightsOnAnswers\/NamesTheReaderMayReadTest\.cs

Saving\_the\_settings\_with\_another\_owning\_Team\_stores\_it\_also\_over\_an\_owner\_the\_reader\_may\_not\_read

```text
The reader is not told that there was another owner before.
```

###### Obligations


## Expectations

### Rows

#### E1

##### Promises

P1

```text
The list of the children of an item holds only the children the reader may open, also when the item itself belongs to no unit.
```

```text
A check of the answered list does not show what the dialog renders, or whether a child that was left out still appears by name somewhere else.
```

None.

None.

None.

#### E2

##### Promises

P2

```text
When children were left out, the children dialog accounts for them: it says "3 more items you can't open" ("1 more item you can't open" for one), and the progress of the item still counts all children.
```

```text
A component test works on data handed to the dialog; it does not show that the running product sends the right left-out number or a progress over all children to this reader.
```

None.

None.

None.

#### E3

##### Promises

P3

```text
The answer to saving the settings of a unit holds the names of only those Teams the reader may read, as the answer to reading the settings does.
```

```text
The answer to one save does not show what the settings page displays after saving, or whether saving as a reader with fewer rights keeps the stored link to the Teams that are not named.
```

None.

None.

None.

#### E4

##### Promises

P4

```text
The Metrics of a Team or of any higher unit, and the Delivery previews, name among the other units of an item only those the reader may open.
```

```text
A check of chosen answers does not show that every metric, every level of unit and every preview was asked, or how the page reads once unit names are left out.
```

None.

None.

None.

#### E5

##### Promises

P5

```text
An item or a Delivery that cannot be forecast still reads as not forecastable to a reader who may not read the Team behind it, and its reason keeps the count of Teams while naming only Teams the reader may read.
```

```text
A check of chosen answers or components does not show every place where the item or Delivery is shown, so one place could still read as forecastable or name a hidden Team.
```

None.

None.

None.

#### E6

##### Promises

P6

```text
A Team's Features Worked On list and Feature Size chart hold only the items the reader may open; an item the reader may not open leaves no name, size or timing in either of them.
```

```text
Titles and results of backend and frontend tests do not show the rendered page, or that no other part of those views (tooltip, legend, export, drill-down) still shows the left-out item.
```

None.

None.

None.

#### E7

##### Promises

P7

```text
When items were left out of those two views, the page says how many, with the instance's word for a Feature: '2 more Features you can't open', or '1 more Feature you can't open' for one.
```

```text
A component test works on a number and a term handed to it; it does not show that the running product sends the right left-out number to this reader, nor where on the page the note sits.
```

None.

None.

None.

#### E8

##### Promises

P7

```text
When items are left out, the number, footer and status of Features Worked On and the percentile lines of the Feature Size chart still count all items, while the status of the Feature Size chart judges only the items the reader may open.
```

```text
A check of chosen readers and chosen data does not show every footer, status and percentile line compared between a reader who sees all items and one who does not, nor a case where a left-out item alone would change the Feature Size chart's status.
```

None.

None.

None.

#### E9

##### Promises

P8

```text
The Feature picker of a Team's forecast offers only the items the reader may open.
```

```text
A check of the offered list does not show the picker as rendered, or whether a previously chosen item the reader may no longer open still appears by name.
```

None.

None.

None.

#### E10

##### Promises

P8

```text
In the Feature picker of a Team's forecast, the counts of the Team's own work are the same for a reader who may not open every item as for one who may.
```

```text
Chosen data does not show that every count in the picker was compared, in particular a count that belongs to an item left out of the offer.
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
