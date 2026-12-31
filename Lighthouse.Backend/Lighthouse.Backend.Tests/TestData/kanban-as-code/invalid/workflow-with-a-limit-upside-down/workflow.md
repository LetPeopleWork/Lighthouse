---
key: PAY
states:
  - { id: next, name: Next, category: todo }
  - { id: build, name: Build, category: doing }
  - { id: live, name: Live, category: done }
sle: { days: 8, probability: 85 }
wip: [{ states: [build], min: 4, max: 3 }]
---

## How we control WIP

Two items per person.

## Policies

Live: a customer can use it.
