# Acceptance brief: story\-6785\-s08\-f4\-features\-by\-id

## Slices

### S1

##### Covers

P4

```text
Read the database model EF builds and the members of a Delivery
```

```text
Nothing on a Delivery leads to a Portfolio; today its Portfolio member does
```

```text
Nothing changes on screen; a Delivery is tied to its Portfolio by id alone
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/DeliveryKnowsItsPortfolioByIdTest\.cs

ADeliveryHoldsTheIdOfItsPortfolioAndCannotLoadThePortfolioItself

```text
The Delivery reached its Portfolio through a list or another entity; the rule on navigations between contexts catches that
```

###### Obligations


##### Covers

P4

```text
On SQLite, store a Portfolio with two Deliveries and another with one, and delete the first Portfolio
```

```text
Only the other Portfolio's Delivery is left
```

```text
Deleting a Portfolio removes its Deliveries and touches no other Portfolio's
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/DeliveryKnowsItsPortfolioByIdTest\.cs

DeletingAPortfolioDeletesItsDeliveriesAndKeepsThoseOfAnotherPortfolio

```text
The cascade were lost on PostgreSQL only; the check that the model needs no migration covers both databases
```

###### Obligations

None.

##### Covers

P4

```text
Read the Deliveries of one of two Portfolios
```

```text
Exactly that Portfolio's Deliveries, each with its Portfolio id
```

```text
A Portfolio shows its own Deliveries and no others
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/DeliveryKnowsItsPortfolioByIdTest\.cs

ReadingTheDeliveriesOfAPortfolioBringsOnlyItsOwnEachWithThatPortfoliosId

```text
The Deliveries came back in another order, which is not promised here
```

###### Obligations

None.

##### Covers

P4

```text
Read one Delivery by its id
```

```text
That Delivery, with the id of the Portfolio it was stored with
```

```text
A Delivery opens under the Portfolio it belongs to
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/DeliveryKnowsItsPortfolioByIdTest\.cs

ReadingOneDeliveryByItsIdSaysWhichPortfolioItBelongsTo

```text
Its Features were missing; that belongs to the slices about Features
```

###### Obligations

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
Showing Deliveries gives the same likelihood, dates, sizes, work left, Feature order and set of Teams lacking a forecast, in the Deliveries view, its metrics history and what is published to the source: named scenarios show each number, the order and the lacking Teams unchanged.
```

```text
Wire status codes, stored data read back and any comparison with the code before the change are not seen; only named scenario lines are.
```

None.

None.

None.

#### E2

##### Promises

P2

```text
Putting Features into a Delivery by hand, by rule, from its source and at a refresh gives the same Features and the same refusals; a Feature that left the Portfolio stays in the Delivery: named scenarios show the resulting Feature set and each refusal for each of the four ways.
```

```text
Refusal status codes and messages on the wire and stored links are not seen; only named scenario lines are.
```

None.

None.

None.

#### E3

##### Promises

P3

```text
An archived Delivery never changes its Features or numbers, also when a refresh is under way while it is archived, and earlier recorded days never change: named scenarios show the archived Features and numbers unchanged after a refresh and the earlier days unchanged.
```

```text
A true race between archive and refresh and stored history read back are not seen; only named scenario lines are.
```

None.

None.

None.

#### E4

##### Promises

P4

```text
Deleting a Feature, a Delivery or a Portfolio removes and leaves the same things, and no stored table changes: named scenarios show what each delete removes and what it leaves, and the model-unchanged probe shows no table change.
```

```text
Stored rows read back and comparison with the code before the change are not seen; the model-unchanged probe sees schema only, not data.
```

None.

None.

None.

#### E5

##### Promises

P5

```text
Showing Deliveries takes the same number of database reads however many Deliveries and Features there are: named scenarios show the read count with few and with many Deliveries and Features is equal.
```

```text
Read counts on the real database and real load times are not seen; only the scenario's counted reads are.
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
