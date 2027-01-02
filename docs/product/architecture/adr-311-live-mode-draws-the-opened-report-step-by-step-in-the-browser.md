# ADR-311: Live mode draws the opened report step by step, in the browser

- **Status**: Proposed (2027-01-02)
- **Feature**: Epic #6687, Stories #7050 and #7051
- **Relies on**: ADR-271 (UI surfaces), ADR-304 (a chart stands alone), ADR-305 (metrics report), ADR-310 (notes as sections)

## Context

A report is to be presented full screen, one section at a time, and through the items of a list one by one. Nothing in the web app uses the
browser's full screen today. Charts forget their data as soon as nothing shows them. A later Story may let a report run by itself; it is not
designed.

## Decision

```text
1. Live mode is a full-screen dialog over the opened report page. It has no address of its own and the server does not know it.
2. One pure function makes the steps from the report's list of sections, its notes and the unit's charts, for every report type. The place in the
   steps is plain data, a section and perhaps an item, kept by id and not by number. A report with nothing to show is one step that says so.
3. The dialog fills the window. The whole page is put into the browser's full screen from the click on Present. If the browser refuses or
   cannot, the dialog stays as it is. Nothing else depends on full screen.
4. When full screen ends, live mode ends, whatever ended it. When the report page goes away, it leaves full screen, also if full screen
   starts only after that.
5. Only the current step is drawn. The report page stays drawn underneath and asks the same questions, so what it has read is there at once.
6. A key belongs to live mode only when nothing in the step has used it and the cursor is not in a field.
7. The items of a list are taken over once, when its section first is the current step and the list is ready, and stay as they are until live mode
   ends, together with the time their data was updated. A list is ready when its data is there and the read of its extra fields has ended, well or not.
8. Live mode draws with the same components as the report page, in a larger type.
```

## Alternatives

- **A route of its own**, as the print page has. It would give a link to live mode, which nobody asked for, and load the report a second
  time. A browser opens full screen only from a click, so a link could not do it anyway. **Rejected.**
- **Full screen for the dialog element only.** Menus, hints and popovers are drawn outside it and would not be seen. **Rejected.**
- **Draw the next step ahead, unseen.** It would show a little sooner, but unseen parts must be kept away from keyboard and screen reader, and no promise
  needs it. **Rejected.**
- **Draw all steps at once.** A report can hold many charts, all measuring and drawing at the start. **Rejected.**
- **Stay in live mode when a tracker link ends full screen**, in the window, with a button to go back. The maintainer wants one rule for every end of
  full screen. **Rejected.**
- **A screenshot or slides per section.** Live mode would show old numbers and lose the hints of the charts. **Rejected.**

## Consequences

- **Good**: no new endpoint, permission or stored data, except one switch for a list. A timer can later move the place.
- **Good**: what the page can show, live mode can show. A new kind of section needs one case in one component.
- **Bad**: a step whose chart the page below has not read yet shows its loading look first.
- **Bad**: in some browsers a tracker link ends live mode, and presenting again starts at the first section.
- **Bad**: browsers do not agree on full screen. The Standalone app's webviews are not tested. Rule 3 covers a refusal; a webview that says yes
  and does nothing ends as the filled window too.

## Enforcement

- Tests of the pure functions for steps, place, keys and items, without a render.
- Component tests: full screen refused, ended by the browser, page left during full screen; a step that loads or has failed can be passed.
- The existing module checks: live mode is inside the Reports module and uses Flow metrics through its `index.ts`.
