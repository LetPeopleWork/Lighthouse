import { screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router";
import { describe, expect, it, vi } from "vitest";
import { settingsTabPath } from "../../../models/Settings/settingsAreas";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { createMockApiServiceContext } from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import LevelsBox from "./LevelsBox";

/**
 * An admin sees which level needs setting up: the Levels table has a Mapped column naming the connections that map
 * each level, marks a level no connection maps as "not set up yet" with a link to Connection mapping, and never
 * marks a level while the mapping is on its way or could not be read.
 */

const theTwoLevels = [
	{
		level: 1,
		ordinal: 1,
		unitSingular: "Squad",
		unitPlural: "Squads",
		itemSingular: "Task",
		itemPlural: "Tasks",
	},
	{
		level: 2,
		ordinal: 2,
		unitSingular: "Portfolio",
		unitPlural: "Portfolios",
		itemSingular: "Feature",
		itemPlural: "Features",
	},
];

const jiraProdMapsOnlyTheFirstLevel = [
	{ level: 1, mappedOn: ["Azure prod", "Jira prod"] },
	{ level: 2, mappedOn: [] },
];

const NOT_SET_UP_YET = "not set up yet";
const LINK_TEXT = /Set up in Connection mapping/;

const openTheLevelsBox = (getLevelsMappedOn: ReturnType<typeof vi.fn>) =>
	renderWithQueryClient(
		<MemoryRouter>
			<ApiServiceContext.Provider
				value={createMockApiServiceContext({
					levelService: {
						getLevels: vi.fn().mockResolvedValue(theTwoLevels),
						getLevelsMappedOn,
					},
				} as Parameters<typeof createMockApiServiceContext>[0])}
			>
				<LevelsBox />
			</ApiServiceContext.Provider>
		</MemoryRouter>,
	);

const theLevelsTableHasLoaded = () =>
	screen.findByRole("columnheader", { name: "Mapped" });

const rowOf = (levelWord: string) =>
	screen.getByRole("row", { name: new RegExp(levelWord) });

describe("LevelsBox Mapped column", () => {
	it("shows the table at once and marks no level while the mapping is on its way", async () => {
		openTheLevelsBox(vi.fn().mockReturnValue(new Promise(() => {})));

		await theLevelsTableHasLoaded();

		expect(screen.getByRole("row", { name: /Squad/ })).toBeInTheDocument();
		expect(screen.getByRole("row", { name: /Portfolio/ })).toBeInTheDocument();
		expect(screen.queryByText(NOT_SET_UP_YET)).toBeNull();
		expect(screen.queryByText(/Could not read/)).toBeNull();
		expect(screen.queryByRole("link", { name: LINK_TEXT })).toBeNull();
	});

	it("says could not read with Try again, keeps the table and marks no level, then marks the unmapped level once the retry answers", async () => {
		const getLevelsMappedOn = vi
			.fn()
			.mockRejectedValueOnce(new Error("down"))
			.mockResolvedValue(jiraProdMapsOnlyTheFirstLevel);
		openTheLevelsBox(getLevelsMappedOn);

		await within(await screen.findByRole("row", { name: /Squad/ })).findByText(
			/Could not read/,
		);

		expect(screen.getByRole("row", { name: /Squad/ })).toBeInTheDocument();
		expect(screen.getByRole("row", { name: /Portfolio/ })).toBeInTheDocument();
		expect(screen.queryByText(NOT_SET_UP_YET)).toBeNull();

		await userEvent.click(
			within(rowOf("Squad")).getByRole("button", { name: "Try again" }),
		);

		expect(await screen.findByText(NOT_SET_UP_YET)).toBeInTheDocument();
		expect(getLevelsMappedOn).toHaveBeenCalledTimes(2);
		expect(screen.queryByText(/Could not read/)).toBeNull();
	});

	it("names every connection on a mapped level, marks only the unmapped level and links it to Connection mapping", async () => {
		openTheLevelsBox(vi.fn().mockResolvedValue(jiraProdMapsOnlyTheFirstLevel));

		await screen.findByText(NOT_SET_UP_YET);

		expect(screen.getAllByText(NOT_SET_UP_YET)).toHaveLength(1);
		expect(
			within(rowOf("Squad")).getByText("Azure prod, Jira prod"),
		).toBeInTheDocument();
		expect(within(rowOf("Squad")).queryByText(NOT_SET_UP_YET)).toBeNull();
		expect(
			within(rowOf("Squad")).queryByRole("link", { name: LINK_TEXT }),
		).toBeNull();
		expect(
			within(rowOf("Portfolio")).getByText(NOT_SET_UP_YET),
		).toBeInTheDocument();
		expect(
			within(rowOf("Portfolio")).getByRole("link", { name: LINK_TEXT }),
		).toHaveAttribute(
			"href",
			settingsTabPath("organization", "connection-mapping"),
		);
	});

	it("marks no level the answer does not list", async () => {
		openTheLevelsBox(
			vi.fn().mockResolvedValue([{ level: 1, mappedOn: ["Jira prod"] }]),
		);

		await within(await screen.findByRole("row", { name: /Squad/ })).findByText(
			"Jira prod",
		);

		expect(within(rowOf("Portfolio")).queryByText(NOT_SET_UP_YET)).toBeNull();
		expect(
			within(rowOf("Portfolio")).queryByRole("link", { name: LINK_TEXT }),
		).toBeNull();
	});
});
