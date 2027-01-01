import { screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { LevelWords } from "../../../models/Levels/LevelWords";
import type {
	ILevelDefaults,
	IMappedLevel,
} from "../../../models/Mapping/ConnectionMapping";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import { ApiError } from "../../../services/Api/ApiError";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { TerminologyProvider } from "../../../services/TerminologyContext";
import {
	createMockApiServiceContext,
	createMockOrganisationApi,
} from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import { LevelDefaultsBlock } from "./LevelDefaultsBlock";

const { reportUsage } = vi.hoisted(() => ({ reportUsage: vi.fn() }));
vi.mock("../../../services/UsageData/usageDataReporter", async (original) => ({
	...(await original()),
	useUsageDataReporter: () => reportUsage,
}));

const fields = [
	{ id: 11, displayName: "Epic Link", reference: "customfield_11" },
	{ id: 12, displayName: "Points", reference: "customfield_12" },
];

const nothingSet: ILevelDefaults = {
	parentSources: null,
	estimation: null,
	dependencyField: null,
	sizeEstimateField: null,
	featureOwnerField: null,
};

const aLevel = (
	level: number,
	defaults: Partial<ILevelDefaults>,
): IMappedLevel => ({
	level,
	unitCount: 3,
	types: [],
	defaults: { ...nothingSet, ...defaults },
});

const wordsOfLevel: Record<number, LevelWords> = {
	1: { unitSingular: "Team", unitPlural: "Teams" },
	2: { unitSingular: "Portfolio", unitPlural: "Portfolios" },
	3: { unitSingular: "Strategy", unitPlural: "Strategies" },
};

const theLevels = [
	{ level: 1, items: ["Work Item", "Work Items"] },
	{ level: 2, items: ["Feature", "Features"] },
	{ level: 3, items: ["Initiative", "Initiatives"] },
].map(({ level, items: [itemSingular, itemPlural] }) => ({
	level,
	ordinal: level,
	...wordsOfLevel[level],
	itemSingular,
	itemPlural,
}));

const saveLevelDefaults = vi.fn();
const onSaved = vi.fn();

const theirWordForFeatures = [
	{
		key: TERMINOLOGY_KEYS.FEATURES,
		defaultValue: "Features",
		value: "Epics",
		description: "",
	},
];

const theBlockOf = (level: IMappedLevel, version?: string) => (
	<ApiServiceContext.Provider
		value={createMockApiServiceContext({
			connectionMappingService: { saveLevelDefaults },
			levelService: { getLevels: vi.fn().mockResolvedValue(theLevels) },
		})}
	>
		<LevelDefaultsBlock
			connectionId={7}
			level={level}
			version={version}
			fields={fields}
			words={wordsOfLevel[level.level]}
			onSaved={onSaved}
		/>
	</ApiServiceContext.Provider>
);

const renderTheBlockOf = (level: IMappedLevel, version?: string) =>
	renderWithQueryClient(theBlockOf(level, version));

const press = (name: string) =>
	userEvent.click(screen.getByRole("button", { name }));

const pick = async (list: string, option: string) => {
	await userEvent.click(screen.getByRole("combobox", { name: list }));
	await userEvent.click(await screen.findByRole("option", { name: option }));
};

const whatWasSent = () => saveLevelDefaults.mock.calls[0]?.[2];

describe("Editing a level's defaults", () => {
	beforeEach(() => {
		saveLevelDefaults.mockReset();
		saveLevelDefaults.mockResolvedValue(undefined);
		onSaved.mockReset();
		reportUsage.mockReset();
	});

	it.each([
		{
			setting: "Parent sources",
			level: 1,
			units: "Teams",
			what: "Their parents change",
		},
		{
			setting: "Size Estimate",
			level: 1,
			units: "Teams",
			what: "Their Features' sizes change",
		},
		{
			setting: "Dependency",
			level: 2,
			units: "Portfolios",
			what: "Their dependencies change",
		},
		{
			setting: "Size Estimate",
			level: 2,
			units: "Portfolios",
			what: "Their Features' sizes change",
		},
		{
			setting: "Feature Owner",
			level: 2,
			units: "Portfolios",
			what: "Their Features' owners change",
		},
		{
			setting: "Parent sources",
			level: 3,
			units: "Strategies",
			what: "Their parents change",
		},
		{
			setting: "Size Estimate",
			level: 3,
			units: "Strategies",
			what: "Their Initiatives' sizes change",
		},
	])(
		"asks about level $level's $setting in that level's own words, without a count",
		async ({ setting, level, units, what }) => {
			renderTheBlockOf(aLevel(level, {}));

			await press(`Edit ${setting}`);
			await press("Save");

			const question = screen.getByRole("dialog", {
				name: `Update the ${units} that follow this default?`,
			});
			await waitFor(() =>
				expect(question).toHaveAccessibleDescription(
					`This updates the ${units} that follow the ${units} level's ${setting} default. ${what} only once they have been updated. Save only: they change at their next scheduled update.`,
				),
			);
		},
	);

	it("asks about the Team level's Size Estimate with the renamed word for Features", async () => {
		renderWithQueryClient(
			<ApiServiceContext.Provider
				value={createMockApiServiceContext({
					connectionMappingService: { saveLevelDefaults },
					levelService: { getLevels: vi.fn().mockResolvedValue(theLevels) },
					organisationApi: {
						...createMockOrganisationApi(),
						getTerminology: vi.fn().mockResolvedValue(theirWordForFeatures),
						saveTerminology: vi.fn(),
					},
				})}
			>
				<TerminologyProvider>
					<LevelDefaultsBlock
						connectionId={7}
						level={aLevel(1, {})}
						fields={fields}
						words={wordsOfLevel[1]}
						onSaved={onSaved}
					/>
				</TerminologyProvider>
			</ApiServiceContext.Provider>,
		);

		await press("Edit Size Estimate");
		await press("Save");

		await waitFor(() =>
			expect(screen.getByRole("dialog")).toHaveAccessibleDescription(
				/Their Epics' sizes change only once/,
			),
		);
	});

	it("changes an estimation part by part, keeping the parts not touched, and offers no update for it", async () => {
		renderTheBlockOf(
			aLevel(2, {
				estimation: {
					additionalFieldDefinitionId: 12,
					unit: "days",
					useNonNumericEstimation: true,
					estimationCategoryValues: ["S", "M"],
				},
			}),
		);

		await press("Edit Estimation");
		expect(
			screen.getByRole("combobox", { name: "Estimation Field" }),
		).toHaveTextContent("Points");
		await userEvent.type(screen.getByLabelText("Estimation Unit"), "!");
		await press("Save");

		expect(screen.getByRole("dialog")).toHaveAccessibleDescription(
			"The Portfolios that follow it show the new estimation the next time their pages load.",
		);
		await userEvent.click(screen.getAllByRole("button", { name: "Save" })[0]);
		await waitFor(() =>
			expect(whatWasSent()).toEqual({
				estimation: {
					additionalFieldDefinitionId: 12,
					unit: "days!",
					useNonNumericEstimation: true,
					estimationCategoryValues: ["S", "M"],
				},
			}),
		);
	});

	it("starts an estimation of only a field with no unit, numbers and no categories", async () => {
		renderTheBlockOf(
			aLevel(2, {
				estimation: { additionalFieldDefinitionId: 12 },
			} as Partial<ILevelDefaults>),
		);

		await press("Edit Estimation");
		await pick("Estimation Field", "Epic Link");
		await press("Save");
		await userEvent.click(screen.getAllByRole("button", { name: "Save" })[0]);

		await waitFor(() =>
			expect(whatWasSent()).toEqual({
				estimation: {
					additionalFieldDefinitionId: 11,
					unit: null,
					useNonNumericEstimation: false,
					estimationCategoryValues: [],
				},
			}),
		);
	});

	it("starts the parent sources from the tracker's own parent", async () => {
		renderTheBlockOf(aLevel(1, {}));

		await press("Edit Parent sources");
		await pick("Add a source", "Epic Link");
		await press("Save");
		await press("Save only");

		await waitFor(() =>
			expect(whatWasSent()).toEqual({
				parentSources: [
					{ kind: "TrackerParent" },
					{ kind: "AdditionalField", additionalFieldDefinitionId: 11 },
				],
			}),
		);
	});

	it.each([
		{ level: 1, says: "Work Items whose only parent is", loses: "Feature." },
		{ level: 2, says: "Features whose only parent is", loses: "parent." },
	])(
		"warns on level $level in that level's own words once the tracker's own parent is off the list",
		async ({ level, says, loses }) => {
			renderTheBlockOf(
				aLevel(level, {
					parentSources: [
						{ kind: "AdditionalField", additionalFieldDefinitionId: 11 },
					],
				}),
			);

			await press("Edit Parent sources");

			const warning = screen.getByText(/^Not in the list:/);
			expect(warning).toHaveTextContent(says);
			expect(warning.textContent?.endsWith(`get no ${loses}`)).toBe(true);
		},
	);

	it("edits one setting at a time, and Cancel puts the row back without a save", async () => {
		renderTheBlockOf(aLevel(2, {}));

		await press("Edit Dependency");
		expect(
			screen.getByRole("button", { name: "Edit Size Estimate" }),
		).toBeDisabled();
		await press("Cancel");

		expect(
			screen.getByRole("button", { name: "Edit Dependency" }),
		).toBeEnabled();
		expect(saveLevelDefaults).not.toHaveBeenCalled();
	});

	it("cancelling the question keeps the editor open and saves nothing", async () => {
		renderTheBlockOf(aLevel(2, {}));

		await press("Edit Dependency");
		await press("Save");
		await userEvent.click(screen.getAllByRole("button", { name: "Cancel" })[0]);

		await waitFor(() =>
			expect(screen.queryByRole("dialog")).not.toBeInTheDocument(),
		);
		expect(
			screen.getByRole("combobox", { name: "Dependency" }),
		).toBeInTheDocument();
		expect(saveLevelDefaults).not.toHaveBeenCalled();
	});

	it("closes the editor once saved and has the tab read the level again", async () => {
		renderTheBlockOf(aLevel(2, {}));

		await press("Edit Dependency");
		await pick("Dependency", "Epic Link");
		await press("Save");
		await press("Save only");

		expect(
			await screen.findByRole("button", { name: "Edit Dependency" }),
		).toBeEnabled();
		expect(onSaved).toHaveBeenCalledTimes(1);
		expect(
			reportUsage,
			"only a list of several parent sources is counted",
		).not.toHaveBeenCalled();
	});

	it("takes the last refusal away while the next save is on its way", async () => {
		saveLevelDefaults
			.mockRejectedValueOnce("offline")
			.mockReturnValueOnce(new Promise(() => {}));
		renderTheBlockOf(aLevel(2, {}));

		await press("Edit Dependency");
		await press("Save");
		await press("Save only");
		expect(await screen.findByText("offline")).toBeInTheDocument();
		await waitFor(() =>
			expect(screen.queryByRole("dialog")).not.toBeInTheDocument(),
		);
		await press("Save");
		await press("Save only");

		expect(await screen.findByRole("progressbar")).toBeInTheDocument();
		expect(screen.queryByText("offline")).not.toBeInTheDocument();
	});

	it("starts an estimation where none is set", async () => {
		renderTheBlockOf(aLevel(2, {}));

		await press("Edit Estimation");
		await pick("Estimation Field", "Points");
		await press("Save");
		await userEvent.click(screen.getAllByRole("button", { name: "Save" })[0]);

		await waitFor(() =>
			expect(whatWasSent()?.estimation?.additionalFieldDefinitionId).toBe(12),
		);
	});

	it.each([
		{ level: 1, reads: /^Read on each Work Item,/ },
		{ level: 2, reads: /^Read on each Feature,/ },
	])(
		"the tip of level $level's Parent sources speaks of the items that level reads",
		async ({ level, reads }) => {
			renderTheBlockOf(aLevel(level, {}));

			await press("About Parent sources");

			expect(await screen.findByText(reads)).toBeInTheDocument();
		},
	);

	it("says in its own words that the level changed meanwhile, and forgets it when the edit is cancelled and begun again", async () => {
		saveLevelDefaults.mockRejectedValue(new ApiError(409, "Conflict"));
		renderTheBlockOf(aLevel(2, {}));

		await press("Edit Dependency");
		await press("Save");
		await press("Save only");
		const theRefusal =
			"Someone changed this meanwhile. Reload to see the current value.";
		expect(await screen.findByText(theRefusal)).toBeInTheDocument();

		await press("Cancel");
		await press("Edit Dependency");
		expect(screen.queryByText(theRefusal)).not.toBeInTheDocument();
	});

	it("shows any other failure in the failure's own words", async () => {
		saveLevelDefaults.mockRejectedValue("offline");
		renderTheBlockOf(aLevel(2, {}));

		await press("Edit Dependency");
		await press("Save");
		await press("Save only");

		expect(await screen.findByText("offline")).toBeInTheDocument();
	});

	it("is a region named after the level's unit", () => {
		renderTheBlockOf(aLevel(2, {}));

		expect(
			screen.getByRole("region", { name: "Portfolio level defaults" }),
		).toBeInTheDocument();
	});

	it("saves with the version the edit started from, although the level was read again meanwhile", async () => {
		const level = aLevel(1, {});
		const { rerender } = renderTheBlockOf(level, "version-1");
		await press("Edit Parent sources");
		await pick("Add a source", "Epic Link");
		await press("Save");

		rerender(theBlockOf(level, "version-2"));
		await press("Save only");

		await waitFor(() => expect(saveLevelDefaults).toHaveBeenCalledTimes(1));
		expect(saveLevelDefaults.mock.calls[0][3]).toBe("version-1");
	});
});
