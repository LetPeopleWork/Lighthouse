# Mutation testing: 7031 (Items jump levels)

Gate: 80 % kill rate on each module, on both stacks.

| Module | Score | Tested | Killed | Survived | Timeout | Wall clock |
| --- | --- | --- | --- | --- | --- | --- |
| Frontend, parent of an item (StrykerJS) | **94.74 %** | 38 | 36 | 2 | 0 | 57 s |

## Frontend

First run 86.84 %. Three new rows in `parentAddress.doubtfulLinks.test.ts` closed the three survivors of the rule: a link that
runs a script naming a web address, a server name that ends with the reference, and a reference right after the server name.

- **Accepted survivors:** two, both the `textDecoration` style of the link. It is looks only, and was there before.
- **Not mutated:** the four places that hand the item to the cell. Each is one property, and the approved test covers each place.
