---
# The same rules, written out in lines.
key: "PAY"
states:
  - id: next
    name: &shown "Next: ready to pull"
    category: todo
  - id: build
    category: 'doing'
  - id: "no"
    name: *shown
    category: doing
  - id: 2026-11-02
    category: done
    retired: true
sle:
  days: 8
wip:
  - { states: [build, no], max: 3 }
  - { states: [next], min: 2, max: 5 }
---

## How we control WIP

Two items per person.

## Policies

Live: a customer can use it.
