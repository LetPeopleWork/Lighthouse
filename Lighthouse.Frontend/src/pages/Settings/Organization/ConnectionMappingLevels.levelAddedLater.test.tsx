import { screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { IConnectionMapping } from "../../../models/Mapping/ConnectionMapping";
import type { IAdditionalFieldDefinition } from "../../../models/WorkTracking/AdditionalFieldDefinition";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { createMockApiServiceContext } from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import ConnectionMappingLevels from "./ConnectionMappingLevels";

const fields: IAdditionalFieldDefinition[] = [
	{ id: 11, displayName: "Epic Link", reference: "customfield_11" },
];

/** A Jira connection on three levels; the Value Stream level was added after the upgrade, so nothing is stored for it yet. */
const aMappingWithALevelAddedLater: IConnectionMapping = {
	connectionId: 7,
	usesItemTypes: true,
	version: "v-mapping",
	levels: [
		{
			level: 1,
			unitCount: 0,
			types: [],
			defaults: { parentSources: null, estimation: null },
			defaultsVersion: "v-teams",
		},
		{
			level: 3,
			unitCount: 0,
			types: [],
			defaults: { parentSources: null, estimation: null },
		},
	] as IConnectionMapping["levels"],
};

const saveLevelDefaults = vi.fn();

const openTheConnectionMappingTab = () =>
	renderWithQueryClient(
		<ApiServiceContext.Provider
			value={createMockApiServiceContext({
				connectionMappingService: { saveLevelDefaults },
			})}
		>
			<ConnectionMappingLevels
				mapping={aMappingWithALevelAddedLater}
				wordsOf={(level) =>
					level === 1
						? { unitSingular: "Team", unitPlural: "Teams" }
						: { unitSingular: "Value Stream", unitPlural: "Value Streams" }
				}
				onAdd={vi.fn()}
				onRemove={vi.fn()}
				defaults={{ fields, tracker: "Jira", onSaved: vi.fn() }}
			/>
		</ApiServiceContext.Provider>,
	);

describe("Connection mapping with a level added after the upgrade", () => {
	beforeEach(() => {
		saveLevelDefaults.mockReset();
		saveLevelDefaults.mockResolvedValue(undefined);
	});

	it("puts each level in its own box, with 'Defaults' one heading below the level's name", () => {
		openTheConnectionMappingTab();

		const boxes = ["Team level", "Value Stream level"].map((name) =>
			screen
				.getByRole("heading", { level: 4, name })
				.closest(".MuiPaper-outlined"),
		);
		const labels = screen.getAllByRole("heading", {
			level: 5,
			name: "Defaults",
		});

		expect(boxes[0]).not.toBeNull();
		expect(boxes[1]).not.toBe(boxes[0]);
		expect(labels.map((label) => label.closest(".MuiPaper-outlined"))).toEqual(
			boxes,
		);
	});

	it("shows the level defaults of a level that holds none yet, and saves its first defaults without a version", async () => {
		openTheConnectionMappingTab();

		expect(
			screen.getAllByRole("heading", { name: "Defaults" }),
		).toHaveLength(2);

		const parentSourceEdits = screen.getAllByRole("button", {
			name: "Edit Parent sources",
		});
		await userEvent.click(parentSourceEdits[1]);
		await userEvent.click(
			screen.getByRole("combobox", { name: "Add a source" }),
		);
		await userEvent.click(
			await screen.findByRole("option", { name: "Epic Link" }),
		);
		await userEvent.click(screen.getByRole("button", { name: "Save" }));
		await userEvent.click(
			await screen.findByRole("button", { name: "Save only" }),
		);

		await waitFor(() => expect(saveLevelDefaults).toHaveBeenCalledTimes(1));
		const [connectionId, level, , version, startUpdates] =
			saveLevelDefaults.mock.calls[0];
		expect([connectionId, level, startUpdates]).toEqual([7, 3, false]);
		expect(version ?? null).toBeNull();
	});
});
