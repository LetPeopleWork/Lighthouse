# ADR-304: A chart stands alone and shares its reads
Status: Accepted (2026-12-26)

**Builds on**: ADR-301 (GraphQL, module by module), ADR-302 (one metrics service for every unit).
**Amends**: ADR-301, by rule 13 below.

## Context

```text
One hook loads the data of the whole Metrics tab and one function draws every widget from it. A chart cannot be shown anywhere
else, and a click on a point of one chart finds its item in the answer of another. Reports with charts (Epic #6299) and Live mode
(#6687) need charts outside the tab. At the same time many widgets share an answer: the items in progress feed eight of them.
```

## Decision

```text
1. A chart is a hook and a body. Given a unit and a range, the hook names the reads the chart needs and gives its state (loading,
   failed, ready), its body, header, trend and the items behind it. Body and frame fetch nothing.
2. A read is one question to the server, written once with its fields and keyed by unit, range and choices. Charts that need the
   same answer share the read, so it is asked once.
3. A chart never takes data from another chart. An answer brings the items its chart can open.
4. The frame belongs to the place: WidgetShell on the Metrics tab, another one in a report.
5. An answer over days lists each item once, and per day only ids.
6. A metric a level does not have answers null. An empty list means there is nothing in the range.
7. A chart also lists its reads for a unit and a range. The Metrics tab keeps the reads of every category opened so far in use, and a
   chart does not ask on mounting, so going back to a category asks nothing again.

ADR-301 gets rule 13: A GraphQL answer is compressed only when every field asked for is marked as safe to compress. A change
never is. The mark is needed on every field a module adds to a type by extension, nested types included. An unmarked one, for
example with a secret or log text, keeps the whole answer uncompressed.
```

## Alternatives

```text
One query per chart with exactly its fields. The purest form of "a chart declares its fields", and it asks for the items in
  progress eight times on one page.
Keep the one hook and only change where it asks. Less work now, and #6299 would have to take it apart first.
One request for the whole page. Fewest requests, but the slowest chart holds up all others.
No compression, relying on listing each item once. Simpler, but lists of closed items over a long range stay large.
Compress every GraphQL answer, or every query. A new API key or log text could then be in a compressed answer, which REST avoids on
  purpose. A test that recognises such fields would have to guess by name.
```

## Consequences

```text
A chart can be placed in a report by giving it a unit and a range.
A read asks for the fields of all charts that share it, so one chart alone may get a few fields it does not draw.
While #6963 runs, the Metrics tab holds both kinds of charts.
```
