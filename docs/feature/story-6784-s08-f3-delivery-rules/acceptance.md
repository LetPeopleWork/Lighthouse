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

None.

## Charter

None.

## Examination

None.
