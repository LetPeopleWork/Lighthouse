import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { act, render, screen } from "@testing-library/react";
import axios, { AxiosError, type InternalAxiosRequestConfig } from "axios";
import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";
import SnackbarErrorHandler from "../../../components/Common/SnackbarErrorHandler/SnackbarErrorHandler";
import {
	ApiServiceContext,
	getApiServices,
} from "../../../services/Api/ApiServiceContext";
import {
	createMockRbacService,
	levelsFollowingTheTerms,
} from "../../../tests/MockApiServiceProvider";
import {
	defaultTerms,
	LIST_COULD_NOT_LOAD,
	summaryFor,
} from "../../../tests/ReportsTestKit";
import type { IReportOwner } from "../models/Report";
import notAllowed from "../samples/not-allowed-answer.json";
import unitReports from "../samples/unit-reports-answer.json";
import ReportsTab from "./ReportsTab";
import { reportsQueryKeyOf } from "./reportOwner";

/**
 * What the Reports tab says when the reader may not read the unit's reports, from the server's answer to the screen:
 * the services are the real ones and only the network is stood in for. The page around the tab refuses first when it is
 * opened without the right, so a reader meets this when the right goes away while the page is open.
 */
const server = await vi.hoisted(async () => {
	const { default: realAxios } = await import("axios");
	const answer = vi.fn();
	realAxios.defaults.adapter = answer;
	return answer;
});

vi.mock(
	"../../../services/UsageData/usageDataReporter",
	async (importOriginal) => ({
		...(await importOriginal<
			typeof import("../../../services/UsageData/usageDataReporter")
		>()),
		useUsageDataReporter: () => vi.fn(),
	}),
);

vi.mock("../../../services/TerminologyContext", () => ({
	useTerminology: () => ({
		getTerm: (key: string) => defaultTerms[key] ?? key,
		isLoading: false,
		error: null,
		refetchTerminology: () => {},
	}),
}));

const CHECKOUT: IReportOwner = { level: 3, id: 12 };

const NO_ACCESS = "You don't have access to these reports.";

const theServerAnswers = (body: unknown, status = 200) =>
	server.mockImplementation((config: InternalAxiosRequestConfig) => {
		const response = {
			data: body,
			status,
			statusText: "",
			headers: {},
			config,
		};
		return status < 400
			? Promise.resolve(response)
			: Promise.reject(
					new AxiosError("refused", undefined, config, null, response),
				);
	});

// The tab also asks for the licence, which is no part of reading the list.
const addressesTheListWasAskedAt = () =>
	server.mock.calls
		.map(([config]) => axios.getUri(config))
		.filter((address) => !address.endsWith("/license"));

const openTheTab = (retry: number) => {
	const queryClient = new QueryClient({
		defaultOptions: { queries: { retry, retryDelay: 0 } },
	});
	const rbacService = createMockRbacService();
	rbacService.getAuthorizationSummary = vi
		.fn()
		.mockResolvedValue(summaryFor("reader", CHECKOUT));
	const services = {
		...getApiServices(),
		rbacService,
		levelService: levelsFollowingTheTerms(),
	};
	render(
		<QueryClientProvider client={queryClient}>
			<MemoryRouter>
				<ApiServiceContext.Provider value={services}>
					<SnackbarErrorHandler>
						<ReportsTab owner={CHECKOUT} />
					</SnackbarErrorHandler>
				</ApiServiceContext.Provider>
			</MemoryRouter>
		</QueryClientProvider>,
	);
	return () =>
		act(() =>
			queryClient.invalidateQueries({ queryKey: reportsQueryKeyOf(CHECKOUT) }),
		);
};

describe("The Reports tab of a unit the reader may not read", () => {
	beforeEach(() => {
		server.mockReset();
	});

	it("replaces the list by the no-access text once access is gone, and does not ask again", async () => {
		theServerAnswers(unitReports);
		const readAgain = openTheTab(2);
		await screen.findByRole("link", { name: "Engagement start" });
		server.mockClear();
		theServerAnswers(notAllowed);

		await readAgain();

		expect(await screen.findByText(NO_ACCESS)).toBeVisible();
		expect(screen.queryByRole("link", { name: "Engagement start" })).toBeNull();
		expect(screen.queryByRole("button", { name: "Retry" })).toBeNull();
		expect(screen.queryByText(LIST_COULD_NOT_LOAD)).toBeNull();
		expect(addressesTheListWasAskedAt()).toEqual(["/api/graphql"]);
	});

	it("says that the reports could not be loaded, with Retry, when blocked mode refuses with the same status", async () => {
		theServerAnswers(
			"Access denied: Premium license required for authentication feature.",
			403,
		);

		openTheTab(0);

		expect(await screen.findByText(LIST_COULD_NOT_LOAD)).toBeVisible();
		expect(screen.getByRole("button", { name: "Retry" })).toBeEnabled();
		expect(screen.queryByText(NO_ACCESS)).toBeNull();
		expect(addressesTheListWasAskedAt()).toEqual(["/api/graphql"]);
	});
});
