# Acceptance brief: story\-6375\-s05g\-b\-roles\-without\-irepository

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
A developer reading any role port sees only the operations its production consumers call, with the same signatures as before, and no role port can be used where a generic IRepository<T> is expected.
```

```text
The oracle cannot see members declared but unused, or conversions reachable only through a base chain the check did not walk.
```

None.

None.

None.

#### E2

##### Promises

P2

```text
A developer outside the composition root cannot reach IRepository<T> from any production type: it is not public, and no public member signature names it.
```

```text
The oracle sees only the types it inspects; a signature that names it indirectly (generic argument, nested type) may escape it.
```

None.

None.

None.

#### E3

##### Promises

P3

```text
A user of the app sees the same behaviour: updaters update the same units, the licence guard counts the same teams and portfolios, and role ports accept and return no query or expression types.
```

```text
The oracle cannot see behaviour on data shapes or database providers it did not exercise, nor that the counting happens in the database.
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
