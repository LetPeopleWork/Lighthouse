# Acceptance brief: story\-7034\-words\-of\-the\-level

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
On a text about one unit, the unit name and its items use the word of that unit's level, on every level of an installation with Team, Portfolio and Strategy.
```

```text
Automated tests check only the texts they were written against; a text reached only after some click or only on a rarely opened page is not seen.
```

yes

None.

None.

#### E2

##### Promises

P2

```text
On a text that names several levels, each level of the installation appears by its own word, and a level the installation does not have never appears.
```

```text
Automated tests see only the level set they configure; a level set that differs from theirs, or a list on a page no test opens, is not seen.
```

yes

None.

None.

#### E3

##### Promises

P2

```text
On an installation with one level only, a text that names several levels names just that one level, with its own word.
```

```text
The one-level case is seen only where a test provides a one-level organisation; the pages of an organisation with one level that a user opens are not checked.
```

yes

None.

None.

#### E4

##### Promises

P3

```text
While the levels are loading or cannot be read, texts about the two lowest levels show their unit word at once, texts about higher levels show no unit word, and no page waits for a word.
```

```text
Automated tests simulate a loading or failing state; a slow connection a user really has, or a page reopened after the levels arrive, is not seen.
```

yes

yes

None.

#### E5

##### Promises

P4

```text
Running the project's own check command fails when code reads the unit or item terms directly or types a unit word into a text, unless that file is on the list, and a file taken off the list is not put back.
```

```text
The check matches only the patterns it was written for; a term read through another name or a text built in another way passes unseen.
```

yes

None.

None.

#### E6

##### Promises

P5

```text
Messages from the backend that a user reads show no unit word, on an installation with any number of levels.
```

```text
Only the backend messages a test triggers are checked; a message shown under a rare failure, or in a language or path no test covers, is not seen.
```

yes

None.

None.

### Waivers

None.

## Charter

None.

## Examination

None.
