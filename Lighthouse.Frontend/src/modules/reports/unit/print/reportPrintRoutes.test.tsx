import { act, screen, waitFor } from "@testing-library/react";
import { Suspense } from "react";
import { MemoryRouter, Route, Routes } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { ApiServiceContext } from "../../../../services/Api/ApiServiceContext";
import { TerminologyProvider } from "../../../../services/TerminologyContext";
import {
	createMockApiServiceContext,
	createMockTerminologyService,
	createMockUnitService,
} from "../../../../tests/MockApiServiceProvider";
import { aReportsApi } from "../../../../tests/ReportsTestKit";
import { renderWithQueryClient } from "../../../../tests/renderWithQueryClient";
import type { PrintReadPort } from "./printReadPort";
import type { PrintTerms } from "./printTerms";
import { reportPrintRoutes } from "./reportPrintRoutes";

/**
 * What the print page is handed, as it is handed it at runtime. A type that names only the reads is erased when the
 * code runs, so the whole report service, with its create, edit and delete, could still reach the page; the routes
 * hand it new objects holding the three reads and what it needs about the instance's terms - reading a term,
 * whether they are still loading or failed, and asking for them again on Retry - and nothing else.
 */

const { handed } = vi.hoisted(() => ({
	handed: [] as Record<string, unknown>[],
}));

vi.mock("./ReportPrintPage", () => {
	const ReportPrintPage = (props: Record<string, unknown>) => {
		handed.push(props);
		return <p>the print page</p>;
	};
	return { default: ReportPrintPage, ReportPrintPage };
});

beforeEach(() => {
	handed.length = 0;
});

/** The one prop the page was handed that holds the named member. */
const theInputHolding = (member: string): object | undefined =>
	handed
		.flatMap((props) => Object.values(props))
		.find(
			(value): value is object =>
				typeof value === "object" && value !== null && member in value,
		);

describe("what the print routes hand the print page", () => {
	it("is the reads of the report, its notes and the owner's name, and the instance's terms, each holding exactly what the page reads", async () => {
		const unitService = createMockUnitService();
		const reportsApi = aReportsApi();
		renderWithQueryClient(
			<MemoryRouter initialEntries={["/print/teams/1/reports/42"]}>
				<ApiServiceContext.Provider
					value={createMockApiServiceContext({ unitService, reportsApi })}
				>
					<TerminologyProvider>
						<Suspense fallback={null}>
							<Routes>{reportPrintRoutes()}</Routes>
						</Suspense>
					</TerminologyProvider>
				</ApiServiceContext.Provider>
			</MemoryRouter>,
		);
		await screen.findByText("the print page");

		const reads = theInputHolding("getReport") as PrintReadPort;
		expect(Object.keys(reads).sort((a, b) => a.localeCompare(b))).toEqual([
			"getNotes",
			"getReport",
			"getUnit",
		]);
		reads.getUnit(3, 8);
		expect(unitService.getUnit).toHaveBeenCalledWith(3, 8);
		await reads.getNotes({ level: 3, id: 8 }, 42);
		expect(reportsApi.getNotes).toHaveBeenCalledWith({ level: 3, id: 8 }, 42);
		expect(
			Object.keys(theInputHolding("getTerm") ?? {}).sort((a, b) =>
				a.localeCompare(b),
			),
		).toEqual([
			"error",
			"getTerm",
			"isLoading",
			"itemWordsOf",
			"refetch",
			"wordsOf",
		]);
	});
});

describe("Retry after the words of a report could not be read", () => {
	const theTerms = () => handed.at(-1)?.terms as PrintTerms;

	it.each([
		{ failed: "terms", kept: "levels" },
		{ failed: "levels", kept: "terms" },
	] as const)(
		"asks again for the $failed that failed and leaves the $kept alone",
		async ({ failed, kept }) => {
			const asked = {
				terms: vi.fn().mockResolvedValue([]),
				levels: vi.fn().mockResolvedValue([]),
			};
			asked[failed].mockRejectedValueOnce(new Error("offline"));
			renderWithQueryClient(
				<MemoryRouter initialEntries={["/print/levels/2/units/7/reports/3"]}>
					<ApiServiceContext.Provider
						value={createMockApiServiceContext({
							terminologyService: {
								...createMockTerminologyService(),
								getAllTerminology: asked.terms,
							},
							levelService: { getLevels: asked.levels },
						})}
					>
						<TerminologyProvider>
							<Suspense fallback={null}>
								<Routes>{reportPrintRoutes()}</Routes>
							</Suspense>
						</TerminologyProvider>
					</ApiServiceContext.Provider>
				</MemoryRouter>,
			);
			await screen.findByText("the print page");
			await waitFor(() => {
				expect(theTerms().isLoading).toBe(false);
				expect(theTerms().error).not.toBeNull();
			});

			act(() => theTerms().refetch());

			await waitFor(() => expect(theTerms().error).toBeNull());
			expect(asked[kept]).toHaveBeenCalledTimes(1);
		},
	);
});

describe("the print address of a report at its level and number", () => {
	const renderAt = (address: string) =>
		renderWithQueryClient(
			<MemoryRouter initialEntries={[address]}>
				<ApiServiceContext.Provider value={createMockApiServiceContext({})}>
					<TerminologyProvider>
						<Suspense fallback={null}>
							<Routes>
								{reportPrintRoutes()}
								<Route path="/" element={<p>the overview</p>} />
							</Routes>
						</Suspense>
					</TerminologyProvider>
				</ApiServiceContext.Provider>
			</MemoryRouter>,
		);

	it.each([
		["/print/levels/1/units/7/reports/3", 1],
		["/print/levels/2/units/7/reports/3", 2],
		["/print/levels/3/units/7/reports/3", 3],
	])(
		"opens %s as the report of a unit on level %s",
		async (address, ownerLevel) => {
			renderAt(address);

			await screen.findByText("the print page");
			expect(handed.at(-1)).toMatchObject({ ownerLevel });
		},
	);

	it("opens no print page for a level that does not exist", async () => {
		renderAt("/print/levels/0/units/7/reports/3");

		await screen.findByText("the overview");
		expect(screen.queryByText("the print page")).not.toBeInTheDocument();
	});
});
