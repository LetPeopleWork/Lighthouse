import { ThemeProvider } from "@mui/material/styles";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import {
	fireEvent,
	type RenderResult,
	render,
	screen,
	within,
} from "@testing-library/react";
import type { InternalAxiosRequestConfig } from "axios";
import { buildSchema, graphql } from "graphql";
import type { ReactNode } from "react";
import { MemoryRouter, Route, Routes } from "react-router";
import { expect, type Mock } from "vitest";
import schemaText from "../../schema.graphql?raw";
import SnackbarErrorHandler from "../components/Common/SnackbarErrorHandler/SnackbarErrorHandler";
import type { IReportOwner } from "../modules/reports/models/Report";
import answers from "../modules/reports/samples/metrics-report-change-answers.json";
import ReportsTab from "../modules/reports/unit/ReportsTab";
import ReportView from "../modules/reports/unit/ReportView";
import {
	ApiServiceContext,
	getApiServices,
} from "../services/Api/ApiServiceContext";
import { TerminologyProvider } from "../services/TerminologyContext";
import { lightTheme } from "../utils/theme/appThemes";
import { asTheServerResolves } from "./asTheServerResolves";
import { readingOf } from "./ReportsTestKit";

/**
 * What the tests of changing a metrics report share: a server that holds one such report until it is deleted and answers as the
 * schema says, the two places the report is changed from, and the wizard as a person uses it. Only the network is stood in for.
 */

const CHECKOUT: IReportOwner = { level: 1, id: 7 };

type StoredReport = typeof answers.report.data.unit.report.report;

/** Over 90 days: Cycle Time (s1), Work Item Aging (s2) and Cycle Time again (s3). */
export const theStoredReport: StoredReport =
	answers.report.data.unit.report.report;

/** The same report over 60 days: Work Item Aging (s2), Cycle Time (s1) and a Cycle Time that was not there before (s5). */
export const theChangedReport: StoredReport =
	answers.edited.data.editReport.report;

const refusedAs = (reason: string) => ({
	report: null,
	refusal: { ...answers.outdated.data.editReport.refusal, reason },
});

interface ServerWithAReport {
	readonly report: StoredReport;
	/** What a save is answered with, one after the other: the report as it is stored from then on, or the reason of a refusal. */
	readonly saves?: readonly (StoredReport | string)[];
}

const schema = buildSchema(schemaText);

/** The templates of the sample, a chart without settings offering none. */
const offeringSettings = () => {
	const offered = answers.templates.data.unit.reportTemplates;
	return {
		...offered,
		templates: offered.templates.map((template) => ({
			...template,
			charts: template.charts.map((chart) => ({ settings: [], ...chart })),
		})),
	};
};

type Changes = {
	readonly editReport: () => object;
	readonly deleteReport: () => object;
};

const theDataOf = (stored: StoredReport | null, changes: Changes) => {
	const { reports, reportCreation } = answers.list.data.unit;
	return {
		blackoutPeriods: [],
		unit: {
			...answers.templates.data.unit,
			reportTemplates: offeringSettings(),
			report:
				stored === null
					? refusedAs("NOT_FOUND")
					: { report: { ...stored, notes: [] }, refusal: null },
			reports: {
				reports:
					stored === null
						? []
						: reports.reports.map((listed) => ({
								...listed,
								name: stored.name,
							})),
			},
			reportCreation,
		},
		...changes,
	};
};

const neverAnswered = () => new Promise<never>(() => {});

const restAnswerTo = (url: string): unknown => {
	// The unit and its charts stay on their way: a section shows its title from the start, and no number is looked at here.
	if (url.includes("/units/")) return neverAnswered();
	if (url.includes("/authorization/")) {
		return { isRbacEnabled: false, isSystemAdmin: true };
	}
	if (url.endsWith("/levels")) {
		return [
			{
				level: 1,
				ordinal: 1,
				unitSingular: "Team",
				unitPlural: "Teams",
				itemSingular: "Work Item",
				itemPlural: "Work Items",
				unitCount: 1,
			},
		];
	}
	return [];
};

/** Makes the stand-in of the network answer as a server that holds the report, and refuses what the schema does not allow. */
export const theServerHolds = (
	network: Mock,
	{ report, saves = [] }: ServerWithAReport,
) => {
	let stored: StoredReport | null = report;
	const answersToSaves = [...saves];
	const save = () => {
		const answer = answersToSaves.shift();
		if (answer === undefined) throw new Error("no answer to this save is set");
		if (typeof answer === "string") return refusedAs(answer);
		stored = answer;
		return { report: stored, refusal: null };
	};
	const remove = () => {
		stored = null;
		return { refusal: null };
	};
	const graphQlAnswerTo = async (request: string) => {
		const { query, variables } = JSON.parse(request);
		if (/flowMetrics|sleRisk/.test(query)) return neverAnswered();
		return structuredClone(
			await graphql({
				fieldResolver: asTheServerResolves,
				schema,
				source: query,
				variableValues: variables,
				rootValue: theDataOf(stored, {
					editReport: save,
					deleteReport: remove,
				}),
			}),
		);
	};
	network.mockImplementation(async (config: InternalAxiosRequestConfig) => {
		const url = config.url ?? "";
		return {
			data: url.endsWith("/graphql")
				? await graphQlAnswerTo(config.data)
				: await restAnswerTo(url),
			status: 200,
			statusText: "",
			headers: {},
			config,
		};
	});
};

/** A member sent as null says nothing, so it reads as one left out. */
const withoutNulls = (_: string, value: unknown) =>
	value !== null && typeof value === "object" && !Array.isArray(value)
		? Object.fromEntries(
				Object.entries(value).filter(([, member]) => member !== null),
			)
		: value;

const theQuestionsSent = (network: Mock) =>
	network.mock.calls
		.filter(([{ url }]) => String(url).endsWith("/graphql"))
		.map(([{ data }]) => JSON.parse(data, withoutNulls));

/** The names of every question and change that left the browser, in the order sent. */
export const theNamesOfWhatWasSent = (network: Mock): string[] =>
	theQuestionsSent(network).map(({ operationName }) => operationName);

/** Every save that left the browser, in the order sent. */
export const theSavesSent = (network: Mock) =>
	theQuestionsSent(network)
		.filter(({ operationName }) => operationName === "EditReport")
		.map(({ variables }) => variables);

const openInTheApp = (page: ReactNode, address = "/"): RenderResult =>
	render(
		<QueryClientProvider client={new QueryClient()}>
			<ThemeProvider theme={lightTheme}>
				<MemoryRouter initialEntries={[address]}>
					<ApiServiceContext.Provider value={getApiServices()}>
						<TerminologyProvider>
							<SnackbarErrorHandler>{page}</SnackbarErrorHandler>
						</TerminologyProvider>
					</ApiServiceContext.Provider>
				</MemoryRouter>
			</ThemeProvider>
		</QueryClientProvider>,
	);

export const openTheReport = (): RenderResult =>
	openInTheApp(<ReportView owner={CHECKOUT} reportId={theStoredReport.id} />);

export const openTheReportsTab = (): RenderResult =>
	openInTheApp(<ReportsTab owner={CHECKOUT} ownerName="Checkout" />);

const REPORTS_ADDRESS = `/levels/${CHECKOUT.level}/units/${CHECKOUT.id}/reports`;

/** The report at its own address, with the list of the unit's reports at the one above it. */
export const openTheReportAtItsAddress = (): RenderResult =>
	openInTheApp(
		<Routes>
			<Route
				path={REPORTS_ADDRESS}
				element={<ReportsTab owner={CHECKOUT} ownerName="Checkout" />}
			/>
			<Route
				path={`${REPORTS_ADDRESS}/${theStoredReport.id}`}
				element={<ReportView owner={CHECKOUT} reportId={theStoredReport.id} />}
			/>
		</Routes>,
		`${REPORTS_ADDRESS}/${theStoredReport.id}`,
	);

// --- The wizard ---

export const theWizard = () => screen.getByRole("dialog");

export const theDaysBack = () => within(theWizard()).getByRole("spinbutton");

export const enterDaysBack = (days: string) =>
	fireEvent.change(theDaysBack(), { target: { value: days } });

export const theName = () =>
	within(theWizard()).getByRole("textbox", { name: "Name" });

export const enterName = (name: string) =>
	fireEvent.change(theName(), { target: { value: name } });

/** The rows of the step Sections, from top to bottom: from each remove button outwards to the first text beside it. */
const theRows = (): HTMLElement[] =>
	within(theWizard())
		.queryAllByRole("button", { name: /^Remove / })
		.map((button) => {
			let row = button;
			while (readingOf(row) === "" && row.parentElement !== null) {
				row = row.parentElement;
			}
			return row;
		});

export const theListedCharts = () => theRows().map(readingOf);

/** The button of the row at this place, counted from 1; two rows of the same chart may name their buttons alike. */
const theButtonAt = (place: number, name: RegExp) => {
	const button = within(theRows()[place - 1]).getByRole("button", { name });
	expect(button).toBeEnabled();
	return button;
};

export const theRemoveButtonAt = (place: number) =>
	theButtonAt(place, /^Remove /);
export const theMoveUpButtonAt = (place: number) =>
	theButtonAt(place, /^Move .* up\b/);
