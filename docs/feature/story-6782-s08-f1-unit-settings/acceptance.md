# Acceptance brief: story\-6782\-s08\-f1\-unit\-settings

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
A Team or Portfolio save or create with a staleness threshold below 0 days or above 365 days is refused with the staleness refusal text. A threshold of 0 days and a threshold of 365 days are accepted.
```

```text
Not observed: the HTTP status code on the wire, the stored row read back after an accepted save, and any before-change comparison. That no code path can build an out-of-range threshold except from a stored row is architectural, referred to candidate review, not judged here. Probe output shows refusal text only for the boundary values the named tests exercise.
```

None.

None.

None.

#### E2

##### Promises

P2

```text
A Team or Portfolio save or create whose state mappings the rules refuse is refused, and the refusal lists the same texts in the same fixed order each time the same bad mappings are sent. A valid set of state mappings is accepted.
```

```text
Not observed: the HTTP status code, the stored mapping row read back, and the list order before this change. Probe output shows the list only through named test scenarios, so an order defect in a rule combination no scenario names is not visible.
```

None.

None.

None.

#### E3

##### Promises

P3

```text
On a Premium license, a Team save or create with cycle times the rules refuse is refused with the cycle-time refusal list. Without a Premium license the same cycle times are accepted and not checked. Portfolio is not claimed here.
```

```text
Not observed: the HTTP status code, the before-change comparison, and any Portfolio behaviour. The license state is set by the test fixture, not by a public purchase path, so a live-license probe is not shown here.
```

None.

None.

None.

#### E4

##### Promises

P4

```text
When several settings of one save are wrong at once, the refusal shown is the first one in the rules fixed order, and that order does not change between saves of the same input.
```

```text
Not observed: the HTTP status code, the full order of rules beyond the scenarios named in probe output, and any before-change comparison. The promise does not name the order itself, so this row does not define it.
```

None.

None.

None.

#### E5

##### Promises

P4

```text
A stored Team or Portfolio whose setting breaks a rule still loads, is still listed, and still charts. Saving it keeps the forgiveness it had before this change: a save that was accepted without the rule being checked stays accepted, and a save that was refused stays refused.
```

```text
Not observed: the stored row read back, the HTTP status code, and any before-change comparison. The promise does not say exactly which bad values are forgiven on save, so this row does not define that boundary; it is a question for the maintainer and design, not a probe result.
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
