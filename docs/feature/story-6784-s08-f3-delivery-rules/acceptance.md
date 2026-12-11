# Acceptance brief: story\-6784\-s08\-f3\-delivery\-rules

## Slices

### S1

##### Covers

P1

```text
Ask for a note a text that is nothing, a space, or a tab, return, line feed and non-breaking space mix
```

```text
Each blank text is refused with the words A note needs some text.
```

```text
Somebody who types no text for a note is told that a note needs some text
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryNoteTextRefusalTest\.cs

ANoteTextThatIsNullOrOnlyBlankSpace\_IsRefusedWithTheTextANoteNeedsSomeText

```text
A note text that skips the trim accepts a space-only text
```

###### Obligations





##### Covers

P1

```text
Look at how a note's text can be set from outside the note
```

```text
A note has no public way to set its text; only Write and Edit with the checked text value change it, and every such way takes that value
```

```text
No code path can save or change a note to a blank text, so a blank note cannot be made by a caller that forgot the check
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryNoteTextRefusalTest\.cs

ANoteTakesItsTextOnlyAsTheValue\_ItsTextHasNoPublicSetter

```text
A note that keeps a public Text setter, or a Write or Edit overload that takes a plain string, still passes the other rows
```

###### Obligations


##### Covers

P1

```text
Look at how a note is written and edited
```

```text
Every Write and Edit way in takes the checked text value
```

```text
A blank note cannot be written or edited in code
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryNoteTextRefusalTest\.cs

ANoteIsWrittenAndEditedOnlyWithTheValue\_NoWayInTakesAPlainTextInstead

```text
A string overload kept beside the value overload
```

###### Obligations


##### Covers

P1

```text
Look at how the checked text value is made
```

```text
The checked text value has no public constructor; it is made only through its refusing factory
```

```text
A blank note text cannot be made around the refusal
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryNoteTextRefusalTest\.cs

ANoteTextCanOnlyBeMadeThroughItsRefusingFactory\_ItHasNoPublicConstructor

```text
A public constructor that skips the refusal
```

###### Obligations


##### Covers

P1

```text
Add a note to a Delivery with no text, an empty text, a space, or a tab, return, line feed and non-breaking space mix
```

```text
The answer is 400 with the plain text A note needs some text.; no note is stored and no user profile is looked up or created
```

```text
The person is told a note needs text and nothing is left behind
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryNoteTextRefusalTest\.cs

AddingANoteWithNullOrBlankText\_AnswersBadRequestWithTheTextANoteNeedsSomeText\_AndLeavesNoNoteAndNoProfile

```text
A refusal that first looks up the author, which creates a profile, or one that lets spaces pass because it does not trim
```

###### Obligations


##### Covers

P1

```text
Author edits their own note to no text, an empty text, a space, or a tab, return, line feed and non-breaking space mix
```

```text
The answer is 400 with the plain text A note needs some text.; the note keeps its text and its last-edited time
```

```text
The note the person wrote stays as it was
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryNoteTextRefusalTest\.cs

EditingAOwnNoteToNullOrBlankText\_AnswersBadRequestWithTheTextANoteNeedsSomeText\_AndLeavesTheNoteAsItWas

```text
An edit that saves the blank text or stamps the edit time before refusing
```

###### Obligations


##### Covers

P1

```text
Author edits their own note to a text with blank space around words
```

```text
The note stores the text without the space around it
```

```text
A typed correction is saved neat
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryNoteTextRefusalTest\.cs

EditingAOwnNoteToTextWithBlankSpaceAround\_StoresTheTextWithoutThatSpace

```text
An edit that stores the text untrimmed
```

###### Obligations


##### Covers

P4

```text
Add a blank note to an archived Delivery
```

```text
The answer is 409 conflict, not 400
```

```text
The person is told the Delivery is closed, as before, not that the text is missing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryNoteTextRefusalTest\.cs

AddingABlankNoteToAnArchivedDelivery\_AnswersConflictAndNotBadRequest

```text
A text check placed before the archived check answers 400
```

###### Obligations


##### Covers

P4

```text
Edit a note of an archived Delivery to a blank text
```

```text
The answer is 409 conflict, not 400, and the note keeps its text and edit time
```

```text
The person is told the Delivery is closed, as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryNoteTextRefusalTest\.cs

EditingANoteOfAnArchivedDeliveryToBlankText\_AnswersConflictAndNotBadRequest\_AndLeavesTheNoteAsItWas

```text
A text check placed before the archived check answers 400
```

###### Obligations


##### Covers

P4

```text
Somebody who did not write a note edits it to a blank text
```

```text
The answer is 403 forbidden, not 400, and the note is unchanged
```

```text
The person is told they may not change the note, as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryNoteTextRefusalTest\.cs

EditingSomebodyElsesNoteToBlankText\_AnswersForbiddenAndNotBadRequest\_AndLeavesTheNoteAsItWas

```text
A text check placed before the who-may-edit check answers 400
```

###### Obligations


##### Covers

P4

```text
Edit a note that does not exist to a blank text
```

```text
The answer is 404 not found, not 400
```

```text
The person is told the note is not there, as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryNoteTextRefusalTest\.cs

EditingANoteThatDoesNotExistToBlankText\_AnswersNotFoundAndNotBadRequest

```text
A text check placed before the note lookup answers 400
```

###### Obligations


##### Covers

P4

```text
List the notes of a Delivery that holds a note stored with a blank text
```

```text
The stored blank note is listed with its blank text
```

```text
An older stored note is still shown, not hidden or failing the list
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryNoteTextRefusalTest\.cs

ANoteStoredWithBlankText\_IsStillListedWithItsBlankText

```text
A read path that validates the stored text drops or fails on the blank note
```

###### Obligations


##### Covers

P1

```text
Add a new Models type for the note text
```

```text
The note text value has its own row in the type catalogue and the list of types that move stays as it is
```

```text
none: a code-structure guard; the existing catalogue test observes it
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogueArchUnitTest\.cs

EveryModelsType\_HasExactlyOneCatalogueRow\_AndEveryRowNamesAModelsType

```text
A new Models type without a catalogue row
```

###### Obligations


##### Covers

P1

```text
Ask for a note text with blank space around words, and a plain text
```

```text
The text is kept without the space around it and keeps the space between words
```

```text
A typed text is saved neat
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryNoteTextRefusalTest\.cs

ANoteTextWithSomethingInIt\_IsKeptWithoutItsLeadingAndTrailingBlankSpace

```text
A trim that also removes inner space turns a b into ab
```

###### Obligations



##### Covers

P1

```text
Look at how a note can be made
```

```text
A note has no public constructor and Write is the only public way that returns one
```

```text
A blank note cannot be made with new DeliveryNote()
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryNoteTextRefusalTest\.cs

ANoteCanOnlyBeMadeThroughWrite\_ItHasNoPublicConstructorAndNoOtherPublicWayThatReturnsOne

```text
A public parameterless constructor that leaves the text blank
```

###### Obligations


### S2

##### Covers

P2

```text
Make a rule set from no conditions: a null list and an empty list
```

```text
Both are refused with: At least one rule condition is required for rule-based selection
```

```text
A rule set without a condition cannot be made
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRuleSetRefusalTest\.cs

ARuleSetWithoutConditions\_IsRefusedWithTheTextAtLeastOneRuleConditionIsRequired\_WhetherTheListIsNullOrEmpty

```text
A rule set that accepts an empty list but refuses null, or refuses with another text
```

###### Obligations



##### Covers

P2

```text
Make a rule set from two conditions
```

```text
Both conditions are kept in the order given and the version is the current schema version
```

```text
A rule set keeps the rules the person typed, in order
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRuleSetRefusalTest\.cs

ARuleSetWithTwoConditions\_KeepsBothInTheOrderGiven\_AndReadsAsTheCurrentSchemaVersion

```text
A rule set that keeps only the first condition or sorts them
```

###### Obligations



##### Covers

P2

```text
Make a rule set with the mode OR, or, Or, and, AND, null, empty and xor
```

```text
Only or in any letter case reads as or; every other text reads as and
```

```text
The mode of a rule is read as it always was
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRuleSetRefusalTest\.cs

ARuleSetReadsItsModeAsOrOnlyWhenItIsOrInAnyLetterCase\_AndAsAndForEverythingElse

```text
A rule set that reads xor or an empty mode as or, or compares the mode case-sensitively
```

###### Obligations



##### Covers

P2

```text
Look at how a rule set can be made: its public constructors and public static members that return one
```

```text
There is no public constructor and no way besides Of
```

```text
No code can make a rule set that skips the refusal
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRuleSetRefusalTest\.cs

ARuleSetCanOnlyBeMadeThroughItsRefusingFactory\_ItHasNoPublicConstructorAndNoSecondPublicWay

```text
A rule set that keeps a public constructor or a second public factory beside Of
```

###### Obligations


##### Covers

P2

```text
Look at how a Delivery takes its rules
```

```text
Delivery takes its rules only as the rule set value; no way in takes plain JSON text
```

```text
No code can give a Delivery rules without the refusal
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRuleSetRefusalTest\.cs

ADeliveryTakesItsRulesOnlyAsTheRuleSetValue\_NoWayInTakesPlainRuleJsonText

```text
A Delivery that keeps a string overload beside the value
```

###### Obligations


##### Covers

P2

```text
Create a rule-based Delivery on a premium license with null rules and with an empty list
```

```text
400 with At least one rule condition is required for rule-based selection; no Delivery is added or saved
```

```text
A Delivery without a rule is refused with the same text as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRuleSetRefusalTest\.cs

CreatingARuleBasedDeliveryWithNullOrNoRules\_OnAPremiumLicense\_AnswersBadRequestWithTheTextAtLeastOneRuleConditionIsRequired\_AndAddsNothing

```text
A controller that answers 500 for null rules, answers another text, or adds the Delivery before refusing
```

###### Obligations


##### Covers

P2

```text
Update a hand-picked Delivery to rule-based on a premium license with null rules and with an empty list
```

```text
400 with At least one rule condition is required for rule-based selection; the Delivery stays chosen by hand and is not saved
```

```text
Editing a Delivery to rules without a rule is refused and changes nothing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRuleSetRefusalTest\.cs

UpdatingADeliveryToRuleBasedWithNullOrNoRules\_OnAPremiumLicense\_AnswersBadRequestWithTheTextAtLeastOneRuleConditionIsRequired\_AndLeavesItChosenByHand

```text
A controller that switches the mode before refusing, or answers 500 for null rules
```

###### Obligations


##### Covers

P4

```text
Create a rule-based Delivery with no rules on a free license
```

```text
403, not 400: the license is checked first
```

```text
A free license is told about the license, not about the rules
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRuleSetRefusalTest\.cs

CreatingARuleBasedDeliveryWithNoRules\_OnAFreeLicense\_AnswersForbiddenAndNotBadRequest

```text
A rule set built before the license check, which answers 400 on a free license
```

###### Obligations


##### Covers

P4

```text
Update a Delivery to rule-based with no rules on a free license
```

```text
403, not 400: the license is checked first
```

```text
A free license is told about the license, not about the rules
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRuleSetRefusalTest\.cs

UpdatingADeliveryToRuleBasedWithNoRules\_OnAFreeLicense\_AnswersForbiddenAndNotBadRequest

```text
A rule set built before the license check, which answers 400 on a free license
```

###### Obligations


##### Covers

P4

```text
Create a rule-based Delivery with an empty rule list in a Portfolio that does not exist
```

```text
400 with the rule text, not 404
```

```text
The rules are refused before the Portfolio is looked up
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRuleSetRefusalTest\.cs

CreatingARuleBasedDeliveryWithNoRulesInAPortfolioThatDoesNotExist\_AnswersBadRequestAndNotNotFound

```text
A controller that looks the Portfolio up before checking the rules
```

###### Obligations


##### Covers

P4

```text
Create a rule-based Delivery with no name and no rules
```

```text
400 with Name is required
```

```text
The first refusal is the missing name, as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRuleSetRefusalTest\.cs

CreatingARuleBasedDeliveryWithNoNameAndNoRules\_AnswersThatANameIsRequired

```text
A rule set built before the name is checked
```

###### Obligations


##### Covers

P4

```text
Create a rule-based Delivery dated in the past with no rules
```

```text
400 with Delivery date must be in the future
```

```text
The first refusal is the past date, as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRuleSetRefusalTest\.cs

CreatingARuleBasedDeliveryDatedInThePastWithNoRules\_AnswersThatTheDateMustBeInTheFuture

```text
A rule set built before the date is checked
```

###### Obligations


##### Covers

P4

```text
Update a Delivery to rule-based with no name and no rules
```

```text
400 with Name is required
```

```text
The first refusal is the missing name, as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRuleSetRefusalTest\.cs

UpdatingADeliveryToRuleBasedWithNoNameAndNoRules\_AnswersThatANameIsRequired

```text
A rule set built before the name is checked on update
```

###### Obligations


##### Covers

P4

```text
Release a Delivery that follows a Release to rules with no rules
```

```text
400 with the rule text; the Delivery still follows its Release and its version token is unchanged; nothing is saved
```

```text
A refused release leaves the Delivery following its Release
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRuleSetRefusalTest\.cs

ReleasingAFollowingDeliveryToRulesWithNoRules\_AnswersBadRequest\_AndLeavesItFollowingItsReleaseWithTheSameVersion

```text
A controller that releases the Delivery from its source before the rules are refused
```

###### Obligations


##### Covers

P2

```text
Create a rule-based Delivery with two conditions and the mode OR
```

```text
The stored rule JSON equals the old hand-built serialisation with mode or
```

```text
Saved rules look exactly as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRuleSetRefusalTest\.cs

CreatingARuleBasedDeliveryWithTwoConditionsAndModeOr\_StoresTheRulesAsTheyAlwaysWereWrittenWithModeOr

```text
A rule set that stores another mode text, another version or another condition order
```

###### Obligations


##### Covers

P2

```text
Create a rule-based Delivery with one condition and no mode
```

```text
The stored rule JSON equals the old hand-built serialisation with mode and
```

```text
Saved rules look exactly as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRuleSetRefusalTest\.cs

CreatingARuleBasedDeliveryWithOneConditionAndNoMode\_StoresTheRulesAsTheyAlwaysWereWrittenWithModeAnd

```text
A rule set that defaults the mode to or
```

###### Obligations


##### Covers

P4

```text
List the Deliveries of a Portfolio that holds a rule-based Delivery stored with no condition
```

```text
It is listed with no rules and the mode and
```

```text
A Delivery stored before the rule still shows up
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRuleSetRefusalTest\.cs

ARuleBasedDeliveryStoredWithoutAnyCondition\_IsStillListedWithNoRulesAndModeAnd

```text
A read that validates a stored rule set and fails or drops the Delivery
```

###### Obligations


##### Covers

P2

```text
Add a Models type, the rule set, and compare the compiled Models types with the catalogue rows
```

```text
Every Models type has exactly one catalogue row; the rule set needs its row and the list of types that move is unchanged
```

```text
A new type cannot join the model without a place in the catalogue
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogueArchUnitTest\.cs

EveryModelsType\_HasExactlyOneCatalogueRow\_AndEveryRowNamesAModelsType

```text
A rule set type added to Models with no catalogue row
```

###### Obligations


### S3

##### Covers

P3

```text
A source is made with a missing or empty key, a missing or empty reference, or neither
```

```text
It is refused with the text: A source-bound delivery must name the source it follows
```

```text
Nobody can make a Delivery follow a source without a name
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourceRefusalTest\.cs

ASourceWithAMissingOrEmptyKeyOrReference\_IsRefusedWithTheTextASourceBoundDeliveryMustNameTheSourceItFollows

```text
The refusal text is right but a second way to make a source skips it; the shape row catches that
```

###### Obligations






##### Covers

P3

```text
A source whose key and reference are only spaces is made and a Delivery is told to follow it
```

```text
The Delivery follows that source, spaces kept, as before
```

```text
A source name made of spaces is taken exactly as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourceRefusalTest\.cs

ASourceWhoseKeyAndReferenceAreOnlySpaces\_IsTaken\_AndTheDeliveryFollowsItWithThoseSpacesKept

```text
Only the space character is accepted and a tab is refused
```

###### Obligations


##### Covers

P3

```text
Look for any other public way to make or change a source
```

```text
There is none: no public constructor, no second factory, no outside setter, not a value with an empty default
```

```text
Nobody can get round the refusal in code
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourceRefusalTest\.cs

ASourceCanOnlyBeMadeThroughItsRefusingFactory\_ItHasNoPublicConstructorAndNoOtherPublicWay

```text
Another type hands out a source it made without the refusal
```

###### Obligations


##### Covers

P3

```text
Look for a public way to make a Delivery follow a source given as plain texts
```

```text
There is none; a Delivery takes only the source value
```

```text
Nobody can make a Delivery follow a source without a name in code
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourceRefusalTest\.cs

ADeliveryIsBoundOnlyByTheSourceValue\_NoPublicWayTakesAPlainKeyAndReference

```text
A public way takes the two plain texts wrapped in one array or tuple
```

###### Obligations


##### Covers

P3

```text
Create a source-bound Delivery without a key or without a reference on a premium license
```

```text
400 with the text A source-bound delivery must name the source it follows; no source is looked up and nothing is stored
```

```text
The person reads that the Delivery must name its source and no Delivery appears
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourceRefusalTest\.cs

CreatingASourceBoundDeliveryWithoutKeyOrReference\_AnswersBadRequestWithTheTextItMustNameItsSource\_AsksForNoSource\_AndStoresNothing

```text
The connection of the Portfolio is read before the refusal
```

###### Obligations


##### Covers

P4

```text
Create a source-bound Delivery without a key on a free license
```

```text
400 with the text about the source, not 403
```

```text
The person is told about the missing source before the license
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourceRefusalTest\.cs

CreatingASourceBoundDeliveryWithoutKey\_OnAFreeLicense\_AnswersBadRequestAndNotForbidden

```text
The license is read, but ignored, before the refusal
```

###### Obligations


##### Covers

P4

```text
Create a source-bound Delivery without a reference, without a name and with a past date
```

```text
400 with the text about the source
```

```text
The person is told about the missing source, not the name or the date
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourceRefusalTest\.cs

CreatingASourceBoundDeliveryWithoutReference\_WithNoNameAndAPastDate\_AnswersThatItMustNameItsSource

```text
The name and date are read, but ignored, before the refusal
```

###### Obligations


##### Covers

P4

```text
Create a source-bound Delivery whose key and reference are only a space, on a connection that offers no such source
```

```text
404 saying the Portfolio offers no such source
```

```text
The answer to a source made of spaces stays the one about the unknown source
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourceRefusalTest\.cs

CreatingASourceBoundDeliveryWhoseKeyIsOnlyASpace\_IsNotRefusedForIt\_ButAnswersNotFoundBecauseThePortfolioOffersNoSuchSource

```text
A key that is several spaces is shortened to one
```

###### Obligations


##### Covers

P3

```text
Update a hand-picked Delivery to source-bound with an empty key on a premium license
```

```text
400 with the text about the source; no source is looked up; the Delivery stays hand-picked with the same version
```

```text
The person reads that the Delivery must name its source and the Delivery is as it was
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourceRefusalTest\.cs

UpdatingAHandPickedDeliveryToSourceBoundWithoutKey\_OnAPremiumLicense\_AnswersBadRequestWithTheTextItMustNameItsSource\_AsksForNoSource\_AndLeavesItHandPickedWithTheSameVersion

```text
The Delivery is changed and put back, version included, before the refusal
```

###### Obligations


##### Covers

P3

```text
Update a Delivery that already follows a source with a missing key or an empty reference
```

```text
400 with the text about the source; it still follows the old source with the same version
```

```text
The refused edit leaves the Delivery following its source
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourceRefusalTest\.cs

UpdatingADeliveryThatAlreadyFollowsAnotherSourceWithoutKeyOrReference\_AnswersBadRequest\_AndLeavesItFollowingThatSourceWithTheSameVersion

```text
A note about publishing on that Delivery is lost without a version change
```

###### Obligations


##### Covers

P4

```text
Update a Delivery to source-bound without a reference on a free license
```

```text
400 with the text about the source, not 403
```

```text
The person is told about the missing source before the license
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourceRefusalTest\.cs

UpdatingADeliveryToSourceBoundWithoutReference\_OnAFreeLicense\_AnswersBadRequestAndNotForbidden

```text
The license is read, but ignored, before the refusal
```

###### Obligations


##### Covers

P4

```text
Update a Delivery that does not exist to source-bound without a source
```

```text
404, not 400
```

```text
The person is told the Delivery is missing, as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourceRefusalTest\.cs

UpdatingADeliveryThatDoesNotExistToSourceBoundWithoutKeyAndReference\_AnswersNotFoundAndNotBadRequest

```text
The text of the 404 changes
```

###### Obligations


##### Covers

P4

```text
Update a Delivery to source-bound without a source as somebody who may not change the Portfolio
```

```text
403, not 400
```

```text
Somebody without the right is refused as before, and learns nothing about the request
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourceRefusalTest\.cs

UpdatingADeliveryToSourceBoundWithoutKeyAndReference\_WithoutTheRightToChangeThePortfolio\_AnswersForbiddenAndNotBadRequest

```text
The right to another Portfolio is asked
```

###### Obligations


##### Covers

P3

```text
Release a Delivery from its source to hand-picked with empty source fields
```

```text
200, and the Delivery follows nothing
```

```text
The person can stop following a source as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourceRefusalTest\.cs

ReleasingADeliveryFromItsSourceToHandPickedWithEmptySourceFields\_AnswersOk\_AndItFollowsNothing

```text
The old reference stays on the released Delivery; existing Delivery tests catch that
```

###### Obligations


##### Covers

P4

```text
List the Deliveries of a Portfolio with a stored source-bound Delivery whose key is empty
```

```text
It is listed, source-bound, with its empty key
```

```text
An old Delivery that breaks the rule still shows
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourceRefusalTest\.cs

ASourceBoundDeliveryStoredWithAnEmptyKey\_StillLoadsAndIsListedWithItsEmptyKey

```text
The refresh of that Delivery fails
```

###### Obligations


##### Covers

P4

```text
Create a rule-based Delivery without a name
```

```text
400: Name is required
```

```text
The name is still asked for first on a Delivery that follows no source
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRuleSetRefusalTest\.cs

CreatingARuleBasedDeliveryWithNoNameAndNoRules\_AnswersThatANameIsRequired

```text
The name is also asked for on a source-bound Delivery; the row with no name and a past date catches that
```

###### Obligations


##### Covers

P3

```text
Compare the catalogue of model types with the model types
```

```text
The new source type has exactly one row
```

```text
The list of model types stays true
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogueArchUnitTest\.cs

EveryModelsType\_HasExactlyOneCatalogueRow\_AndEveryRowNamesAModelsType

```text
The row names the wrong owner; the other rows of that class catch that
```

###### Obligations



## Expectations

### Rows

#### E1

##### Promises

P1

```text
Adding or editing a Delivery note with empty text is refused with the same message as before, and the refused note is not listed afterwards.
```

```text
Not seen: the HTTP status code on the wire, the stored note row read back from the database, and any comparison with the wording used before the change.
```

None.

None.

None.

#### E2

##### Promises

P2

```text
Creating or editing a rule-based Delivery without a condition is refused with the same message as before, and the Delivery is not created or changed.
```

```text
Not seen: the HTTP status code on the wire, the stored rule row read back from the database, and any comparison with the wording used before the change.
```

None.

None.

None.

#### E3

##### Promises

P3

```text
Creating or editing a source-bound Delivery that does not name its source is refused with the same message as before, and a refused edit leaves the Delivery showing its earlier values.
```

```text
Not seen: the HTTP status code on the wire, the stored source columns read back from the database, and any comparison with the wording used before the change.
```

None.

None.

None.

#### E4

##### Promises

P4

```text
When one request breaks several rules, the refusal shown is the one that the same request gave before the change, not a refusal of a different rule.
```

```text
Not seen: which rule the earlier code checked first, since the promise does not name the order; no observed comparison with the code before the change; HTTP status codes.
```

None.

None.

None.

#### E5

##### Promises

P4

```text
A Delivery or note already stored with data that a rule now refuses still loads and is still listed.
```

```text
Not seen: stored rows read back from the database, and the rows inserted directly without going through the public interface; only what the public listing and load show.
```

None.

None.

None.

### Waivers

#### E4

```text
host, under the maintainer's permission for observation gaps
```

```text
2026-12-11T13:23:37Z
```

```text
The probes show test names and pass counts only; they cannot show the code before the change.
```

```text
The controller rows of DeliveryNoteTextRefusalTest, DeliveryRuleSetRefusalTest and DeliverySourceRefusalTest pin the order of answers; they were written and green before the change and are green unchanged after it.
```

## Charter

None.

## Examination

### E1

met

#### Observations

```text
Probe backend-tests DeliveryNoteTextRefusalTest: 24/24 passed. Passed names: null, empty, space and tab/CR/LF/space text on AddNote and on own-note UpdateNote answer BadRequest with the text A note needs some text, leaving no note and no profile; blank text on archived Delivery answers Conflict; blank update by non-author answers Forbidden; blank update of missing note answers NotFound; stored blank note is still listed with its blank text; text with padding around words is stored trimmed; Note text has no public setter and only a Write/Edit factory. Not visible from names: NBSP case, HTTP status on wire, DB row read-back, pre-change wording comparison.
```

### E2

met

#### Observations

```text
Probe backend-tests DeliveryRuleSetRefusalTest: 26/26 passed. Passed names: premium with null or empty rules answers BadRequest with At least one rule condition is required and adds nothing; free license with no rules answers Forbidden not BadRequest (create and update); no-name no-rules answers name required; unknown portfolio with no rules answers BadRequest not NotFound; past date with no rules answers date-in-future; following Delivery released to no-rules rules answers BadRequest and stays following with same version; one-condition and two-condition stores keep rules as before with mode And/Or; mode reads Or only for or in any case, And for and, else And (null, empty, xor); zero-condition stored rule Delivery still listed with no rules; Delivery takes rules only as rule-set value with no plain JSON text entry. Not visible from names: HTTP status on wire, stored rule row read from DB, pre-change wording comparison. Note: the stimulus listed no-condition-mode-null xor cases; names confirm mode cases only at unit level for rule set reading.
```

### E3

met

#### Observations

```text
Probe backend-tests DeliverySourceRefusalTest: 21/21 passed. Passed names: source-bound create or update with null/empty key or reference answers BadRequest with A source-bound delivery must name the source it follows, asks for no source, stores nothing; free license without key answers BadRequest not Forbidden; update of Delivery already following a source with no key/reference answers BadRequest and stays following same version; release to hand-picked with empty source fields answers Ok and follows nothing; hand-picked Delivery to source-bound without key answers BadRequest and stays hand-picked same version; whitespace-only key and reference accepted (follows with spaces kept); stored source-bound Delivery with empty key still loads and is listed; no public way takes plain key and reference. Ordering observed only as names: no-right-to-change-portfolio answers Forbidden not BadRequest; missing Delivery NotFound. Not visible from names: HTTP status on wire, stored source columns read from DB, resolver call count, pre-change wording or order comparison.
```

### E4

unmet

#### Observations

```text
Probe backend-tests DeliveryNoteTextRefusalTest: 24/24 passed. Passed names: null, empty, space and tab/CR/LF/space text on AddNote and on own-note UpdateNote answer BadRequest with the text A note needs some text, leaving no note and no profile; blank text on archived Delivery answers Conflict; blank update by non-author answers Forbidden; blank update of missing note answers NotFound; stored blank note is still listed with its blank text; text with padding around words is stored trimmed; Note text has no public setter and only a Write/Edit factory. Not visible from names: NBSP case, HTTP status on wire, DB row read-back, pre-change wording comparison.
```

```text
Probe backend-tests DeliveryRuleSetRefusalTest: 26/26 passed. Passed names: premium with null or empty rules answers BadRequest with At least one rule condition is required and adds nothing; free license with no rules answers Forbidden not BadRequest (create and update); no-name no-rules answers name required; unknown portfolio with no rules answers BadRequest not NotFound; past date with no rules answers date-in-future; following Delivery released to no-rules rules answers BadRequest and stays following with same version; one-condition and two-condition stores keep rules as before with mode And/Or; mode reads Or only for or in any case, And for and, else And (null, empty, xor); zero-condition stored rule Delivery still listed with no rules; Delivery takes rules only as rule-set value with no plain JSON text entry. Not visible from names: HTTP status on wire, stored rule row read from DB, pre-change wording comparison. Note: the stimulus listed no-condition-mode-null xor cases; names confirm mode cases only at unit level for rule set reading.
```

```text
Probe backend-tests DeliverySourceRefusalTest: 21/21 passed. Passed names: source-bound create or update with null/empty key or reference answers BadRequest with A source-bound delivery must name the source it follows, asks for no source, stores nothing; free license without key answers BadRequest not Forbidden; update of Delivery already following a source with no key/reference answers BadRequest and stays following same version; release to hand-picked with empty source fields answers Ok and follows nothing; hand-picked Delivery to source-bound without key answers BadRequest and stays hand-picked same version; whitespace-only key and reference accepted (follows with spaces kept); stored source-bound Delivery with empty key still loads and is listed; no public way takes plain key and reference. Ordering observed only as names: no-right-to-change-portfolio answers Forbidden not BadRequest; missing Delivery NotFound. Not visible from names: HTTP status on wire, stored source columns read from DB, resolver call count, pre-change wording or order comparison.
```

observation_gap

#### Waiver

None.

### E5

met

#### Observations

```text
Probe backend-tests DeliveryNoteTextRefusalTest: 24/24 passed. Passed names: null, empty, space and tab/CR/LF/space text on AddNote and on own-note UpdateNote answer BadRequest with the text A note needs some text, leaving no note and no profile; blank text on archived Delivery answers Conflict; blank update by non-author answers Forbidden; blank update of missing note answers NotFound; stored blank note is still listed with its blank text; text with padding around words is stored trimmed; Note text has no public setter and only a Write/Edit factory. Not visible from names: NBSP case, HTTP status on wire, DB row read-back, pre-change wording comparison.
```

```text
Probe backend-tests DeliveryRuleSetRefusalTest: 26/26 passed. Passed names: premium with null or empty rules answers BadRequest with At least one rule condition is required and adds nothing; free license with no rules answers Forbidden not BadRequest (create and update); no-name no-rules answers name required; unknown portfolio with no rules answers BadRequest not NotFound; past date with no rules answers date-in-future; following Delivery released to no-rules rules answers BadRequest and stays following with same version; one-condition and two-condition stores keep rules as before with mode And/Or; mode reads Or only for or in any case, And for and, else And (null, empty, xor); zero-condition stored rule Delivery still listed with no rules; Delivery takes rules only as rule-set value with no plain JSON text entry. Not visible from names: HTTP status on wire, stored rule row read from DB, pre-change wording comparison. Note: the stimulus listed no-condition-mode-null xor cases; names confirm mode cases only at unit level for rule set reading.
```

```text
Probe backend-tests DeliverySourceRefusalTest: 21/21 passed. Passed names: source-bound create or update with null/empty key or reference answers BadRequest with A source-bound delivery must name the source it follows, asks for no source, stores nothing; free license without key answers BadRequest not Forbidden; update of Delivery already following a source with no key/reference answers BadRequest and stays following same version; release to hand-picked with empty source fields answers Ok and follows nothing; hand-picked Delivery to source-bound without key answers BadRequest and stays hand-picked same version; whitespace-only key and reference accepted (follows with spaces kept); stored source-bound Delivery with empty key still loads and is listed; no public way takes plain key and reference. Ordering observed only as names: no-right-to-change-portfolio answers Forbidden not BadRequest; missing Delivery NotFound. Not visible from names: HTTP status on wire, stored source columns read from DB, resolver call count, pre-change wording or order comparison.
```
