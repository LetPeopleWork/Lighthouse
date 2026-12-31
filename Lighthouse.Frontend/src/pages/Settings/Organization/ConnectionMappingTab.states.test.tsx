import { fireEvent, screen, waitFor } from "@testing-library/react";
import { MemoryRouter } from "react-router";
import { describe, expect, it, vi } from "vitest";
import type { ILevel } from "../../../models/Levels/Level";
import type { IConnectionMapping } from "../../../models/Mapping/ConnectionMapping";
import { WorkTrackingSystemConnection } from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import { ApiError } from "../../../services/Api/ApiError";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import type { IConnectionMappingService } from "../../../services/Api/ConnectionMappingService";
import { connectionsApiOver } from "../../../tests/connectionsApiOver";
import {
	createMockApiServiceContext,
	createMockConnectionMappingService,
	createMockWorkTrackingSystemService,
} from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import ConnectionMappingTab from "./ConnectionMappingTab";

const aJiraConnection = () =>
	new WorkTrackingSystemConnection({
		id: 1,
		name: "Jira",
		workTrackingSystem: "Jira",
		options: [],
	});

const theMapping: IConnectionMapping = {
	connectionId: 1,
	usesItemTypes: true,
	version: "v-1",
	levels: [
		{
			level: 1,
			unitCount: 2,
			types: [{ name: "Story", onBothLevels: false }],
		},
	],
};

const openTheTab = ({
	connections,
	mappings = {},
	levels = () => new Promise<ILevel[]>(() => {}),
}: {
	connections: () => Promise<WorkTrackingSystemConnection[]>;
	mappings?: Partial<IConnectionMappingService>;
	levels?: () => Promise<ILevel[]>;
}) => {
	const workTrackingSystemService = createMockWorkTrackingSystemService();
	workTrackingSystemService.getConfiguredWorkTrackingSystems =
		vi.fn(connections);
	const connectionMappingService = {
		...createMockConnectionMappingService(),
		getMapping: vi.fn().mockResolvedValue(theMapping),
		...mappings,
	};
	renderWithQueryClient(
		<ApiServiceContext.Provider
			value={createMockApiServiceContext({
				connectionsApi: connectionsApiOver(workTrackingSystemService),
				workTrackingSystemService,
				connectionMappingService,
				levelService: { getLevels: vi.fn(levels) },
			})}
		>
			<MemoryRouter>
				<ConnectionMappingTab />
			</MemoryRouter>
		</ApiServiceContext.Provider>,
	);
	return { workTrackingSystemService, connectionMappingService };
};

describe("ConnectionMappingTab, when what it reads is late or missing", () => {
	it.each([
		["could not be read", () => Promise.reject(new Error("down"))],
		[
			"is refused",
			() => Promise.reject(new ApiError(403, "You may not read them.")),
		],
	])(
		"says it could not load when the connections list %s, and asks again on Try again",
		async (_, connections) => {
			const { workTrackingSystemService } = openTheTab({ connections });

			expect(
				await screen.findByText("Could not load the mapping."),
			).toBeInTheDocument();
			fireEvent.click(screen.getByRole("button", { name: "Try again" }));

			await waitFor(() =>
				expect(
					workTrackingSystemService.getConfiguredWorkTrackingSystems,
				).toHaveBeenCalledTimes(2),
			);
		},
	);

	it("names the level above by the Portfolio term until the levels are read", async () => {
		openTheTab({
			connections: () => Promise.resolve([aJiraConnection()]),
			mappings: {
				getMapping: vi.fn().mockResolvedValue({
					...theMapping,
					levels: [{ level: 2, unitCount: 0, types: [] }],
				}),
			},
		});

		expect(await screen.findByText("Portfolio level")).toBeInTheDocument();
	});

	it("names a level by the Team term until the levels are read, and reads the mapping again after a refused add", async () => {
		const { connectionMappingService } = openTheTab({
			connections: () => Promise.resolve([aJiraConnection()]),
			mappings: {
				addType: vi.fn().mockRejectedValue(new Error("changed meanwhile")),
			},
		});

		expect(await screen.findByText("Team level")).toBeInTheDocument();
		expect(
			screen.queryByRole("button", { name: "Copy mapping from…" }),
		).not.toBeInTheDocument();
		fireEvent.click(screen.getByRole("button", { name: "+ Add type" }));
		expect(
			screen.getByRole("heading", { name: "Add a type to the Team level" }),
		).toBeInTheDocument();
		expect(
			screen.getByText(
				"2 Teams on this connection could read it. None reads it until it is ticked.",
			),
		).toBeInTheDocument();
		fireEvent.change(screen.getByRole("textbox", { name: "Type" }), {
			target: { value: "Task" },
		});
		fireEvent.click(screen.getByRole("button", { name: "Add" }));

		expect(
			await screen.findByText("Could not save. Try again."),
		).toBeInTheDocument();
		expect(connectionMappingService.addType).toHaveBeenCalledWith(
			1,
			1,
			"Task",
			"v-1",
		);
		await waitFor(() =>
			expect(connectionMappingService.getMapping).toHaveBeenCalledTimes(2),
		);
	});
});
