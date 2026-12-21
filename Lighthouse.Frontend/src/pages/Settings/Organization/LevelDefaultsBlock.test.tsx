import { screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { IMappedLevel } from "../../../models/Mapping/ConnectionMapping";
import type { IAdditionalFieldDefinition } from "../../../models/WorkTracking/AdditionalFieldDefinition";
import { ApiError } from "../../../services/Api/ApiError";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { UsageDataEventName } from "../../../services/Api/UsageDataEventName";
import { createMockApiServiceContext } from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import { LevelDefaultsBlock } from "./LevelDefaultsBlock";

const { reportUsage } = vi.hoisted(() => ({ reportUsage: vi.fn() }));
vi.mock("../../../services/UsageData/usageDataReporter", async (original) => ({
	...(await original()),
	useUsageDataReporter: () => reportUsage,
}));

const STALE =
	"Someone changed this meanwhile. Reload to see the current value.";

const aField = (id: number, displayName: string): IAdditionalFieldDefinition =>
	({
		id,
		displayName,
		reference: `customfield_${id}`,
	}) as IAdditionalFieldDefinition;

const fields = [
	aField(11, "Epic Link"),
	aField(14, "Owner"),
	aField(16, "Owning Team"),
];

/** The Portfolio level: it holds every setting, and its Feature Owner is the field Owner. */
const thePortfolioLevel: IMappedLevel = {
	level: 2,
	unitCount: 3,
	types: [],
	defaults: {
		parentSources: null,
		estimation: null,
		dependencyField: null,
		sizeEstimateField: null,
		featureOwnerField: 14,
	},
	defaultsVersion: "v-portfolios",
};

const saveLevelDefaults = vi.fn();

const renderTheBlock = () =>
	renderWithQueryClient(
		<ApiServiceContext.Provider
			value={createMockApiServiceContext({
				connectionMappingService: { saveLevelDefaults },
			})}
		>
			<LevelDefaultsBlock
				connectionId={7}
				level={thePortfolioLevel}
				version="v-portfolios"
				fields={fields}
				words={{ unitSingular: "Portfolio", unitPlural: "Portfolios" }}
			/>
		</ApiServiceContext.Provider>,
	);

/** The nearest element around the given one that is dimmed, as WidgetBody dims content under its small spinner. */
const dimmedAround = (element: HTMLElement): HTMLElement | null => {
	let current: HTMLElement | null = element;
	while (current !== null) {
		if (getComputedStyle(current).opacity === "0.4") {
			return current;
		}
		current = current.parentElement;
	}
	return null;
};

const editTheFeatureOwnerTo = async (field: string) => {
	await userEvent.click(
		screen.getByRole("button", { name: "Edit Feature Owner" }),
	);
	await userEvent.click(
		screen.getByRole("combobox", { name: "Feature Owner" }),
	);
	await userEvent.click(await screen.findByRole("option", { name: field }));
	await userEvent.click(screen.getByRole("button", { name: "Save" }));
};

describe("LevelDefaultsBlock", () => {
	beforeEach(() => {
		saveLevelDefaults.mockReset();
		reportUsage.mockReset();
	});

	it("shows the level defaults under their heading with an edit for each setting the level holds", () => {
		renderTheBlock();

		expect(
			screen.getByRole("heading", { name: "Level defaults" }),
		).toBeInTheDocument();
		for (const setting of [
			"Parent sources",
			"Estimation",
			"Size Estimate",
			"Feature Owner",
			"Dependency",
		]) {
			expect(
				screen.getByRole("button", { name: `Edit ${setting}` }),
			).toBeInTheDocument();
		}
		expect(screen.getByText("Owner")).toBeInTheDocument();
	});

	it("asks whether to update the following units now, and saves with updates when the admin says so", async () => {
		saveLevelDefaults.mockResolvedValue(undefined);
		renderTheBlock();

		await editTheFeatureOwnerTo("Owning Team");
		await userEvent.click(
			await screen.findByRole("button", { name: "Save and update" }),
		);

		await waitFor(() =>
			expect(saveLevelDefaults).toHaveBeenCalledWith(
				7,
				2,
				{ featureOwnerField: 16 },
				"v-portfolios",
				true,
			),
		);
	});

	it("saves without updates when the admin answers save only", async () => {
		saveLevelDefaults.mockResolvedValue(undefined);
		renderTheBlock();

		await editTheFeatureOwnerTo("Owning Team");
		await userEvent.click(
			await screen.findByRole("button", { name: "Save only" }),
		);

		await waitFor(() =>
			expect(saveLevelDefaults).toHaveBeenCalledWith(
				7,
				2,
				{ featureOwnerField: 16 },
				"v-portfolios",
				false,
			),
		);
	});

	it("dims the row it saves under a small spinner until the save is answered", async () => {
		saveLevelDefaults.mockReturnValue(new Promise(() => {}));
		renderTheBlock();

		await editTheFeatureOwnerTo("Owning Team");
		await userEvent.click(
			await screen.findByRole("button", { name: "Save only" }),
		);

		expect(await screen.findByRole("progressbar")).toBeInTheDocument();
		const savingValue = screen.getByRole("combobox", { name: "Feature Owner" });
		expect(savingValue).toBeVisible();
		expect(savingValue).toHaveTextContent("Owning Team");
		expect(dimmedAround(savingValue)).not.toBeNull();
	});

	it("says someone changed the level meanwhile and keeps what the admin chose when the save is refused as stale", async () => {
		saveLevelDefaults.mockRejectedValue(
			new ApiError(
				409,
				STALE,
				undefined,
				undefined,
				"mapping-changed-meanwhile",
			),
		);
		renderTheBlock();

		await editTheFeatureOwnerTo("Owning Team");
		await userEvent.click(
			await screen.findByRole("button", { name: "Save only" }),
		);

		expect(await screen.findByText(STALE)).toBeInTheDocument();
		expect(
			screen.getByRole("combobox", { name: "Feature Owner" }),
		).toHaveTextContent("Owning Team");
	});

	it("shows the refusal under the setting in the error colour when the save is refused as invalid", async () => {
		const refusal =
			"The Portfolios level has no Feature Owner. Nothing was saved.";
		saveLevelDefaults.mockRejectedValue(
			new ApiError(
				400,
				refusal,
				undefined,
				undefined,
				"level-default-not-offered",
			),
		);
		renderTheBlock();

		await editTheFeatureOwnerTo("Owning Team");
		await userEvent.click(
			await screen.findByRole("button", { name: "Save only" }),
		);

		expect(await screen.findByText(refusal)).toHaveClass("Mui-error");
	});

	it("counts a saved list of several parent sources in the usage data", async () => {
		saveLevelDefaults.mockResolvedValue(undefined);
		renderTheBlock();

		await userEvent.click(
			screen.getByRole("button", { name: "Edit Parent sources" }),
		);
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

		await waitFor(() =>
			expect(reportUsage).toHaveBeenCalledWith({
				name: UsageDataEventName.ParentSourcesSavedWithSeveralEntries,
			}),
		);
	});
});
