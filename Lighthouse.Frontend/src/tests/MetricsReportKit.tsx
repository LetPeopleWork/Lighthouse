import { ThemeProvider } from "@mui/material/styles";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { type RenderResult, render } from "@testing-library/react";
import type { InternalAxiosRequestConfig } from "axios";
import { buildSchema, graphql } from "graphql";
import { MemoryRouter } from "react-router";
import { type Mock, vi } from "vitest";
import schemaText from "../../schema.graphql?raw";
import SnackbarErrorHandler from "../components/Common/SnackbarErrorHandler/SnackbarErrorHandler";
import cycleTimes from "../modules/flow-metrics/samples/cycle-times-answers.json";
import leafMetrics from "../modules/flow-metrics/samples/leaf-unit-metrics-answers.json";
import sizes from "../modules/flow-metrics/samples/size-and-estimates-answers.json";
import throughput from "../modules/flow-metrics/samples/throughput-and-arrivals-answers.json";
import workInProgress from "../modules/flow-metrics/samples/work-in-progress-answers.json";
import type { IReportOwner } from "../modules/reports/models/Report";
import answers from "../modules/reports/samples/metrics-report-answers.json";
import ReportView from "../modules/reports/unit/ReportView";
import {
	ApiServiceContext,
	getApiServices,
} from "../services/Api/ApiServiceContext";
import { TerminologyProvider } from "../services/TerminologyContext";
import { lightTheme } from "../utils/theme/appThemes";
import { actAndSettle } from "./actAndSettle";

/**
 * What the tests of a metrics report share: a server that answers as the schema says it does, the page of a report, and a
 * reader's look at its sections. The services are the real ones and only the network is stood in for.
 */

export const CHECKOUT: IReportOwner = { level: 1, id: 7 };
/** A unit on the third level, whose items the organisation calls Initiatives. */
export const PAYMENTS: IReportOwner = { level: 3, id: 12 };

type AnsweredReport = typeof answers.report.data.unit.report.report;

/** Cycle Time, Work Item Aging and Cycle Time again, over the 90 days to 2 Oct 2026. */
export const theSampleReport: AnsweredReport =
	answers.report.data.unit.report.report;
export const theReportOfALaterVersion: AnsweredReport =
	answers.reportOfUnknownSections.data.unit.report.report;

/** A report of these charts over the ten days the flow metrics of the samples are about. */
export const aReportOf = (...charts: string[]): AnsweredReport => ({
	...theSampleReport,
	metrics: {
		daysBack: 10,
		from: "2026-09-21",
		to: "2026-09-30",
		sections: charts.map((chart, index) => ({ id: `s${index + 1}`, chart })),
	},
});

const flowMetricsOf = (kind: "leafUnit" | "upperUnit") => ({
	...leafMetrics[kind],
	flowMetrics: {
		...leafMetrics[kind].flowMetrics,
		...sizes[kind].flowMetrics,
		...throughput[kind],
		...workInProgress[kind].flowMetrics,
		...cycleTimes[kind].flowMetrics,
	},
	flowMetricsOn: {
		...leafMetrics[kind].flowMetricsOn,
		...workInProgress[kind].flowMetricsOn,
		...cycleTimes[kind].flowMetricsOn,
	},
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
const LEVELS = [
	level(1, "Team", "Work Item"),
	level(2, "Portfolio", "Feature"),
	level(3, "Division", "Initiative"),
];

export type ServerOfAReport = {
	readonly report: AnsweredReport;
	/** Words the organisation has renamed, by the key of the term. */
	readonly renamed?: Readonly<Record<string, string>>;
	/**
	 * Runs before an answer, with the question's own name, or "unit" for the unit and its settings: one that waits holds the
	 * answer back, one that throws makes it fail.
	 */
	readonly before?: (asked: string) => Promise<void> | void;
};

const schema = buildSchema(schemaText);

const theDataOf = ({ report }: ServerOfAReport) => ({
	unit: ({ level, number }: { level: number; number: number }) => ({
		level,
		number,
		...flowMetricsOf(level === 1 ? "leafUnit" : "upperUnit"),
		report: { report: { ...report, notes: [] }, refusal: null },
	}),
});

const unitAt = (url: string) => {
	const [, unitLevel, id] = /\/levels\/(\d+)\/units\/(\d+)/.exec(url) ?? [];
	return unitLevel === undefined
		? null
		: {
				id: Number(id),
				level: Number(unitLevel),
				name: "Checkout",
				hasForecastFilter: false,
				lastUpdated: "2026-10-02T07:00:00Z",
				systemWIPLimit: 4,
				features: [],
				involvedTeams: [],
			};
};

const restAnswerTo = async (url: string, server: ServerOfAReport) => {
	const unit = unitAt(url);
	if (unit !== null) {
		await server.before?.("unit");
		return url.endsWith("/settings")
			? { id: unit.id, name: unit.name, doingStates: ["In Progress", "Review"] }
			: unit;
	}
	if (url.endsWith("/levels")) return LEVELS;
	if (url.includes("/terminology")) {
		return Object.entries(server.renamed ?? {}).map(([key, value], index) => ({
			id: index + 1,
			key,
			defaultValue: key,
			description: "",
			value,
		}));
	}
	if (url.includes("/authorization/")) {
		return { isRbacEnabled: false, isSystemAdmin: true };
	}
	if (url.includes("/license")) {
		return { hasLicense: true, isValid: true, canUsePremiumFeatures: true };
	}
	return [];
};

/** Makes the stand-in of the network answer as the server does: only what is asked for, and nothing the schema does not allow. */
export const theServerAnswers = (network: Mock, server: ServerOfAReport) =>
	network.mockImplementation(async (config: InternalAxiosRequestConfig) => {
		const url = config.url ?? "";
		const answered = async () => {
			if (!url.endsWith("/graphql")) return restAnswerTo(url, server);
			const { query, operationName, variables } = JSON.parse(config.data);
			await server.before?.(operationName);
			return structuredClone(
				await graphql({
					schema,
					source: query,
					variableValues: variables,
					rootValue: theDataOf(server),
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

type FlowQuestion = {
	readonly name: string;
	readonly variables: Readonly<Record<string, unknown>>;
};

/** Every question about the unit's flow so far, in the order they were asked. */
export const theFlowQuestions = (network: Mock): FlowQuestion[] =>
	network.mock.calls
		.filter(([config]) => String(config.url).endsWith("/graphql"))
		.map(([config]) => JSON.parse(config.data))
		.filter(({ query }) => /flowMetrics|sleRisk/.test(query))
		.map(({ operationName, variables }) => ({
			name: operationName,
			variables,
		}));

export const openTheReport = (owner: IReportOwner = CHECKOUT): RenderResult =>
	render(
		<QueryClientProvider client={new QueryClient()}>
			<ThemeProvider theme={lightTheme}>
				<MemoryRouter>
					<ApiServiceContext.Provider value={getApiServices()}>
						<TerminologyProvider>
							<SnackbarErrorHandler>
								<ReportView owner={owner} reportId={5} />
							</SnackbarErrorHandler>
						</TerminologyProvider>
					</ApiServiceContext.Provider>
				</MemoryRouter>
			</ThemeProvider>
		</QueryClientProvider>,
	);

const isOutOfSight = (element: Element | null): boolean =>
	element !== null &&
	(getComputedStyle(element).display === "none" ||
		isOutOfSight(element.parentElement));

/** What a reader presses or picks can carry the same word as a title and is none. */
const CHOICES = "button, label, [role='button'], [role='combobox']";

const isTitleIn = (titles: readonly string[]) => (element: Element) =>
	element.childElementCount === 0 &&
	titles.includes(element.textContent ?? "") &&
	element.closest(CHOICES) === null &&
	!isOutOfSight(element);

const titleElements = (titles: readonly string[], within: ParentNode) =>
	[...within.querySelectorAll("*")].filter(isTitleIn(titles));

/** Which of these texts a reader sees standing alone, from top to bottom and as often as each is there. */
export const theTitlesAmong = (...titles: string[]): string[] =>
	titleElements(titles, document).map(({ textContent }) => textContent ?? "");

/** What stands on the page under one title and under none of the others. */
export const theSection = (title: string, others: string[]): HTMLElement => {
	const [own] = titleElements([title], document);
	if (own === undefined) {
		throw new Error(
			`WHAT: no section is titled "${title}". WHY: a reader knows a section by its title, also while it loads and when it failed. HOW: draw the name of the chart above it.`,
		);
	}
	const elsewhere = titleElements(others, document);
	let section = own as HTMLElement;
	while (
		section.parentElement !== null &&
		section.parentElement !== document.body &&
		!elsewhere.some((other) => section.parentElement?.contains(other))
	) {
		section = section.parentElement;
	}
	return section;
};

const SCREEN_HEIGHT = 800;

/** How far below the lower edge a watcher still counts as in view, in pixels. */
const reachBelow = (margin = "0px"): number => {
	const sides = margin.trim().split(/\s+/);
	const bottom = sides[2] ?? sides[0];
	const size = Number.parseFloat(bottom);
	return bottom.endsWith("%") ? (size / 100) * SCREEN_HEIGHT : size;
};

/**
 * Stands in for a browser that can tell what is near the screen. Takes how many screen heights below the lower edge each
 * titled section starts, and answers with a way to scroll to one.
 */
export const aScreenWith = (screensBelow: Record<string, number>) => {
	const distances = new Map(Object.entries(screensBelow));
	const watchers = new Set<Watcher>();

	const distanceOf = (target: Element): number => {
		const titles = [...distances.keys()];
		let place: Element | null = target;
		while (place !== null) {
			const [title] = titleElements(titles, place);
			if (title) return distances.get(title.textContent ?? "") ?? 0;
			place = place.parentElement;
		}
		return 0;
	};

	class Watcher {
		private readonly targets = new Set<Element>();
		constructor(
			private readonly notify: IntersectionObserverCallback,
			private readonly options: IntersectionObserverInit = {},
		) {
			watchers.add(this);
		}
		observe(target: Element) {
			this.targets.add(target);
			queueMicrotask(() => this.look());
		}
		unobserve(target: Element) {
			this.targets.delete(target);
		}
		disconnect() {
			this.targets.clear();
			watchers.delete(this);
		}
		takeRecords() {
			return [];
		}
		look() {
			const reach = reachBelow(this.options.rootMargin);
			const seen = [...this.targets].map((target) => ({
				target,
				isIntersecting: distanceOf(target) * SCREEN_HEIGHT <= reach,
			}));
			if (seen.length > 0) {
				this.notify(
					seen as unknown as IntersectionObserverEntry[],
					this as unknown as IntersectionObserver,
				);
			}
		}
	}

	vi.stubGlobal("IntersectionObserver", Watcher);
	return {
		scrollTo: (title: string) =>
			actAndSettle(() => {
				distances.set(title, 0);
				for (const watcher of watchers) watcher.look();
			}),
	};
};
