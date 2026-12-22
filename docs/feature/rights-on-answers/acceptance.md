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

### Waivers

None.

## Charter

None.

## Examination

None.
