# Acceptance brief: story\-6757\-find\-api\-keys\-by\-id

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
A key created after the change is shown in the form lh_<id>_<secret>, and a request that sends exactly that value is signed in as the person who created it, not as anyone else.
```

```text
One new key signing in does not show that two keys of different owners never sign in as each other, that the value copied from the screen works unchanged, or what happens after the key is deleted.
```

None.

None.

None.

#### E2

##### Promises

P1

```text
Signing in with a new-form key takes about the same short time when many API keys are stored as when only one is stored, including for the key created last.
```

```text
A user can only time requests; the number of lookups and hashes is not observable, and a small stored set does not show the behavior at large counts. Internal cost belongs to candidate review.
```

None.

None.

None.

#### E3

##### Promises

P2

```text
A request with a new-form key that has an unknown ID, a wrong secret for a real ID, or a broken form is refused, and the status, body and headers of the answer are the same for all three, so the caller cannot tell which was wrong.
```

```text
Comparing answer content does not show whether response time still differs between an unknown ID and a known ID with a wrong secret. Broken forms are unlimited, so only the sampled ones (missing part, extra separator, empty, wrong characters) are judged.
```

None.

None.

None.

#### E4

##### Promises

P2

```text
Those refusals stay quick however many API keys are stored, and many of them in a row neither slow down nor use up the limit on slow checks.
```

```text
Timing from outside cannot prove that no slow hash ran; it only shows no visible delay at the stored counts that were tried.
```

None.

None.

None.

#### E5

##### Promises

P3

```text
The API key list shows a Key column directly after Name; for each new key it shows the same beginning as the key that was shown at creation, followed by ... (for example lh_ab12cd34...).
```

```text
Seeing the column for one new key does not show that rows never display another key start, how the column looks on a narrow screen, or what it shows while the list loads or fails to load.
```

None.

None.

None.

#### E6

##### Promises

P3

```text
A key in the old form shows a dash in the Key column, and after the creation dialog is closed the secret is not shown anywhere again, neither in the list nor after a reload.
```

```text
Looking at the screen does not show whether the secret is still sent in a response that the page does not display, or appears in logs. The list after an old key has been used for the first time needs a separate look.
```

None.

None.

None.

#### E7

##### Promises

P4

```text
A key issued before the change still signs in its owner after the upgrade, with no action by the user, on the first use and on every later use.
```

```text
One old key on one upgraded store does not show that every old key survives, on each supported database, or across a restart between the first and a later use.
```

None.

None.

None.

#### E8

##### Promises

P4

```text
After the first successful use of an old key, later requests with it are answered about as fast as with a new key and keep working when the limit on slow checks is used up; a failed attempt does not give it this status.
```

```text
The one lookup and one fast hash are not observable; timing and behavior under the used-up limit are only indirect signs. A small set of stored keys can hide a remaining slow scan.
```

None.

None.

None.

#### E9

##### Promises

P5

```text
When two requests send a not yet used old key at the same moment, both are signed in with no error, and the next use is signed in and quick.
```

```text
Two requests sent together from outside may not truly overlap inside the product, so a passing run does not rule out a rare race; more than two simultaneous first uses are not promised or judged.
```

None.

None.

None.

#### E10

##### Promises

P6

```text
While an old key not yet used after the upgrade exists, old-form keys that need the slow check beyond the allowed number within a minute are answered with too many attempts, quickly, instead of an ordinary refusal or a sign-in.
```

```text
The promise names no number and does not say whether the limit is per caller or for the whole server, or when it opens again; one burst from one caller does not settle these. That no slow hash is spent can only be inferred from quick answers.
```

None.

yes

None.

#### E11

##### Promises

P7

```text
While the limit on slow checks is used up, a valid new-form key and an old key already used after the upgrade are both signed in as usual.
```

```text
Checking one key of each kind right after a burst does not show they stay unaffected during a sustained flood, or that signing in other ways is unaffected.
```

None.

yes

None.

#### E12

##### Promises

P8

```text
The user documentation describes the form of a key, the Key column with the dash for old keys, that existing keys keep working and what happens on their first use, and the limit with the too many attempts answer; it agrees with what the product does.
```

```text
Finding the four topics in the text does not show that a reader can locate the page, that every other page mentioning API keys was updated, or that the statements match behavior under all conditions.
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
