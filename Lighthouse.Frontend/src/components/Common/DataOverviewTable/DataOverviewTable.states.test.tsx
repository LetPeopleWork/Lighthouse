import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { render, screen } from "@testing-library/react";
import { BrowserRouter } from "react-router";
import { describe, expect, it, vi } from "vitest";
import type { IFeatureOwner } from "../../../models/IFeatureOwner";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { createMockApiServiceContext } from "../../../tests/MockApiServiceProvider";
import { aReportList, aReportService } from "../../../tests/ReportsTestKit";
import DataOverviewTable from "./DataOverviewTable";

vi.mock("../../../services/TerminologyContext", () => ({
	useTerminology: () => ({ getTerm: (key: string) => key }),
}));

const aTeam: IFeatureOwner = {
	id: 1,
	name: "Team 1",
	remainingFeatures: 5,
	features: [],
	tags: [],
	lastUpdated: new Date(),
	serviceLevelExpectationProbability: 0,
	serviceLevelExpectationRange: 0,
	systemWIPLimit: 0,
} as unknown as IFeatureOwner;

const renderTable = (
	state: { isLoading?: boolean; hasError?: boolean },
	data: IFeatureOwner[],
	filterText = "",
) => {
	const services = createMockApiServiceContext({
		reportService: aReportService({
			getReports: vi.fn().mockResolvedValue(aReportList([])),
		}),
	});
	render(
		<QueryClientProvider client={new QueryClient()}>
			<ApiServiceContext.Provider value={services}>
				<BrowserRouter>
					<DataOverviewTable
						data={data}
						api="teams"
						title="Teams"
						onDelete={vi.fn()}
						filterText={filterText}
						{...state}
					/>
				</BrowserRouter>
			</ApiServiceContext.Provider>
		</QueryClientProvider>,
	);
};

const neitherRowsNorTheirAbsence = () => {
	expect(screen.queryByText(/No Teams found/)).not.toBeInTheDocument();
	expect(screen.queryByTestId("datagrid-container")).not.toBeInTheDocument();
};

describe("DataOverviewTable while its units are on their way or could not be loaded", () => {
	it.each([
		["no units known yet", []],
		["units known from before", [aTeam]],
	])("shows a spinner and nothing else while loading, with %s", (_, data) => {
		renderTable(
			{ isLoading: true },
			data as IFeatureOwner[],
			"nothing matches",
		);

		expect(
			screen.getByTestId("loading-animation-progress-indicator"),
		).toBeInTheDocument();
		neitherRowsNorTheirAbsence();
	});

	it.each([
		["no units known", []],
		["units known from before", [aTeam]],
	])("says it could not load, and nothing else, with %s", (_, data) => {
		renderTable({ hasError: true }, data as IFeatureOwner[], "nothing matches");

		expect(
			screen.getByText("Error loading data. Please try again later."),
		).toBeInTheDocument();
		neitherRowsNorTheirAbsence();
	});

	it("says there are no units once it has loaded none, with no spinner or failure", () => {
		renderTable({}, []);

		expect(screen.getByText(/No Teams found\./)).toBeInTheDocument();
		expect(
			screen.queryByTestId("loading-animation-progress-indicator"),
		).not.toBeInTheDocument();
		expect(
			screen.queryByText("Error loading data. Please try again later."),
		).not.toBeInTheDocument();
	});

	it("says no unit matches the filter once loaded", () => {
		renderTable({}, [aTeam], "nothing matches");

		expect(
			screen.getByText(/No Teams found matching the filter/),
		).toBeInTheDocument();
		expect(screen.queryByTestId("datagrid-container")).not.toBeInTheDocument();
	});
});
