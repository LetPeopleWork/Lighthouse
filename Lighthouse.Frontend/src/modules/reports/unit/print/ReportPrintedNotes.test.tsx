import { type QueryClient, QueryClientProvider } from "@tanstack/react-query";
import {
	fireEvent,
	render,
	screen,
	waitFor,
	within,
} from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { deferred } from "../../../../tests/HeldMetricsService";
import {
	aMomentLater,
	aQueryClient,
	elementsPrintedAs,
	PREPARING,
	renderReadiness,
	THE_REPORT_COULD_NOT_BE_LOADED,
	thePrintPageIsReady,
	whatPrintAsksOf,
} from "../../../../tests/ReportPrintTestKit";
import {
	CHECKOUT,
	FOR_ONE_UNIT,
	FOR_SEVERAL_UNITS,
	renderTheStep,
	thenAndNow,
	theSectionsTerminology,
	tick,
} from "../../../../tests/ReportSectionsTestKit";
import {
	APOLLO,
	aRefusal,
	MADE_BY_A_NEWER_VERSION,
	NO_LONGER_EXISTS,
	readingOf,
} from "../../../../tests/ReportsTestKit";
import type { IReport, IReportOwner } from "../../models/Report";
import type { IReportNote } from "../../models/ReportNote";
import { reportOf } from "../../reportAnswers";
import answers from "../../samples/report-notes-in-pdf-answers.json";
import { reportNotesQueryKeyOf } from "../reportOwner";
import { requestWithNotes } from "../wizard/notesInPdf";
import type { PrintedReport } from "./bundleState";
import PrintSheet from "./PrintSheet";
import type { PrintPageLook } from "./printPageLook";
import type { PrintReadPort } from "./printReadPort";
import type { PrintTerms } from "./printTerms";
import ReportPrintBundle from "./ReportPrintBundle";
import ReportPrintContent from "./ReportPrintContent";

/**
 * The notes of a report in its PDF: printed after the sections when the report's creator asked for them, with or
 * without author names, and only as they are when the PDF is made. Notes that should be printed and cannot be read make
 * no PDF. The answers are the server's own; a backend test fails when it stops giving them.
 */

vi.mock("../../../../services/TerminologyContext", () => ({
	useTerminology: () => theSectionsTerminology(),
}));

type AnsweredReport = keyof Omit<typeof answers, "notes">;

/** The answered report as the app reads it, a copy of its own for each test. */
const theReport = (
	answer: AnsweredReport,
	owner: IReportOwner = CHECKOUT,
): IReport =>
	reportOf(
		structuredClone(
			answers[answer].data.unit.report.report,
		) as unknown as Parameters<typeof reportOf>[0],
		owner,
	);

const THE_NOTES: IReportNote[] = answers.notes.data.unit.report.report.notes;

const REPORT_IDS: Record<AnsweredReport, number> = {
	withNames: 4,
	withoutNames: 5,
	notPrinted: 6,
};

const THE_NOTES_WITH_NAMES = [
	"Notes",
	"Two people joined in October,\nso WIP went up on purpose.",
	"2026-12-20 · Ann Example · edited 2026-12-21",
	"We changed how we size Work Items.",
	"2026-12-02",
];

const THE_NOTES_WITHOUT_NAMES = [
	"Notes",
	"Two people joined in October,\nso WIP went up on purpose.",
	"2026-12-20 · edited 2026-12-21",
	"We changed how we size Work Items.",
	"2026-12-02",
];

/** What the reader saw on the screen a minute before the export, and what has been rewritten since. */
const AN_OLDER_NOTE: IReportNote = {
	id: 1,
	text: "Two people will join soon.",
	createdOn: "2026-12-20",
	lastEditedOn: null,
	authorDisplayName: "Ann Example",
	canModify: false,
};

const TERMS: PrintTerms = {
	getTerm: (key) => key,
	wordsOf: (level) =>
		level === CHECKOUT.level
			? { unitSingular: "Squad", unitPlural: "Squads" }
			: { unitSingular: "Programme", unitPlural: "Programmes" },
	itemWordsOf: () => ({
		itemSingular: "Work Item",
		itemPlural: "Work Items",
		childItemPlural: "Work Items",
		hasDefaultSize: false,
		sizedBy: null,
	}),
	isLoading: false,
	error: null,
	refetch: () => undefined,
};

type NotesRead = (
	owner: IReportOwner,
	reportId: number,
) => Promise<IReportNote[]>;

const aNotesRead = (read: NotesRead = () => Promise.resolve(THE_NOTES)) =>
	vi.fn<NotesRead>(read);

const theNetworkDropped = () =>
	Promise.reject(new Error("the network dropped"));

const UNIT_NAMES = new Map([
	[`${CHECKOUT.level}-${CHECKOUT.id}`, { name: "Checkout" }],
	[`${APOLLO.level}-${APOLLO.id}`, { name: "Apollo" }],
]);

/** Answers each report and each unit only under its own level and number, so a mix-up of the two finds nothing. */
const thePort = (getNotes: NotesRead): PrintReadPort =>
	({
		getReport: (owner: IReportOwner, reportId: number) => {
			const answer = (Object.keys(REPORT_IDS) as AnsweredReport[]).find(
				(name) => REPORT_IDS[name] === reportId,
			);
			return answer === undefined
				? Promise.reject(aRefusal(404, "not-found"))
				: Promise.resolve(theReport(answer, owner));
		},
		getUnit: (level: number, id: number) =>
			Promise.resolve(UNIT_NAMES.get(`${level}-${id}`) ?? null),
		getNotes,
	}) as unknown as PrintReadPort;

/** A cache that still counts the older note as current, as the app's does for five minutes. */
const aCacheWithTheOlderNoteOf = (
	reports: readonly PrintedReport[],
): QueryClient => {
	const cache = aQueryClient();
	for (const { owner, reportId } of reports) {
		cache.setQueryData(
			reportNotesQueryKeyOf(owner, reportId),
			[AN_OLDER_NOTE],
			{ updatedAt: Date.now() - 60_000 },
		);
	}
	return cache;
};

const theEffects = () => ({
	loadFonts: vi.fn(() => Promise.resolve("loaded" as const)),
	loadPicture: () => Promise.resolve("loaded" as const),
	setTitle: () => () => undefined,
});

const onItsSheet = (look: PrintPageLook, drawn: React.ReactNode) => (
	<PrintSheet ready={look.state === "ready"}>{drawn}</PrintSheet>
);

const openThePdfOf = (answer: AnsweredReport, getNotes: NotesRead) => {
	const reportId = REPORT_IDS[answer];
	const cache = aCacheWithTheOlderNoteOf([{ owner: CHECKOUT, reportId }]);
	const reads = thePort(getNotes);
	const effects = theEffects();
	const page = (timedOut: boolean) => (
		<QueryClientProvider client={cache}>
			<ReportPrintContent
				owner={CHECKOUT}
				reportId={reportId}
				reads={reads}
				terms={TERMS}
				effects={effects}
				timedOut={timedOut}
				renderSheet={onItsSheet}
			/>
		</QueryClientProvider>
	);
	const { rerender } = render(page(false));
	return { effects, runOutOfTime: () => rerender(page(true)) };
};

const openOnePdfOf = (
	reports: readonly PrintedReport[],
	getNotes: NotesRead,
) => {
	let latest: PrintPageLook | undefined;
	render(
		<QueryClientProvider client={aCacheWithTheOlderNoteOf(reports)}>
			<ReportPrintBundle
				reports={reports}
				reads={thePort(getNotes)}
				terms={TERMS}
				effects={theEffects()}
				renderSheet={(look, drawn) => {
					latest = look;
					return onItsSheet(look, drawn);
				}}
			/>
		</QueryClientProvider>,
	);
	return { theLook: () => latest };
};

/** Every piece of text a printed report holds after its last panel, hidden or not, in reading order. */
const whatFollowsThePanelsOf = (printedReport: HTMLElement): string[] => {
	// Every answered report shows WIP alone, so its panel is the last one, however the notes after it are marked up.
	const lastPanel = within(printedReport).getByRole("region", { name: "WIP" });
	const texts = document.createTreeWalker(printedReport, NodeFilter.SHOW_TEXT);
	const found: string[] = [];
	while (texts.nextNode()) {
		const text = texts.currentNode;
		const place = lastPanel.compareDocumentPosition(text);
		const isAfter =
			(place & Node.DOCUMENT_POSITION_FOLLOWING) !== 0 &&
			(place & Node.DOCUMENT_POSITION_CONTAINED_BY) === 0;
		if (isAfter && text.textContent?.trim()) found.push(text.textContent);
	}
	return found;
};

/** On paper each report is a table of its own, which carries its own line on every sheet. */
const thePrintedReports = () => elementsPrintedAs("table");

const whatFollowsThePanels = () =>
	thePrintedReports().map(whatFollowsThePanelsOf);

const theWholePage = () => document.body.innerHTML;

const theRetry = () => screen.queryByRole("button", { name: "Retry" });

/** Whether something that holds both texts, and not the third, may not be split by a page break. */
const staysOnOnePage = (text: string, line: string, notTheNext: string) => {
	const around: HTMLElement[] = [];
	for (
		let element = screen.getByText(line).parentElement;
		element !== null && !element.textContent?.includes(notTheNext);
		element = element.parentElement
	) {
		if (element.textContent?.includes(text)) around.push(element);
	}
	return around.some(
		(element) => whatPrintAsksOf(element, "break-inside") === "avoid",
	);
};

describe("the notes in the PDF of a report", () => {
	it("waits for the notes as they are now, never drawing older ones, and prints them after the sections", async () => {
		const now = deferred<IReportNote[]>();
		const getNotes = aNotesRead(() => now.promise);
		const { effects } = openThePdfOf("withNames", getNotes);

		await waitFor(() =>
			expect(getNotes).toHaveBeenCalledWith(CHECKOUT, REPORT_IDS.withNames),
		);
		await aMomentLater();
		expect(renderReadiness()).toBe("false");
		expect(screen.getByText(PREPARING)).toBeVisible();
		expect(theWholePage()).not.toContain(AN_OLDER_NOTE.text);
		expect(effects.loadFonts).not.toHaveBeenCalled();

		now.resolve(THE_NOTES);
		await thePrintPageIsReady();
		expect(whatFollowsThePanels()).toEqual([THE_NOTES_WITH_NAMES]);
		expect(screen.getByRole("heading", { name: "Notes" })).toBeVisible();
		const newest = screen.getByText(/^Two people joined in October/);
		expect(getComputedStyle(newest).whiteSpace).toMatch(/^pre/);
		expect(
			staysOnOnePage(
				THE_NOTES_WITH_NAMES[1],
				THE_NOTES_WITH_NAMES[2],
				THE_NOTES_WITH_NAMES[3],
			),
		).toBe(true);
	});

	it("leaves the author's name off the whole page when names are not wanted", async () => {
		openThePdfOf("withoutNames", aNotesRead());

		await thePrintPageIsReady();
		expect(whatFollowsThePanels()).toEqual([THE_NOTES_WITHOUT_NAMES]);
		expect(theWholePage()).not.toContain("Ann");
	});

	it("says nothing about notes when the report has none", async () => {
		const getNotes = aNotesRead(() => Promise.resolve([]));
		openThePdfOf("withNames", getNotes);

		await thePrintPageIsReady();
		expect(getNotes).toHaveBeenCalledTimes(1);
		expect(whatFollowsThePanels()).toEqual([[]]);
	});

	it("does not ask for notes nobody wants printed, so they cannot stop the PDF", async () => {
		const getNotes = aNotesRead(theNetworkDropped);
		openThePdfOf("notPrinted", getNotes);

		await thePrintPageIsReady();
		await aMomentLater();
		expect(renderReadiness()).toBe("true");
		expect(getNotes).not.toHaveBeenCalled();
		expect(whatFollowsThePanels()).toEqual([[]]);
	});
});

describe("notes that should be printed and cannot be read", () => {
	it("make no PDF, and Retry asks for them again and then prints them", async () => {
		const getNotes = aNotesRead().mockImplementationOnce(theNetworkDropped);
		openThePdfOf("withNames", getNotes);

		expect(
			await screen.findByText(THE_REPORT_COULD_NOT_BE_LOADED),
		).toBeVisible();
		expect(renderReadiness()).toBe("false");
		expect(theWholePage()).not.toContain(AN_OLDER_NOTE.text);

		fireEvent.click(screen.getByRole("button", { name: "Retry" }));
		await thePrintPageIsReady();
		expect(getNotes).toHaveBeenCalledTimes(2);
		expect(whatFollowsThePanels()).toEqual([THE_NOTES_WITH_NAMES]);
	});

	it("count as a report that could not be loaded when they are not there in time", async () => {
		const getNotes = aNotesRead(() => deferred<IReportNote[]>().promise);
		const { runOutOfTime } = openThePdfOf("withNames", getNotes);
		await waitFor(() => expect(getNotes).toHaveBeenCalledTimes(1));

		runOutOfTime();

		expect(
			await screen.findByText(THE_REPORT_COULD_NOT_BE_LOADED),
		).toBeVisible();
		expect(renderReadiness()).toBe("false");
		expect(theRetry()).toBeVisible();
		expect(theWholePage()).not.toContain(AN_OLDER_NOTE.text);
	});

	it.each([
		[
			"the reader may no longer read them",
			403,
			"not-allowed",
			"You don't have access to this report.",
		],
		["the report is gone", 404, "not-found", NO_LONGER_EXISTS],
		[
			"a newer version made the report",
			422,
			"template-not-supported",
			MADE_BY_A_NEWER_VERSION,
		],
	])(
		"say why and offer no Retry when %s",
		async (_, status, reason, message) => {
			openThePdfOf(
				"withNames",
				aNotesRead(() => Promise.reject(aRefusal(status, reason))),
			);

			expect(await screen.findByText(message)).toBeVisible();
			expect(renderReadiness()).toBe("false");
			expect(theRetry()).toBeNull();
		},
	);
});

describe("the notes in one PDF of several reports", () => {
	const SEVERAL: readonly PrintedReport[] = [
		{ owner: CHECKOUT, reportId: REPORT_IDS.withNames },
		{ owner: APOLLO, reportId: REPORT_IDS.withoutNames },
		{ owner: CHECKOUT, reportId: REPORT_IDS.notPrinted },
	];

	it("follow each report's own choice and stay with their report", async () => {
		const getNotes = aNotesRead();
		openOnePdfOf(SEVERAL, getNotes);

		await thePrintPageIsReady();
		expect(whatFollowsThePanels()).toEqual([
			THE_NOTES_WITH_NAMES,
			THE_NOTES_WITHOUT_NAMES,
			[],
		]);
		expect(
			thePrintedReports().map((report) =>
				readingOf(report.querySelector("header") as HTMLElement),
			),
		).toEqual([
			expect.stringMatching(/^Squad Checkout/),
			expect.stringMatching(/^Programme Apollo/),
			expect.stringMatching(/^Squad Checkout/),
		]);
		expect(getNotes).toHaveBeenCalledTimes(2);
	});

	it("make no PDF when one report's notes cannot be read, and that report is named", async () => {
		const { theLook } = openOnePdfOf(
			SEVERAL,
			aNotesRead((owner) =>
				owner.level === APOLLO.level
					? theNetworkDropped()
					: Promise.resolve(THE_NOTES),
			),
		);

		await waitFor(() =>
			expect(theLook()?.failure).toEqual({
				message: THE_REPORT_COULD_NOT_BE_LOADED,
				retry: true,
				failedReports: [expect.objectContaining(SEVERAL[1])],
				failedSections: [],
			}),
		);
		expect(renderReadiness()).toBe("false");
	});
});

const NOTES = "Include notes in the PDF";
const NAMES = "With author names";

/** The two boxes as the step draws them: "[x] Include notes in the PDF"; a box that is not there is left out. */
const theNotesChoice = (): string[] =>
	[NOTES, NAMES].flatMap((name) => {
		const box = screen.queryByRole<HTMLInputElement>("checkbox", { name });
		return box === null ? [] : [`${box.checked ? "[x]" : "[ ]"} ${name}`];
	});

const theLastThreeFields = (): string[] =>
	Array.from(document.querySelectorAll("input"))
		.slice(-3)
		.map((field) => readingOf(field.labels?.[0] as HTMLElement));

const theChoiceSentBy = (request: object): string =>
	(request as { notesInPdf?: string | null }).notesInPdf ??
	"nothing about notes";

describe("the wizard's choice for the notes of a report", () => {
	it.each([
		["one unit", thenAndNow, FOR_ONE_UNIT],
		["several units", thenAndNow.forOwners, FOR_SEVERAL_UNITS],
	])(
		"is off for a new report for %s, and turning it on includes the names until they are switched off",
		(_, creation, templates) => {
			const theDraft = renderTheStep(creation.newDraft(), templates);
			const sent = () =>
				theChoiceSentBy(
					requestWithNotes(
						creation.toNewReport(theDraft(), templates),
						theDraft.touchedNotes(),
					),
				);
			expect(theNotesChoice()).toEqual([`[ ] ${NOTES}`]);
			expect(sent()).toBe("nothing about notes");

			tick(NOTES);
			expect(theNotesChoice()).toEqual([`[x] ${NOTES}`, `[x] ${NAMES}`]);
			expect(theLastThreeFields()).toEqual([NOTES, NAMES, "Name"]);
			expect(sent()).toBe("WITH_NAMES");

			tick(NAMES);
			expect(theNotesChoice()).toEqual([`[x] ${NOTES}`, `[ ] ${NAMES}`]);
			expect(sent()).toBe("WITHOUT_NAMES");
		},
	);

	it.each<[string, AnsweredReport, string[]]>([
		["with names", "withNames", [`[x] ${NOTES}`, `[x] ${NAMES}`]],
		["without names", "withoutNames", [`[x] ${NOTES}`, `[ ] ${NAMES}`]],
		["not at all", "notPrinted", [`[ ] ${NOTES}`]],
	])(
		"opens an edit of a report that prints them %s as it is, and a new name alone sends nothing about notes",
		(_, answer, boxes) => {
			const report = theReport(answer);
			const draft = thenAndNow.edit.draftOf(report);
			const theDraft = renderTheStep(draft, FOR_ONE_UNIT, report.notesInPdf);

			expect(theNotesChoice()).toEqual(boxes);
			const change = requestWithNotes(
				thenAndNow.edit.toChange({ ...draft, name: "Renamed" }, FOR_ONE_UNIT),
				theDraft.touchedNotes(),
			);
			expect(change.name).toBe("Renamed");
			expect(theChoiceSentBy(change)).toBe("nothing about notes");
		},
	);

	it("sends that an edited report no longer prints its notes, and brings the names back with the notes", () => {
		const report = theReport("withoutNames");
		const theDraft = renderTheStep(
			thenAndNow.edit.draftOf(report),
			FOR_ONE_UNIT,
			report.notesInPdf,
		);
		const sent = () =>
			theChoiceSentBy(
				requestWithNotes(
					thenAndNow.edit.toChange(theDraft(), FOR_ONE_UNIT),
					theDraft.touchedNotes(),
				),
			);

		tick(NOTES);
		expect(theNotesChoice()).toEqual([`[ ] ${NOTES}`]);
		expect(sent()).toBe("NONE");

		tick(NOTES);
		expect(theNotesChoice()).toEqual([`[x] ${NOTES}`, `[x] ${NAMES}`]);
		expect(sent()).toBe("WITH_NAMES");
	});
});
