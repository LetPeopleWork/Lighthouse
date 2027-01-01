import { ThemeProvider } from "@mui/material/styles";
import { QueryClientProvider } from "@tanstack/react-query";
import { act, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import type { InternalAxiosRequestConfig } from "axios";
import { buildSchema, graphql } from "graphql";
import { MemoryRouter, Route, Routes } from "react-router";
import { expect, type Mock, vi } from "vitest";
import schemaText from "../../schema.graphql?raw";
import SnackbarErrorHandler from "../components/Common/SnackbarErrorHandler/SnackbarErrorHandler";
import {
	UsageDataConsentProvider,
	useUsageDataConsentIfKnown,
} from "../hooks/useUsageDataConsent";
import cycleTimes from "../modules/flow-metrics/samples/cycle-times-answers.json";
import leafMetrics from "../modules/flow-metrics/samples/leaf-unit-metrics-answers.json";
import throughput from "../modules/flow-metrics/samples/throughput-and-arrivals-answers.json";
import workInProgress from "../modules/flow-metrics/samples/work-in-progress-answers.json";
import ReportsPage from "../modules/reports/all/ReportsPage";
import thenAndNowAnswer from "../modules/reports/samples/report-answer.json";
import { reportPrintRoutes } from "../modules/reports/unit/print/reportPrintRoutes";
import ReportsTab from "../modules/reports/unit/ReportsTab";
import ReportView from "../modules/reports/unit/ReportView";
import {
	ApiServiceContext,
	getApiServices,
} from "../services/Api/ApiServiceContext";
import { TerminologyProvider } from "../services/TerminologyContext";
import { takeWhatWasNoticed } from "../services/UsageData/usageDataBuffer";
import { darkTheme } from "../utils/theme/appThemes";
import { asTheServerResolves } from "./asTheServerResolves";
import { deferred } from "./HeldMetricsService";
import { inSequence } from "./inSequence";
import { aQueryClient } from "./ReportPrintTestKit";

/**
 * A metrics report on its way to paper, from the reader's side: a server that answers as the schema says it does and whose
 * answers a test can hold back, make fail or change, the places a report is exported from, and what each printed sheet holds.
 * The services are the real ones and only the network is stood in for. The reader has the app in its dark theme.
 */

const CHECKOUT = { level: 1, id: 7 };

export const THE_METRICS_REPORT = "Are we predictable?";
export const THE_THEN_AND_NOW_REPORT = "Engagement start";
const METRICS_REPORT_ID = 5;
const THEN_AND_NOW_REPORT_ID = 4;

const THE_REPORTS_TAB = `/levels/${CHECKOUT.level}/units/${CHECKOUT.id}/reports`;
export const THE_REPORTS_PAGE = "/reports";
export const THE_REPORT_ITSELF = `${THE_REPORTS_TAB}/${METRICS_REPORT_ID}`;
export const THE_REPORTS_LIST = THE_REPORTS_TAB;
export const ITS_PRINT_PAGE = `/print${THE_REPORT_ITSELF}`;

// --- What the server knows ---

/** What the server can be asked, in the words of what it is about. */
const QUESTIONS = {
	"the items completed": "Throughput",
	"the items in progress over time": "WorkInProgress",
	"the closed items": "ClosedItems",
	"the risk of the items in progress": "SleRisk",
	"the names of the parents": "/features/references",
	"the blackout periods": "BlackoutPeriods",
	"the settings of the unit": "/settings",
	"the notes": "ReportNotes",
} as const;
export type Question = keyof typeof QUESTIONS;

/** The numbers of the unit when the reader opened the report, and those after its data was updated. */
type Figures = "of this morning" | "of now";

const THE_ONE_CLOSED_THIS_MORNING = 10071;
const PARENT_NAME: Record<Figures, string> = {
	"of this morning": "Payments",
	"of now": "Card payments",
};

const closedBy = <TItem extends { id: number }>(
	items: readonly TItem[],
	figures: Figures,
): readonly TItem[] =>
	figures === "of now"
		? items
		: items.filter(({ id }) => id === THE_ONE_CLOSED_THIS_MORNING);

const throughputOf = (figures: Figures) => {
	const now = throughput.leafUnit.throughput;
	const items = closedBy(now.items, figures);
	return {
		...now,
		total: items.length,
		items,
		days: now.days.map(({ itemIds }) => ({
			itemIds: itemIds.filter((id) => items.some((item) => item.id === id)),
		})),
	};
};

const flowMetricsOf = (figures: Figures) => {
	const { cycleTimes: closed, ...others } = cycleTimes.leafUnit.flowMetrics;
	return {
		...workInProgress.leafUnit.flowMetrics,
		...others,
		cycleTimes: { ...closed, items: closedBy(closed.items, figures) },
		throughput: throughputOf(figures),
	};
};

const theParentNamed = (name: string) => ({
	id: 1,
	referenceId: "PAY-1",
	name,
	state: "In Progress",
	type: "Epic",
	stateCategory: "Doing",
	lastUpdated: "2026-10-02T07:00:00Z",
	startedDate: null,
	closedDate: null,
	cycleTime: 0,
	workItemAge: 0,
	size: 8,
	owningTeam: "",
	isUsingDefaultFeatureSize: false,
	parentWorkItemReference: "",
	remainingWork: {},
	totalWork: {},
	forecasts: [],
});

const aNote = (id: number, text: string) => ({
	id,
	text,
	createdOn: "2026-10-01",
	lastEditedOn: null,
	authorDisplayName: "Ada Lovelace",
	canModify: false,
});

export type NotesInPdf = "NONE" | "WITH_NAMES" | "WITHOUT_NAMES";

const theThenAndNowReport = {
	...thenAndNowAnswer.data.unit.report.report,
	id: THEN_AND_NOW_REPORT_ID,
	name: THE_THEN_AND_NOW_REPORT,
	notesInPdf: "NONE",
	metrics: null,
	sections: [
		{ id: "cycle-time", metricSettings: { numbers: ["p85", "p50"] } },
		{ id: "throughput", metricSettings: { numbers: ["total", "perDay"] } },
	],
};

/** The metrics report of these charts, over the ten days the flow metrics of the samples are about. */
const theMetricsReportOf = (
	charts: readonly string[],
	notesInPdf: NotesInPdf,
) => ({
	id: METRICS_REPORT_ID,
	name: THE_METRICS_REPORT,
	templateKey: "metrics",
	createdOn: "2026-09-30",
	concurrencyToken: "11111111-1111-1111-1111-111111111111",
	shownMetricKeys: [],
	notesInPdf,
	sections: [],
	thenAndNow: null,
	metrics: {
		daysBack: 10,
		from: "2026-09-21",
		to: "2026-09-30",
		sections: charts.map((chart, index) => ({ id: `s${index + 1}`, chart })),
	},
});

const summaryOf = ({
	id,
	name,
	templateKey,
	createdOn,
}: {
	id: number;
	name: string;
	templateKey: string;
	createdOn: string;
}) => ({
	id,
	name,
	templateKey,
	createdOn,
	thenRebuildable: templateKey === "then-and-now" ? true : null,
	level: CHECKOUT.level,
	number: CHECKOUT.id,
	unitName: "Checkout",
});

const level = (place: number, unit: string, item: string) => ({
	level: place,
	ordinal: place,
	unitSingular: unit,
	unitPlural: `${unit}s`,
	itemSingular: item,
	itemPlural: `${item}s`,
	unitCount: 1,
});

const theUnit = {
	id: CHECKOUT.id,
	level: CHECKOUT.level,
	name: "Checkout",
	hasForecastFilter: false,
	lastUpdated: "2026-10-02T07:00:00Z",
	systemWIPLimit: 4,
	features: [],
	involvedTeams: [],
};

const restAnswerTo = (url: string, figures: Figures): unknown => {
	if (/\/levels\/\d+\/units\/\d+\/settings$/.test(url)) {
		const { id, name } = theUnit;
		return { id, name, doingStates: ["In Progress", "Review"] };
	}
	if (/\/levels\/\d+\/units\/\d+$/.test(url)) return theUnit;
	if (url.endsWith("/levels")) {
		return [level(1, "Team", "Work Item"), level(2, "Portfolio", "Feature")];
	}
	if (url.includes("/features/references")) {
		return [theParentNamed(PARENT_NAME[figures])];
	}
	if (url.includes("/authorization/")) {
		return { isRbacEnabled: false, isSystemAdmin: true };
	}
	if (url.includes("/license")) {
		return { hasLicense: true, isValid: true, canUsePremiumFeatures: true };
	}
	if (url.includes("/usagedata/state")) {
		return {
			sending: true,
			administratorDisabled: false,
			mayAsk: false,
			reAskAfterDays: 30,
			decision: "Granted",
		};
	}
	return [];
};

const schema = buildSchema(schemaText);

type ServedReport = {
	readonly charts: readonly string[];
	readonly notesInPdf?: NotesInPdf;
};

/** A server with the metrics report and a Then & Now report of the same unit. */
export const aServerWith = (
	network: Mock,
	{ charts, notesInPdf = "NONE" }: ServedReport,
) => {
	let figures: Figures = "of this morning";
	const heldBack = new Map<string, Promise<void>>();
	const failing = new Set<string>();
	const asked: string[] = [];
	const metricsReport = theMetricsReportOf(charts, notesInPdf);
	const reports = [metricsReport, theThenAndNowReport];

	const theData = () => {
		const notes = [aNote(1, "Two people were away.")];
		if (figures === "of now") notes.unshift(aNote(2, "The backlog is empty."));
		return {
			terminology: [],
			optionalFeatures: [],
			blackoutPeriods: [],
			reports: reports.map(summaryOf),
			unit: {
				...CHECKOUT,
				number: CHECKOUT.id,
				sleRisk: leafMetrics.leafUnit.sleRisk,
				flowMetrics: flowMetricsOf(figures),
				flowMetricsOn: {
					...leafMetrics.leafUnit.flowMetricsOn,
					...workInProgress.leafUnit.flowMetricsOn,
					...cycleTimes.leafUnit.flowMetricsOn,
				},
				report: ({ id }: { id: number }) => ({
					report: { ...reports.find((report) => report.id === id), notes },
					refusal: null,
				}),
				reports: { reports: reports.map(summaryOf) },
				reportCreation: {
					blockedByLimit: false,
					freeLimit: 1,
					blockedTemplateKeys: [],
				},
			},
		};
	};

	const settle = async (question: string) => {
		asked.push(question);
		await heldBack.get(question);
		// An answer takes time, so it never arrives at the very moment it was asked for.
		if (vi.isFakeTimers()) vi.setSystemTime(Date.now() + 1);
		if (failing.has(question)) throw new Error("the server is gone");
	};

	network.mockImplementation(async (config: InternalAxiosRequestConfig) => {
		const url = config.url ?? "";
		const answered = async () => {
			if (!url.endsWith("/graphql")) {
				const known = Object.values(QUESTIONS).find(
					(question) => question.startsWith("/") && url.includes(question),
				);
				await settle(known ?? url);
				return restAnswerTo(url, figures);
			}
			const { query, operationName, variables } = JSON.parse(config.data);
			await settle(operationName);
			return structuredClone(
				await graphql({
					fieldResolver: asTheServerResolves,
					schema,
					source: query,
					variableValues: variables,
					rootValue: theData(),
				}),
			);
		};
		return {
			data: await answered(),
			status: 200,
			statusText: "",
			headers: {},
			config,
		};
	});

	return {
		/** The data of the unit is updated, so every question has another answer from now on. */
		getsNewData: () => {
			figures = "of now";
		},
		/** Answers the question only once the returned function is called. */
		holdsBack: (question: Question) => {
			const released = deferred<void>();
			heldBack.set(QUESTIONS[question], released.promise);
			return () => {
				heldBack.delete(QUESTIONS[question]);
				released.resolve();
			};
		},
		cannotAnswer: (...questions: Question[]) => {
			for (const question of questions) failing.add(QUESTIONS[question]);
		},
		answersAgain: () => {
			failing.clear();
			heldBack.clear();
		},
		timesAsked: (question: Question) =>
			asked.filter((one) => one === QUESTIONS[question]).length,
	};
};

// --- The reader ---

const ThisBrowsersAnswer = () => {
	const consent = useUsageDataConsentIfKnown();
	return <output aria-label="usage data">{consent?.indicatorState}</output>;
};

/** Opens the app at an address, for a reader who agreed to usage data, and waits until that answer is known. */
export const openTheAppAt = async (address: string) => {
	const user = userEvent.setup({
		advanceTimers: vi.isFakeTimers() ? vi.advanceTimersByTime : undefined,
	});
	const standIns = {
		loadFonts: () => Promise.resolve("loaded" as const),
		loadPicture: () => Promise.resolve("loaded" as const),
	};
	render(
		<QueryClientProvider client={aQueryClient()}>
			<ThemeProvider theme={darkTheme}>
				<MemoryRouter initialEntries={[address]}>
					<ApiServiceContext.Provider value={getApiServices()}>
						<TerminologyProvider>
							<UsageDataConsentProvider>
								<ThisBrowsersAnswer />
								<SnackbarErrorHandler>
									<Routes>
										<Route path={THE_REPORTS_PAGE} element={<ReportsPage />} />
										<Route
											path={THE_REPORTS_LIST}
											element={
												<ReportsTab owner={CHECKOUT} ownerName="Checkout" />
											}
										/>
										<Route
											path={THE_REPORT_ITSELF}
											element={
												<ReportView
													owner={CHECKOUT}
													reportId={METRICS_REPORT_ID}
												/>
											}
										/>
										{reportPrintRoutes(standIns)}
									</Routes>
								</SnackbarErrorHandler>
							</UsageDataConsentProvider>
						</TerminologyProvider>
					</ApiServiceContext.Provider>
				</MemoryRouter>
			</ThemeProvider>
		</QueryClientProvider>,
	);
	await waitFor(() =>
		expect(screen.getByLabelText("usage data")).toHaveTextContent("sending"),
	);
	return user;
};

type Reader = Awaited<ReturnType<typeof openTheAppAt>>;

/** Picks a report's row on the page that lists the reports of every unit. */
export const pickTheRowOf = async (reader: Reader, report: string) => {
	const link = await screen.findByRole("link", { name: report });
	const row = link.closest<HTMLElement>("[role='row']") as HTMLElement;
	await reader.click(within(row).getByRole("checkbox"));
};

/** Lets everything arrive that nobody holds back, so "nothing happened" is not merely "not yet". */
export const everythingElseHasArrived = () =>
	act(() =>
		inSequence(
			Array.from({ length: 20 }),
			() => new Promise<void>((resolve) => setTimeout(resolve, 0)),
		),
	);

/** What this browser has noted down for usage data since it was last asked. */
export const theUsageNoted = () =>
	takeWhatWasNoticed().map(({ noticedAt: _when, ...use }) => use);

// --- The paper ---

type Rule = Pick<CSSStyleRule, "selectorText" | "style">;

const isAStyleRule = (rule: CSSRule): rule is CSSStyleRule =>
	"selectorText" in rule;
const isForPaper = (rule: CSSRule): rule is CSSMediaRule =>
	"media" in rule && /\bprint\b/.test((rule as CSSMediaRule).media.mediaText);

/** The rules that count on paper, those for paper only last. The frame has classes of its own, so none is compared with. */
const rulesOnPaperOf = (page: Document): Rule[] => {
	const all = [...page.styleSheets].flatMap((sheet) => [...sheet.cssRules]);
	return [
		...all.filter(isAStyleRule),
		...all
			.filter(isForPaper)
			.flatMap((rule) => [...rule.cssRules].filter(isAStyleRule)),
	];
};

/** What each element asks of one property on paper. */
const askedOnPaper = (page: Document, property: string) => {
	const asked = new Map<Element, string>();
	for (const { selectorText, style } of rulesOnPaperOf(page)) {
		const value = style.getPropertyValue(property).trim();
		if (value === "") continue;
		for (const element of page.querySelectorAll(selectorText)) {
			asked.set(element, value);
		}
	}
	for (const element of page.querySelectorAll<HTMLElement>("[style]")) {
		const value = element.style.getPropertyValue(property).trim();
		if (value !== "") asked.set(element, value);
	}
	return asked;
};

/** A text a reader takes in at once: the words of one element, a space between those of two. */
const wordsOf = (element: Element): string =>
	[...element.childNodes]
		.map((node) =>
			node.nodeType === Node.TEXT_NODE
				? (node.textContent ?? "")
				: ` ${wordsOf(node as Element)} `,
		)
		.join("")
		.replaceAll(/\s+/g, " ")
		.trim();

export type Sheet = {
	/** The line repeated at the top of the sheet. */
	readonly line: string;
	/** Everything below it, the credit at the foot left out. */
	readonly text: string;
};

const startsANewSheet = (asked: string | undefined) =>
	asked !== undefined && ["page", "always", "left", "right"].includes(asked);

const NOT_DRAWN = new Set(["STYLE", "SCRIPT", "FOOTER"]);

/**
 * The sheets a page asks for: a new one at every break it demands, however it demands it. Where a browser breaks a page that
 * runs over cannot be seen here.
 */
export const theSheetsOf = (body: HTMLElement): Sheet[] => {
	const page = body.ownerDocument;
	const display = askedOnPaper(page, "display");
	const before = askedOnPaper(page, "break-before");
	const after = askedOnPaper(page, "break-after");
	const sheets: { line: string; words: string[] }[] = [];
	let breakIsDue = true;

	const place = (line: string, words: string) => {
		if (breakIsDue) sheets.push({ line, words: [] });
		breakIsDue = false;
		sheets.at(-1)?.words.push(words);
	};

	const lineRepeatedIn = (table: Element): string => {
		const header = [...table.children].find(
			(child) => display.get(child) === "table-header-group",
		);
		return header === undefined ? "" : wordsOf(header);
	};

	const visit = (element: Element, line: string) => {
		const shownAs = display.get(element);
		if (NOT_DRAWN.has(element.tagName)) return;
		if (shownAs === "none" || shownAs === "table-header-group") return;
		const ownLine = (shownAs === "table" && lineRepeatedIn(element)) || line;
		if (startsANewSheet(before.get(element))) breakIsDue = true;
		const own = [...element.childNodes]
			.filter(({ nodeType }) => nodeType === Node.TEXT_NODE)
			.map(({ textContent }) => textContent ?? "")
			.join("")
			.trim();
		if (own !== "") place(ownLine, own);
		for (const child of element.children) visit(child, ownLine);
		if (startsANewSheet(after.get(element))) breakIsDue = true;
	};

	visit(body, "");
	return sheets.map(({ line, words }) => ({ line, text: words.join(" ") }));
};

/** The one place the title of a section stands on the printed pages; one that is there but not printed does not count. */
const theTitle = (body: HTMLElement, title: string): HTMLElement => {
	const display = askedOnPaper(body.ownerDocument, "display");
	const found = [...body.querySelectorAll<HTMLElement>("*")].filter(
		(element) =>
			element.childElementCount === 0 &&
			element.textContent === title &&
			display.get(element) !== "none",
	);
	expect(found, `"${title}" does not stand once on paper`).toHaveLength(1);
	return found[0];
};

/** The boxes that are never split and have a height of their own on paper, in the order they stand in. */
const theWholeBoxesOf = (body: HTMLElement) => {
	const page = body.ownerDocument;
	const inside = askedOnPaper(page, "break-inside");
	const heights = askedOnPaper(page, "height");
	return [...body.querySelectorAll("*")]
		.map((box) => ({ box, height: heights.get(box) ?? "" }))
		.filter(
			({ box, height }) => inside.get(box) === "avoid" && height.endsWith("mm"),
		);
};

/** What each section of a metrics report says, in the order they follow each other: its whole box and the list that belongs to it. */
export const theSectionsOf = (body: HTMLElement): string[] =>
	theWholeBoxesOf(body).map(({ box }) =>
		theSheetsOf(box.parentElement as HTMLElement)
			.map(({ text }) => text)
			.join(" "),
	);

/** The box a section is never split in: how high it is, and whether the chart stands in it together with its title. */
export const theBoxOf = (body: HTMLElement, title: string) => {
	const heading = theTitle(body, title);
	const whole = theWholeBoxesOf(body).find(({ box }) => box.contains(heading));
	return {
		holdsTheChart: whole?.box.querySelector("svg") != null,
		height: whole?.height,
	};
};

/** Whether a text is written in dark ink, as on a light page. */
export const isInDarkInk = (body: HTMLElement, title: string): boolean => {
	const written = theTitle(body, title);
	const { color } = (
		written.ownerDocument.defaultView as Window
	).getComputedStyle(written);
	const [red, green, blue] = (color.match(/[\d.]+/g) ?? []).map(Number);
	return red + green + blue < 3 * 128;
};

/** What the document asks of the paper itself, such as its margin. */
export const thePaperAskedFor = (body: HTMLElement): string[] =>
	[...body.ownerDocument.querySelectorAll("style")].flatMap((style) =>
		[...(style.textContent ?? "").matchAll(/@page([^{]*\{[^}]*\})/g)].map(
			([, asked]) => asked.replaceAll(/\s+/g, ""),
		),
	);

/** How much of its chart each day with one closed item fills, where one item is the most on any day: all of it, once fully drawn. */
export const theBarsDrawn = (body: HTMLElement): number[] =>
	[...body.querySelectorAll("rect.MuiBarChart-element")]
		.map((bar) => {
			const plot = bar.closest("svg")?.querySelector("clipPath rect");
			const heightOf = (rect: Element | null | undefined) =>
				Number(rect?.getAttribute("height"));
			return heightOf(bar) / heightOf(plot);
		})
		.filter((share) => share !== 0);

/** A browser whose reader wants things to move, so a chart is drawn growing unless it is told not to. */
export const theReaderLikesThingsToMove = () =>
	vi.stubGlobal("matchMedia", (media: string) => ({
		media,
		matches: false,
		addEventListener: () => undefined,
		removeEventListener: () => undefined,
		addListener: () => undefined,
		removeListener: () => undefined,
	}));
