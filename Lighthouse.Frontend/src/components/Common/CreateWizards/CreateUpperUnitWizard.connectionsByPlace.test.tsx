import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { render, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router";
import { describe, expect, it, vi } from "vitest";
import type { ILevel } from "../../../models/Levels/Level";
import type { UpperUnitLevel } from "../../../models/Mapping/UnitLevel";
import { WorkTrackingSystemConnection } from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { TerminologyProvider } from "../../../services/TerminologyContext";
import { createMockApiServiceContext } from "../../../tests/MockApiServiceProvider";
import CreateUpperUnitWizard from "./CreateUpperUnitWizard";

vi.mock("../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({ status: "ready", canCreatePortfolio: true }),
}));

/** Levels whose ids are not their places: a level was removed and another added back. */
const levels: ILevel[] = [
	{ level: 1, ordinal: 1, unitSingular: "Squad", unitPlural: "Squads" },
	{
		level: 3,
		ordinal: 2,
		unitSingular: "Initiative",
		unitPlural: "Initiatives",
	},
	{ level: 5, ordinal: 3, unitSingular: "Program", unitPlural: "Programs" },
].map((each) => ({
	...each,
	itemSingular: "Work Item",
	itemPlural: "Work Items",
}));

const connectionReaching = (
	id: number,
	name: string,
	highestFillablePlace: number | null,
) =>
	new WorkTrackingSystemConnection({
		id,
		name,
		workTrackingSystem: "Jira",
		options: [],
		highestFillablePlace,
	});

const connections = [
	connectionReaching(1, "Reaches everywhere", null),
	connectionReaching(2, "Reaches the second place", 2),
	connectionReaching(3, "Also reaches everywhere", null),
];

const openTheWizardOn = (level: number) =>
	render(
		<QueryClientProvider
			client={
				new QueryClient({ defaultOptions: { queries: { retry: false } } })
			}
		>
			<MemoryRouter>
				<ApiServiceContext.Provider
					value={createMockApiServiceContext({
						levelService: { getLevels: vi.fn().mockResolvedValue(levels) },
					})}
				>
					<TerminologyProvider>
						<CreateUpperUnitWizard
							level={level as UpperUnitLevel}
							getConnections={vi.fn().mockResolvedValue(connections)}
							validateUnitSettings={vi.fn().mockResolvedValue(true)}
							saveUnitSettings={vi.fn().mockResolvedValue(undefined)}
							onCancel={vi.fn()}
						/>
					</TerminologyProvider>
				</ApiServiceContext.Provider>
			</MemoryRouter>
		</QueryClientProvider>,
	);

describe("the connections the create wizard offers, by the place of the level", () => {
	it("offers a connection that reaches the second place on the level that sits there, whatever its id", async () => {
		openTheWizardOn(3);

		expect(
			await screen.findByRole("button", { name: "Reaches the second place" }),
		).toBeInTheDocument();
	});

	it("refuses that connection on the level above, whatever its id", async () => {
		openTheWizardOn(5);

		expect(
			await screen.findByRole("button", { name: "Reaches everywhere" }),
		).toBeInTheDocument();
		expect(
			screen.queryByRole("button", { name: "Reaches the second place" }),
		).not.toBeInTheDocument();
	});
});
