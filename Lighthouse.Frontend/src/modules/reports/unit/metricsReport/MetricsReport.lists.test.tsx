import { ThemeProvider } from "@mui/material/styles";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import type { InternalAxiosRequestConfig } from "axios";
import {
	buildSchema,
	defaultFieldResolver,
	type GraphQLFieldResolver,
	graphql,
} from "graphql";
import { type ReactNode, useState } from "react";
import { MemoryRouter } from "react-router";
import {
	afterEach,
	beforeAll,
	beforeEach,
	describe,
	expect,
	it,
	vi,
} from "vitest";
import schemaText from "../../../../../schema.graphql?raw";
import { Team } from "../../../../models/Team/Team";
import { BaseMetricsView } from "../../../../pages/Common/MetricsView/BaseMetricsView";
import {
	ApiServiceContext,
	getApiServices,
} from "../../../../services/Api/ApiServiceContext";
import { TerminologyProvider } from "../../../../services/TerminologyContext";
import { givePlotsASize } from "../../../../tests/givePlotsASize";
import {
	aReportOf,
	CHECKOUT,
	openTheReport,
	theServerAnswers,
} from "../../../../tests/MetricsReportKit";
import { openTheAppAt } from "../../../../tests/PrintedMetricsReportKit";
import {
	aMomentLater,
	forgetTheBrowser,
	renderReadiness,
	theCodeOfThePrintPagesIsLoaded,
	thePrintPage,
	thePrintPageIsReady,
} from "../../../../tests/ReportPrintTestKit";
import { renderWithQueryClient } from "../../../../tests/renderWithQueryClient";
import { lightTheme } from "../../../../utils/theme/appThemes";
import cycleTimes from "../../../flow-metrics/samples/cycle-times-answers.json";
import sizes from "../../../flow-metrics/samples/size-and-estimates-answers.json";
import throughput from "../../../flow-metrics/samples/throughput-and-arrivals-answers.json";
import timeAndBlocked from "../../../flow-metrics/samples/time-and-blocked-answers.json";
import workInProgress from "../../../flow-metrics/samples/work-in-progress-answers.json";
import ChartSettingsPanel from "../wizard/metricsReport/ChartSettingsPanel";
import type { MetricsReportDraft } from "../wizard/metricsReport/metricsReportDraft";
import type { SectionsContext } from "../wizard/sections/reportTypeSections";

const network = await vi.hoisted(async () => {
	const { default: realAxios } = await import("axios");
	const answer = vi.fn();
	realAxios.defaults.adapter = answer;
	return answer;
});

// The tab lays its widgets out only where there is room, and there is none here.
vi.mock("../../../../pages/Common/MetricsView/Dashboard", () => ({
	default: ({ items }: { items: { id: string; node: ReactNode }[] }) =>
		items.map((item) => <div key={item.id}>{item.node}</div>),
}));

const schema = buildSchema(schemaText);
const SCATTERPLOT = "cycle-time-scatterplot";
const BLOCKED_CATEGORY = "flow-metrics";

const [sample] = cycleTimes.leafUnit.flowMetrics.cycleTimes.items;

const finished = (
	id: number,
	name: string,
	cycleTime: number,
	targetDate: string,
) => ({
	...sample,
	id,
	referenceId: `PAY-${id}`,
	name,
	cycleTime,
	forecasts: null,
	tags: ["checkout"],
	additionalFieldValues: [{ definitionId: 12, value: targetDate }],
});

const FINISHED = [
	finished(1, "Pay by card", 6, "Blue"),
	finished(2, "Card number is cut off", 2, "Green"),
	finished(3, "Refund a payment", 9, "Red"),
];

const blockedItems = timeAndBlocked.leafUnit.flowMetricsOn.blockedItems.map(
	(item) => ({
		...item,
		isFeature: false,
		tags: [],
		additionalFieldValues: [],
	}),
);

interface Server {
	/** Questions never answered, by what their document names. */
	readonly held?: RegExp;
	failed?: RegExp;
}

let release = () => {};

/** What the fake server could not answer as the schema demands; any of it fails the row. */
let serverErrors: string[] = [];

const expectNoServerError = () => expect(serverErrors).toEqual([]);

/** What an item or a stored section says when nothing was set on it, as the server answers it. */
const UNSET: Readonly<Record<string, unknown>> = {
	"FlowItem.tags": [],
	"FlowItem.additionalFieldValues": [],
	"MetricsReportSection.showChart": true,
};

const asTheServerResolves: GraphQLFieldResolver<unknown, unknown> = (
	source,
	args,
	context,
	info,
) =>
	defaultFieldResolver(source, args, context, info) ??
	UNSET[`${info.parentType.name}.${info.fieldName}`];

/** The kit's server, with the report's lists, three finished items, the blocked items and the unit's field names. */
const theServerHolds = (sections: readonly object[], server: Server = {}) => {
	const report = { ...aReportOf(), notes: [] };
	theServerAnswers(network, { report: aReportOf() });
	const kit = network.getMockImplementation() as (
		config: InternalAxiosRequestConfig,
	) => Promise<{ data: unknown }>;
	const gate = new Promise<void>((resolve) => {
		release = resolve;
	});
	const unit = (asked: { level: number; number: number }) => ({
		...asked,
		itemFields: [{ id: 12, name: "Target Date" }],
		sleRisk: [],
		flowMetrics: {
			...cycleTimes.leafUnit.flowMetrics,
			...throughput.leafUnit,
			...workInProgress.leafUnit.flowMetrics,
			...timeAndBlocked.leafUnit.flowMetrics,
			// Every Feature the chart counts is one the reader may not open.
			featureSizes: {
				...sizes.leafUnit.flowMetrics.featureSizes,
				items: [],
				hiddenCount: 4,
			},
			cycleTimes: {
				...cycleTimes.leafUnit.flowMetrics.cycleTimes,
				items: FINISHED,
			},
		},
		flowMetricsOn: {
			...cycleTimes.leafUnit.flowMetricsOn,
			...workInProgress.leafUnit.flowMetricsOn,
			blockedItems,
		},
	});
	network.mockImplementation(async (config: InternalAxiosRequestConfig) => {
		const answered = await kit(config);
		if (!String(config.url).endsWith("/graphql")) return answered;
		const noteErrors = (answer: unknown) => {
			const { errors = [] } = answer as { errors?: { message: string }[] };
			serverErrors.push(...errors.map(({ message }) => message));
		};
		const { query, variables } = JSON.parse(config.data);
		if (server.failed?.test(query)) throw new Error("no answer");
		if (server.held?.test(query)) await gate;
		if (!/report\(id|flowMetrics|itemFields|sleRisk/.test(query)) {
			noteErrors(answered.data);
			return answered;
		}
		const data = await graphql({
			schema,
			source: query,
			variableValues: variables,
			fieldResolver: asTheServerResolves,
			rootValue: {
				unit: /report\(id/.test(query)
					? {
							...variables,
							report: {
								report: {
									...report,
									metrics: { ...report.metrics, sections },
								},
								refusal: null,
							},
						}
					: unit,
			},
		});
		noteErrors(data);
		return { ...answered, data: structuredClone(data) };
	});
};

const listed = (
	id: string,
	chart: string,
	columns: readonly string[],
	{ showChart = true, first }: { showChart?: boolean; first?: number } = {},
) => ({
	id,
	chart,
	showChart,
	list: {
		columns,
		orderBy: columns.includes("cycleTime") ? "cycleTime" : "name",
		descending: true,
		first: first ?? null,
	},
});

const PLOT = ".MuiChartsSurface-root";

const RISK_LIST_ALONE = listed(
	"s1",
	"work-item-aging",
	["name", "state", "sleRisk"],
	{ showChart: false },
);

/** The lists' tables, in the order of the page: those headed by the name of an item and its state. */
const theLists = (place: HTMLElement) =>
	within(place)
		.queryAllByRole("table")
		.filter(
			(table) =>
				within(table).queryByRole("columnheader", { name: "Name" }) &&
				within(table).queryByRole("columnheader", { name: "State" }),
		);

const theHeadersOf = (table: HTMLElement) =>
	within(table)
		.getAllByRole("columnheader")
		.map((header) => header.textContent);

const theRowsOf = (table: HTMLElement) =>
	within(table)
		.getAllByRole("row")
		.slice(1)
		.map((row) => within(row).getAllByRole("cell")[0].textContent);

const theListsOnceDrawn = async (count: number) => {
	await waitFor(
		() => {
			expectNoServerError();
			expect(theLists(document.body)).toHaveLength(count);
		},
		{ timeout: 1500 },
	);
	return theLists(document.body);
};

/** The smallest part of the page that holds a list and the chart above it, never that of another list. */
const theSectionWithPlot = (
	table: HTMLElement,
	others: readonly HTMLElement[],
) => {
	let place = table.parentElement;
	while (place && place.querySelector(PLOT) === null) {
		place = place.parentElement;
	}
	expect(place, "the list has no chart").not.toBeNull();
	for (const other of others) expect(place?.contains(other)).toBe(false);
	return place as HTMLElement;
};

const expectUnderItsChart = (table: HTMLElement, section: HTMLElement) => {
	const plot = section.querySelector(PLOT) as Element;
	expect(plot.compareDocumentPosition(table)).toBe(
		Node.DOCUMENT_POSITION_FOLLOWING,
	);
	for (
		let place = table.parentElement;
		place && place !== section.parentElement;
		place = place.parentElement
	) {
		expect(
			place.contains(plot) && getComputedStyle(place).flexDirection,
		).not.toBe("row");
	}
};

const COLUMNS = ["name", "state", "cycleTime", "field:12"];

beforeAll(theCodeOfThePrintPagesIsLoaded);

beforeEach(() => {
	network.mockReset();
	serverErrors = [];
});

afterEach(() => {
	release();
	localStorage.clear();
	forgetTheBrowser();
	expectNoServerError();
});

describe("A list in a report", () => {
	it("stands under its chart with the items behind it, first N of all, and alone without the chart", async () => {
		givePlotsASize();
		theServerHolds([
			listed("s1", SCATTERPLOT, COLUMNS, { first: 2 }),
			listed("s2", SCATTERPLOT, ["name", "state"], { showChart: false }),
			listed("s3", "work-distribution", ["name", "state"]),
		]);
		openTheReport(CHECKOUT);

		const [both, alone, distribution] = await theListsOnceDrawn(3);

		expect(theHeadersOf(both)).toEqual([
			"Name",
			"State",
			expect.stringMatching(/Cycle Time/),
			"Target Date",
		]);
		expect(theRowsOf(both)).toEqual(["Refund a payment", "Pay by card"]);
		const section = theSectionWithPlot(both, [alone, distribution]);
		expect(section).toHaveTextContent(/2 of 3 Work Items, highest/);
		expectUnderItsChart(both, section);
		expectUnderItsChart(
			distribution,
			theSectionWithPlot(distribution, [both, alone]),
		);
		expect(theRowsOf(alone)).toHaveLength(3);
		for (
			let place = alone.parentElement;
			place && !place.contains(both) && !place.contains(distribution);
			place = place.parentElement
		) {
			expect(place.querySelector(PLOT)).toBeNull();
		}
		expect(
			within(alone).getByRole("link", { name: /Pay by card/ }),
		).toBeInTheDocument();
	});

	it("says Could not load in the header of a field whose name could not be read, and keeps the column", async () => {
		vi.spyOn(console, "error").mockImplementation(() => {});
		theServerHolds([listed("s1", SCATTERPLOT, COLUMNS)], {
			failed: /itemFields/,
		});
		openTheReport(CHECKOUT);

		const [table] = await theListsOnceDrawn(1);

		await waitFor(() => expect(theHeadersOf(table)).toHaveLength(4));
		expect(theHeadersOf(table)[3]).toMatch(/Could not load/);
		expect(table).toHaveTextContent("Green");
	});

	it("is printed with a header row that repeats and rows that do not split", async () => {
		theServerHolds([listed("s1", SCATTERPLOT, COLUMNS)]);
		await openTheAppAt("/print/levels/1/units/7/reports/5");
		await thePrintPageIsReady();

		const table = theLists(thePrintPage())[0];

		expect(table, "there is no list on the print page").toBeDefined();
		const [header, row] = within(table).getAllByRole("row");
		expect(header.closest("thead")).not.toBeNull();
		expect(getComputedStyle(row).breakInside).toBe("avoid");
		expect(theRowsOf(table)).toHaveLength(3);
	});

	it("holds the print back until the SLE risk of a list without a chart has arrived", async () => {
		theServerHolds([RISK_LIST_ALONE, { id: "s2", chart: SCATTERPLOT }], {
			held: /sleRisk/,
		});
		await openTheAppAt("/print/levels/1/units/7/reports/5");
		await waitFor(() => {
			expectNoServerError();
			expect(thePrintPage().querySelector(PLOT)).not.toBeNull();
		});
		await aMomentLater();

		expect(renderReadiness()).not.toBe("true");
		release();
		await thePrintPageIsReady();
		expect(theLists(thePrintPage())).toHaveLength(1);
	});

	it("shows that it is loading, and no table, while the SLE risk is on its way", async () => {
		theServerHolds([RISK_LIST_ALONE, { id: "s2", chart: SCATTERPLOT }], {
			held: /sleRisk/,
		});
		openTheReport(CHECKOUT);
		await waitFor(() => {
			expectNoServerError();
			expect(document.querySelector(PLOT)).not.toBeNull();
		});
		await aMomentLater();

		expect(screen.getAllByRole("progressbar")).toHaveLength(1);
		expect(theLists(document.body)).toHaveLength(0);
		release();
		await theListsOnceDrawn(1);
	});

	it("says Could not load when the SLE risk fails, and draws the list after Retry", async () => {
		vi.spyOn(console, "error").mockImplementation(() => {});
		const server: Server = { failed: /sleRisk/ };
		theServerHolds([RISK_LIST_ALONE], server);
		openTheReport(CHECKOUT);

		expect(await screen.findByText("Could not load.")).toBeInTheDocument();
		expect(theLists(document.body)).toHaveLength(0);
		server.failed = undefined;
		await userEvent.click(screen.getByRole("button", { name: "Retry" }));

		await theListsOnceDrawn(1);
		expect(document.querySelector(PLOT)).toBeNull();
	});

	it("says that nothing matches, and how many the reader may not open", async () => {
		theServerHolds([
			listed("s1", "feature-size", ["name", "state", "size"], {
				showChart: false,
			}),
		]);
		openTheReport(CHECKOUT);

		expect(
			await screen.findByText(/No (Work Items|Features) match.*4 not shown/),
		).toBeInTheDocument();
	});
});

describe("Blocked over time on the Metrics tab", () => {
	it("opens View Data with the items blocked today", async () => {
		theServerHolds([]);
		localStorage.setItem(
			"lighthouse:metrics:team:7:category",
			BLOCKED_CATEGORY,
		);
		render(
			<ThemeProvider theme={lightTheme}>
				<MemoryRouter>
					<QueryClientProvider client={new QueryClient()}>
						<ApiServiceContext.Provider value={getApiServices()}>
							<TerminologyProvider>
								<BaseMetricsView
									entity={Object.assign(new Team(), {
										id: 7,
										name: "Checkout",
									})}
									level={1}
									title="Work Items"
									defaultDateRange={30}
									doingStates={["In Progress", "Review"]}
									hasBlockedConfig={true}
								/>
							</TerminologyProvider>
						</ApiServiceContext.Provider>
					</QueryClientProvider>
				</MemoryRouter>
			</ThemeProvider>,
		);
		await waitFor(() =>
			expect(
				screen.getByTestId("widget-shell-blockedCountHistory").dataset
					.widgetStatus,
			).toBe("ready"),
		);

		await userEvent.click(
			screen.getByTestId("widget-view-data-blockedCountHistory"),
		);

		const dialog = screen.getByRole("dialog");
		expect(blockedItems.length).toBeGreaterThan(0);
		for (const { name } of blockedItems) {
			expect(dialog).toHaveTextContent(name);
		}
	});
});

describe("The settings of a section's list", () => {
	const offered = ["id", "name", "type", "state", "tags", "cycleTime"];
	const context = {
		getTerm: (key: string) => key,
		unit: CHECKOUT,
		templates: {
			templates: [
				{
					templateKey: "metrics",
					charts: [{ key: "throughput", settings: [], columns: offered }],
				},
			],
		},
	} as unknown as SectionsContext;

	const Panel = ({
		section,
		onChange,
	}: {
		section: object;
		onChange: (draft: MetricsReportDraft) => void;
	}) => {
		const [draft, setDraft] = useState(
			() =>
				({
					sections: [{ id: "s1", chart: "throughput", ...section }],
				}) as unknown as MetricsReportDraft,
		);
		return (
			<ChartSettingsPanel
				sectionId="s1"
				draft={draft}
				onChange={(changed) => {
					setDraft(changed);
					onChange(changed);
				}}
				context={context}
				disabled={false}
			/>
		);
	};

	const aPanel = (section: object) => {
		const onChange = vi.fn();
		renderWithQueryClient(
			<ApiServiceContext.Provider value={getApiServices()}>
				<Panel section={section} onChange={onChange} />
			</ApiServiceContext.Provider>,
		);
		return onChange;
	};

	it("start a new list with name, state and the chart's measure", async () => {
		theServerHolds([]);
		const onChange = aPanel({});

		expect(screen.getByRole("checkbox", { name: "Show chart" })).toBeChecked();
		await userEvent.click(screen.getByRole("checkbox", { name: "Show list" }));

		expect(onChange.mock.lastCall?.[0].sections[0].list).toEqual({
			columns: ["name", "state", "cycleTime"],
			orderBy: "cycleTime",
			descending: true,
			first: 10,
		});
	});

	it("offer to order by the picked columns only", async () => {
		theServerHolds([]);
		aPanel({
			list: { columns: ["name", "state"], orderBy: "name", descending: false },
		});

		await userEvent.click(screen.getByRole("combobox", { name: "Order by" }));

		expect(
			screen.getAllByRole("option").map((option) => option.textContent),
		).toEqual(["Name", "State"]);
	});

	it("hand on a further column, the other direction and the count, and keep a column that is not offered", async () => {
		theServerHolds([]);
		const onChange = aPanel({
			list: {
				columns: ["name", "state", "field:13"],
				orderBy: "name",
				descending: true,
				first: 5,
			},
		});

		await userEvent.click(screen.getByRole("combobox", { name: "Columns" }));
		await userEvent.click(screen.getByRole("option", { name: /cycle ?time/i }));
		await userEvent.keyboard("{Escape}");
		await userEvent.click(screen.getByRole("radio", { name: "A to Z" }));
		const count = screen.getByDisplayValue("5");
		await userEvent.tripleClick(count);
		await userEvent.keyboard("7");

		const { list } = onChange.mock.lastCall?.[0].sections[0] ?? {};
		expect(list).toMatchObject({
			orderBy: "name",
			descending: false,
			first: 7,
		});
		expect(
			[...list.columns].sort((one, other) => one.localeCompare(other)),
		).toEqual(["cycleTime", "field:13", "name", "state"]);
	});
});
