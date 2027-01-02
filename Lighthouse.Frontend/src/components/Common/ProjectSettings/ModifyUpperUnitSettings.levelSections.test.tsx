import { fireEvent, screen } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import {
	LEVEL_ABOVE_THE_LEAF_UNITS,
	type UpperLevelOfList,
	type UpperUnitLevel,
} from "../../../models/Mapping/UnitLevel";
import type { IPortfolioSettings } from "../../../models/Portfolio/PortfolioSettings";
import type { IWorkTrackingSystemConnection } from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import {
	createMockApiServiceContext,
	createMockUnitService,
} from "../../../tests/MockApiServiceProvider";
import { pastTheAutosaveDelay } from "../../../tests/pastTheAutosaveDelay";
import { renderWithQueryClient as render } from "../../../tests/renderWithQueryClient";
import { createMockProjectSettings } from "../../../tests/TestDataProvider";
import ModifyUpperUnitSettings from "./ModifyUpperUnitSettings";

vi.mock("./UnitSizeNote", () => ({ default: () => null }));

vi.mock("../../DataRetrievalWizards", () => ({
	getWizardsForSystem: () => [],
}));

vi.mock("../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({
		canUpdatePortfolioData: true,
		licenseStatus: { canUsePremiumFeatures: true },
	}),
}));

const levelRightAboveTheTeams = LEVEL_ABOVE_THE_LEAF_UNITS;
const levelThree = 3 as UpperUnitLevel;
const levelFour = 4 as UpperUnitLevel;

const FOUR_SECTIONS = [
	/^Default .+ Size$/,
	"Ownership Settings",
	"Estimation",
	"Dependency Settings",
];

const connection = {
	id: 1,
	name: "System 1",
	options: [],
	workTrackingSystem: "Jira",
	authenticationMethodKey: "jira.cloud",
	additionalFieldDefinitions: [],
	writeBackMappingDefinitions: [],
	workTrackingSystemGetDataRetrievalDisplayName: () => "JQL Query",
} as IWorkTrackingSystemConnection;

describe("The settings page of an upper unit", () => {
	const saveSettings = vi.fn();

	const unitService = createMockUnitService();
	const apiContext = createMockApiServiceContext({ unitService });

	const openSettingsOf = async (
		level: UpperLevelOfList,
		stored: Partial<IPortfolioSettings> = {},
	) => {
		render(
			<ApiServiceContext.Provider value={apiContext}>
				<ModifyUpperUnitSettings
					level={level}
					title="Unit Settings"
					getWorkTrackingSystems={() => Promise.resolve([connection])}
					getProjectSettings={() =>
						Promise.resolve({ ...createMockProjectSettings(), ...stored })
					}
					getAllTeams={() => Promise.resolve([])}
					saveProjectSettings={saveSettings}
					validateProjectSettings={() => Promise.resolve(true)}
				/>
			</ApiServiceContext.Provider>,
		);
		await screen.findByText("Unit Settings");
	};

	const shownSections = () =>
		FOUR_SECTIONS.filter(
			(section) => screen.queryAllByText(section).length > 0,
		);

	const renameUnit = () =>
		fireEvent.change(screen.getByLabelText("Name"), {
			target: { value: "Renamed" },
		});

	beforeEach(() => {
		vi.useFakeTimers({ shouldAdvanceTime: true });
		saveSettings.mockReset();
		saveSettings.mockImplementation((settings) => Promise.resolve(settings));
		unitService.refreshUnit = vi.fn().mockResolvedValue(undefined);
	});

	afterEach(() => {
		vi.useRealTimers();
	});

	it("shows Default size, Ownership, Estimation and Dependencies on the level right above the Teams", async () => {
		await openSettingsOf(levelRightAboveTheTeams);

		expect(shownSections()).toEqual(FOUR_SECTIONS);
	});

	it.each([
		["level 3", levelThree],
		["level 4", levelFour],
	])(
		"shows none of those four sections on %s and keeps the rest of the page",
		async (_, level) => {
			await openSettingsOf(level);

			expect(shownSections()).toEqual([]);
			expect(screen.getByLabelText("Name")).toBeInTheDocument();
			expect(
				screen.getByRole("button", { name: "Add Cycle Time" }),
			).toBeInTheDocument();
			expect(
				screen.getByText("Flow Metrics Configuration"),
			).toBeInTheDocument();
		},
	);

	it("saves a level 3 unit whose stored size values would fail the Default size checks", async () => {
		await openSettingsOf(levelThree, {
			defaultAmountOfWorkItemsPerFeature: undefined,
			usePercentileToCalculateDefaultAmountOfWorkItems: true,
			defaultWorkItemPercentile: 0,
			percentileHistoryInDays: 0,
		});

		renameUnit();

		await pastTheAutosaveDelay();

		expect(saveSettings).toHaveBeenCalledWith(
			expect.objectContaining({
				name: "Renamed",
				defaultAmountOfWorkItemsPerFeature: undefined,
				usePercentileToCalculateDefaultAmountOfWorkItems: true,
				defaultWorkItemPercentile: 0,
				percentileHistoryInDays: 0,
			}),
		);
		expect(
			screen.queryByTestId("settings-blocking-warning"),
		).not.toBeInTheDocument();
	});

	it("still holds back the save of a level-2 unit whose size values fail the checks", async () => {
		await openSettingsOf(levelRightAboveTheTeams, {
			defaultAmountOfWorkItemsPerFeature: undefined,
		});

		renameUnit();

		expect(
			await screen.findByTestId("settings-blocking-warning"),
		).toBeInTheDocument();
		expect(saveSettings).not.toHaveBeenCalled();
	});
});
