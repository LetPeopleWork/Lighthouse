# Request: initiative-6935-reports-from-parts

source: requester-verbatim (maintainer, 2026-12-23, first message)

> I want to look at epics 6707, 6299, 6687. they are essentially coming from a customer (see comment in 6707) that built a "live mode" for their daily based off Lighthouse API data. would be cool if we manage to build something similar so they cna use lighthouse directly. the split in those epics is meaningful I think, but combined we should be able to (somewhat) replicate their system, but make it more "generic" so it has more uses.

source: requester-verbatim (maintainer, 2026-12-23, second message)

> just some thoughts, we dont have to 1:1 rebuild what they have. things like "Assignee" could be handled via additional fields. For sure we want the metrics in 6299, so we could show e.g. a Work item aging chart in this report, followed (perhaps) by going through the top X item (ordered by...).
>
> does that make sense? It's inspirational, and we want to support what they use, but not necessarily rebuild what they have right n ow. e.g. starting/closing questions may be interesting, but not for now...

source: requester-verbatim (maintainer, 2026-12-23, third message)

> one thought: even the now and then has already different "parts", the parts are what we can toggle  on and off, and in future (epic 6707) may also more specifically configure.
>
> On the "Needs attention" I think this will be part of the signals but we do that later. I think those "RAG Elements" signals brings will be cool, but it's something not for now.
>
> On the additional field, we may have a part that will allow us to show "detials" of a list (e.g we have the ordered list and then the option to show the details of that list by selecting what exactly we want to see?) tbd.

source: requester-verbatim (maintainer, 2026-12-23, fourth message)

> thoughts: people have asked about reports with charts, so this is better evidence thatn you assumed. it's also often used for powerpoitns/mgmt decks so reports here would serve great value.
>
> lets not get hung up on the assignee, i'd remove this (or better, accept as is) for now, we don't bother and see once we have af irst verison out.

source: host-summary (Epics #6707, #6299 and #6687 in Azure DevOps, read 2026-12-23)

- #6707: every report part gets settings for what it shows. Two measures per metric become the default on Then & Now, the
  others can be switched back on. A part can be clicked to open the items behind it. No item tables in the PDF; it links
  back to Lighthouse. Notes can be printed at the end. "What it is based on" (window, item types, filter) is open.
- #6299: a new report type; the user picks a time range and chooses from the charts Lighthouse has, with ready-made
  selections driven by a question. Live charts, existing widgets, no new chart components. Item-detail blocks come in here
  as parts. Community limit: one report per owner and report type (the Epic text still says two; D57 of Epic 5878 changed it).
- #6687: present a report full screen, one part at a time, by key press or on a timer (a hallway screen). A function of
  reports, not a mode elsewhere. An item table can be the content. A daily is a report, not a mode of its own.
- Order: #6707, #6299, #6687. Each Epic must be worth shipping alone.
- Trap: Then & Now freezes its Then values. A list of today's items for that window can disagree with the frozen number.

source: host-summary (DISCOVER, feature-delta.md beside this folder)

Evidence E1 to E6, maintainer decisions R1 to R8, what exists in the code today, and the questions left for DIVERGE.
