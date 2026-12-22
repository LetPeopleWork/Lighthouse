# Product brief: rights\-on\-answers

## Request

```text
Fix findings 1 to 4 of the rights audit before the release: no answer names an item or a unit the reader may not open; hidden children of an item are counted, not named.
```

## Work

M

```text
A reader never learns about items or units they may not open, on any level.
```

### Rework

None.

## Promises

### P1

Outcome

```text
The list of an item's children holds only children the reader may open; the others are left out, also when the item itself belongs to no unit.
```

#### Amendment

None.

### P2

Outcome

```text
When children were left out, the dialog says how many: "3 more items you can't open" ("1 more item you can't open"), and the item's progress still counts all children.
```

#### Amendment

None.

### P3

Outcome

```text
Saving a unit's settings answers with the names of only those Teams the reader may read, as reading the settings does.
```

#### Amendment

None.

### P4

Outcome

```text
Metrics of a Team or of any higher unit and the Delivery previews name only those other units of an item that the reader may open.
```

#### Amendment

None.

### P5

Outcome

```text
The reasons why an item or a Delivery cannot be forecast name only Teams the reader may read; the count of Teams stays, and the item or Delivery still reads as not forecastable everywhere it is shown.
```

#### Amendment

None.

## Scope

None.

```text
Connection names in the levels overview stay readable to every signed-in user.
```

```text
Refresh status by unit number and the existence of a Delivery by its number stay as they are.
```

## Decisions

None.

## Journey

None.

## Slices

### S1

```text
The children dialog lists only items the reader may open and counts the rest
```

#### Promises

P1

P2

#### Depends on

None.

#### Slice work

None.

### S2

```text
Settings saves, metrics, previews and forecast reasons name only units the reader may open
```

#### Promises

P3

P4

P5

#### Depends on

None.

#### Slice work

None.
