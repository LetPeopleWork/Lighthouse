import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { render, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router";
import { describe, expect, it, vi } from "vitest";
import type { ILevel } from "../../../models/Levels/Level";
import type { UpperUnitLevel } from "../../../models/Mapping/UnitLevel";
import {
	WorkTrackingSystemConnection,
	type WorkTrackingSystemType,
} from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import {
	ApiServiceContext,
	type IApiServiceContext,
} from "../../../services/Api/ApiServiceContext";
import { TerminologyProvider } from "../../../services/TerminologyContext";
import {
	createMockApiServiceContext,
	createMockConnectionsApi,
} from "../../../tests/MockApiServiceProvider";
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

const templateReaching = (
	workTrackingSystem: WorkTrackingSystemType,
	highestFillablePlace: number | null,
) =>
	new WorkTrackingSystemConnection({
		name: workTrackingSystem,
		workTrackingSystem,
		options: [],
		highestFillablePlace,
	});

interface WizardOpening {
	levelsAnswer?: Promise<ILevel[]>;
	configured?: WorkTrackingSystemConnection[];
	templates?: () => Promise<WorkTrackingSystemConnection[]>;
}

const openTheWizardOn = (
	level: number,
	{
		levelsAnswer = Promise.resolve(levels),
		configured = connections,
		templates = () => Promise.resolve([]),
	}: WizardOpening = {},
) =>
	render(
		<QueryClientProvider
			client={
				new QueryClient({ defaultOptions: { queries: { retry: false } } })
			}
		>
			<MemoryRouter>
				<ApiServiceContext.Provider
					value={createMockApiServiceContext({
						levelService: { getLevels: vi.fn().mockReturnValue(levelsAnswer) },
						workTrackingSystemService: {
							getConfiguredWorkTrackingSystems: vi.fn(),
						} as unknown as IApiServiceContext["workTrackingSystemService"],
						connectionsApi: {
							...createMockConnectionsApi(),
							getTrackers: templates,
						},
					})}
				>
					<TerminologyProvider>
						<CreateUpperUnitWizard
							level={level as UpperUnitLevel}
							getConnections={vi.fn().mockResolvedValue(configured)}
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

describe("the create wizard while the levels are on their way", () => {
	it("lists no connection and says nothing about the level until it knows the level's place", async () => {
		const neverArrives = new Promise<ILevel[]>(() => {});

		openTheWizardOn(5, {
			levelsAnswer: neverArrives,
			configured: [connectionReaching(2, "Reaches the second place", 2)],
		});

		await screen.findByRole("progressbar");
		expect(
			screen.queryByRole("button", { name: /Reaches/ }),
		).not.toBeInTheDocument();
		expect(
			screen.queryByText(/No connection can fill/),
		).not.toBeInTheDocument();
	});
});

describe("what the create wizard suggests when no connection can fill the level", () => {
	const onlyTheSecondPlaceConfigured = [
		connectionReaching(2, "Reaches the second place", 2),
	];

	it("suggests the supported trackers that reach every place", async () => {
		openTheWizardOn(5, {
			configured: onlyTheSecondPlaceConfigured,
			templates: () =>
				Promise.resolve([
					templateReaching("Jira", null),
					templateReaching("Linear", 2),
					templateReaching("Csv", null),
				]),
		});

		expect(await screen.findByText(/No connection can fill/)).toHaveTextContent(
			"Add a Jira or CSV connection under Settings > Connections.",
		);
	});

	it("names no tracker when the supported trackers could not be read", async () => {
		openTheWizardOn(5, {
			configured: onlyTheSecondPlaceConfigured,
			templates: () => Promise.reject(new Error("network down")),
		});

		expect(await screen.findByText(/No connection can fill/)).toHaveTextContent(
			"Add a connection under Settings > Connections.",
		);
	});
});

describe("the create wizard when the levels cannot be read", () => {
	it("says the connections could not be loaded and lists none", async () => {
		openTheWizardOn(5, {
			levelsAnswer: Promise.reject(new Error("network down")),
			configured: [connectionReaching(2, "Reaches the second place", 2)],
		});

		expect(
			await screen.findByText(
				"Could not load the connections. Reload the page to try again.",
			),
		).toBeInTheDocument();
		expect(
			screen.queryByRole("button", { name: /Reaches/ }),
		).not.toBeInTheDocument();
		expect(
			screen.queryByText(/No connection can fill/),
		).not.toBeInTheDocument();
	});
});
