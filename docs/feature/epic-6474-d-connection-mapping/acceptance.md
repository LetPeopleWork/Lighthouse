# Acceptance brief: epic\-6474\-d\-connection\-mapping

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
A System Admin sees a 'Connection mapping' tab in Organization after 'Structure & terms', with one sub-tab per connection named by its address; a non-admin never sees it, on any licence.
```

```text
Oracle may check tab presence for one role and licence; does not see ordering, naming by address, or non-admin/licence variants.
```

None.

None.

None.

#### E2

##### Promises

P1

```text
On a sub-tab, each level shows its item types as chips with '+ Add type'. Adding a type shows '{n} {Teams} on this connection could read it. None reads it until it is ticked.' and no unit reads it afterwards.
```

```text
Oracle sees the message at most; does not see that no unit's selection changed or that the count and configured terminology are right.
```

None.

None.

None.

#### E3

##### Promises

P1

```text
Removing a chip that units read first names the units that stop reading it plus 'To move it to another level, {Teams} must tick it again there.'; cancelling changes nothing; confirming makes those units stop reading it, and a unit left with no type is told it needs a type.
```

```text
Oracle may cover confirm only; does not see cancel leaving state intact or the left-with-none consequence for the user.
```

None.

None.

None.

#### E4

##### Promises

P1

```text
A type on both levels shows a warning on each chip and one line under the rows with the stated wording ('{type} is on both levels. Lighthouse is not meant to be used this way...'), using the user's own terminology; nothing blocks it.
```

```text
Oracle sees text presence; does not see per-chip placement, single line count, or terminology substitution.
```

None.

None.

None.

#### E5

##### Promises

P1

```text
A Linear connection's sub-tab reads 'Linear does not use types; nothing to map.' with no chips or add control.
```

```text
Oracle does not see absence of editing controls on Linear.
```

None.

None.

None.

#### E6

##### Promises

P1

```text
While the mapping loads the tab shows only a spinner; if it cannot load it shows 'Could not load the mapping.' with Try again, never an empty or stale mapping, and Try again recovers.
```

```text
Oracle sees states in isolation; does not see slow-connection transitions, absence of the old/empty mapping, or retry recovery.
```

None.

None.

None.

#### E7

##### Promises

P2

```text
'Copy mapping from…' appears on a non-Linear sub-tab only when another connection of the same tracker kind exists, and only for System Admins; Linear never shows it.
```

```text
Oracle may test one positive case; does not see hidden-when-none, cross-kind exclusion, or non-admin.
```

None.

None.

None.

#### E8

##### Promises

P2

```text
The dialog 'Copy mapping to {connection}' lets the admin pick a source and shows, per level, the resulting types, types removed, units that stop reading a type and units left with no type, before the 'Copy mapping' button.
```

```text
Oracle does not see completeness of the preview or that it precedes any change.
```

None.

None.

None.

#### E9

##### Promises

P2

```text
Confirming Copy replaces the target's mapping on both levels in one go, as removal plus add (units lose removed types, added types are read by none), shows the two-level warning where a type lands on both levels, and leaves the source unchanged.
```

```text
Oracle does not see atomicity across levels, source untouched, or unit side effects after the copy.
```

None.

None.

None.

#### E10

##### Promises

P2

```text
When the copy would change nothing the dialog says 'The mapping is already the same.' and Copy is disabled.
```

```text
Oracle does not see the disabled state or the equal-after-order/case edge.
```

None.

None.

None.

#### E11

##### Promises

P2

```text
The dialog shows a lone spinner while loading; when copying fails it shows 'Could not copy. Try again.', stays open, and the target mapping is unchanged.
```

```text
Oracle does not see dialog staying open or unchanged mapping after failure.
```

None.

None.

None.

#### E12

##### Promises

P3

```text
A Team's or Portfolio's settings and create wizard list the types its connection maps to the unit's level as checkboxes labelled 'From the {Team} level on this connection', with the both-levels warning on such a type; the unit can untick but offers no way to add a type, even for a System Admin.
```

```text
Oracle may check the list; does not see absence of an add path for admins or the warning in both Team and Portfolio forms.
```

None.

None.

None.

#### E13

##### Promises

P3

```text
Load from board ticks the board's types that are mapped and names the others ('{type} is not mapped on this connection. A System Admin can add it in Organization.').
```

```text
Oracle does not see unmapped types being left out of the selection or each one named.
```

None.

None.

None.

#### E14

##### Promises

P3

```text
Changing the connection keeps the types the new one maps on that level, names the dropped ones, and when none is left shows 'Pick at least one type.' with Save disabled.
```

```text
Oracle does not see kept-versus-dropped selection or Save disabled in the empty case.
```

None.

None.

None.

#### E15

##### Promises

P3

```text
The connection field is shown and pickable when several connections exist and hidden when only one exists; Linear units read 'Item types are not used by Linear' with no checkboxes.
```

```text
Oracle does not see hidden-field single-connection case or Linear variant.
```

None.

None.

None.

#### E16

##### Promises

P3

```text
While types load, read-only chips with a spinner show; if they cannot load, 'Could not load the types. Your selection is kept.' shows and the unit's existing selection is unchanged.
```

```text
Oracle does not see selection kept through failure or read-only state during loading.
```

None.

None.

None.

#### E17

##### Promises

P4

```text
First-run set-up shows '{Teams} work on {Work Items}, which roll up into {Features} of {Portfolios}.' in the user's terminology, with 'Rename in Organization' only for System Admins with Premium.
```

```text
Oracle does not see role/licence matrix or terminology substitution.
```

None.

None.

None.

#### E18

##### Promises

P4

```text
While no Portfolio exists, the set-up asks 'Do you also group {Teams} into {Portfolios}?' with 'Yes, {Teams} and {Portfolios}' and '{Teams} only — you can add the level above later in Organization.'; once a Portfolio exists the question is not shown.
```

```text
Oracle does not see disappearance once a Portfolio exists.
```

None.

None.

None.

#### E19

##### Promises

P4

```text
Choosing Teams only removes level 2, leaves out the Portfolio step and shortens the sentence to '{Teams} work on {Work Items}.'; choosing Yes keeps the Portfolio step and full sentence.
```

```text
Oracle does not see level 2 gone from the stored levels or the Yes path unchanged.
```

None.

None.

None.

#### E20

##### Promises

P4

```text
When the levels cannot be loaded, the set-up steps still show, without the sentence and without the choice.
```

```text
Oracle does not see that the flow remains usable on failure.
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
