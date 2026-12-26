import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { render, screen } from "@testing-library/react";
import type React from "react";
import { MemoryRouter } from "react-router";
import { describe, expect, it } from "vitest";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import answer from "../../../tests/bulkCreationAnswer.json";
import {
	createMockApiServiceContext,
	levelsFollowingTheTerms,
} from "../../../tests/MockApiServiceProvider";
import type { IReportCreationOutcome } from "../models/ReportsAcrossOwners";
import BulkResult from "./BulkResult";

// The answer is the server's own: a backend acceptance test fails when this copy stops matching what it sends.
const theOutcomesOnTheWire =
	answer.outcomes as unknown as IReportCreationOutcome[];

/** The owner's word comes from its level's words, which are read; this structure names none, so the instance's terms stand in. */
const WithTheLevelWords: React.FC<{ readonly children: React.ReactNode }> = ({
	children,
}) => (
	<QueryClientProvider client={new QueryClient()}>
		<ApiServiceContext.Provider
			value={createMockApiServiceContext({
				levelService: levelsFollowingTheTerms(),
			})}
		>
			{children}
		</ApiServiceContext.Provider>
	</QueryClientProvider>
);

const renderTheResult = () =>
	render(
		<MemoryRouter>
			<BulkResult
				count={theOutcomesOnTheWire.length}
				minimumLengthDays={14}
				run={{ status: "success", outcomes: theOutcomesOnTheWire }}
				pickedNames={new Map()}
				onDone={() => {}}
			/>
		</MemoryRouter>,
		{ wrapper: WithTheLevelWords },
	);

describe("The bulk creation result, read from the server's own answer", () => {
	it("names each owner as it is called, with no word for its kind before the name", () => {
		renderTheResult();

		expect(screen.getByText("Zenith", { exact: true })).toBeInTheDocument();
		expect(screen.getByText("Apollo", { exact: true })).toBeInTheDocument();
		expect(screen.queryByText("Team Zenith", { exact: true })).toBeNull();
	});

	it("keeps a not-created owner's reason on its row", () => {
		renderTheResult();

		expect(
			screen.getByText(
				"Not created: its kept history starts 30 Jul 2026. Keep more history under Closed Items Cutoff in its settings.",
				{ exact: true },
			),
		).toBeInTheDocument();
	});
});
