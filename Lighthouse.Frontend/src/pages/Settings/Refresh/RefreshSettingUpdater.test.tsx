import { act, fireEvent, screen } from "@testing-library/react";
import { vi } from "vitest";
import type { ILevelDataFreshness } from "../../../models/AppSettings/DataFreshness";
import type { ILevel } from "../../../models/Levels/Level";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import type { ISettingsService } from "../../../services/Api/SettingsService";
import {
	createMockApiServiceContext,
	createMockSettingsService,
} from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import RefreshSettingUpdater from "./RefreshSettingUpdater";

const { getTerm } = vi.hoisted(() => {
	const configuredWords: Record<string, string> = {
		team: "Squad",
		teams: "Squads",
		portfolio: "Initiative",
		portfolios: "Initiatives",
	};
	return { getTerm: (key: string) => configuredWords[key] ?? key };
});

vi.mock("../../../services/TerminologyContext", () => ({
	useTerminology: () => ({ getTerm }),
}));

const namedLevels: ILevel[] = [
	["Squad", "Squads"],
	["Initiative", "Initiatives"],
].map(([unitSingular, unitPlural], index) => ({
	level: index + 1,
	ordinal: index + 1,
	unitSingular,
	unitPlural,
	itemSingular: "Work Item",
	itemPlural: "Work Items",
	unitCount: 1,
}));

const freshnessOfEachLevel: ILevelDataFreshness[] = [
	{ levelId: 1, maxAgeMinutes: 240 },
	{ levelId: 2, maxAgeMinutes: 150 },
];

const givenTheSettingsServiceAnswers = (
	answer: () => Promise<ILevelDataFreshness[]>,
): ISettingsService => {
	const settingsService = createMockSettingsService();
	vi.mocked(settingsService.getDataFreshness).mockImplementation(answer);
	vi.mocked(settingsService.updateDataFreshness).mockResolvedValue();
	return settingsService;
};

const givenTheSavedValues = () =>
	givenTheSettingsServiceAnswers(() => Promise.resolve(freshnessOfEachLevel));

const givenSavingFails = (settingsService: ISettingsService) => {
	vi.mocked(settingsService.updateDataFreshness).mockRejectedValue(
		new Error("the server is away"),
	);
};

const whenTheRefreshSettingsAreShown = (settingsService: ISettingsService) => {
	renderWithQueryClient(
		<ApiServiceContext.Provider
			value={createMockApiServiceContext({
				settingsService,
				levelService: { getLevels: vi.fn().mockResolvedValue(namedLevels) },
			})}
		>
			<RefreshSettingUpdater />
		</ApiServiceContext.Provider>,
	);
};

const typeInto = (field: HTMLElement, value: string) => {
	fireEvent.change(field, { target: { value } });
};

const leave = (field: HTMLElement) => {
	fireEvent.blur(field);
};

// The decided save goes out within 2 seconds of leaving the field, so
// waiting that long shows whether a request was sent or not.
const pastTheSaveWindow = () => act(() => vi.advanceTimersByTimeAsync(2000));

const comesBefore = (first: Node, second: Node) =>
	(first.compareDocumentPosition(second) & Node.DOCUMENT_POSITION_FOLLOWING) !==
	0;

describe("The refresh settings of the organisation", () => {
	beforeEach(() => {
		vi.useFakeTimers({ shouldAdvanceTime: true });
	});

	afterEach(() => {
		vi.useRealTimers();
		vi.restoreAllMocks();
	});

	it("shows one freshness value per level, named in the configured words, and none of the old refresh fields or their Update button", async () => {
		const settingsService = givenTheSavedValues();

		whenTheRefreshSettingsAreShown(settingsService);

		const teamsRow = await screen.findByText(/Squads:/);
		const portfoliosRow = screen.getByText(/Initiatives:/);
		const teamsValue = screen.getByDisplayValue("240");
		const portfoliosValue = screen.getByDisplayValue("150");
		expect(
			comesBefore(teamsRow, teamsValue) &&
				comesBefore(teamsValue, portfoliosRow) &&
				comesBefore(portfoliosRow, portfoliosValue),
		).toBe(true);
		expect(screen.getAllByText(/Refresh data that is older than/)).toHaveLength(
			2,
		);
		expect(
			screen.getByText(
				"Each is refreshed before its data gets older than this.",
			),
		).toBeInTheDocument();
		expect(
			screen.queryByText(/Interval|Refresh After|Start Delay/),
		).not.toBeInTheDocument();
		expect(
			screen.queryByRole("button", { name: /Update .* Settings/ }),
		).not.toBeInTheDocument();
	});

	it("refuses a value below 1 minute and does not save it when the admin leaves the field", async () => {
		const settingsService = givenTheSavedValues();
		whenTheRefreshSettingsAreShown(settingsService);
		const teamsValue = await screen.findByDisplayValue("240");

		typeInto(teamsValue, "0");
		leave(teamsValue);
		await pastTheSaveWindow();

		expect(screen.getByText("At least 1 minute")).toBeInTheDocument();
		expect(settingsService.updateDataFreshness).not.toHaveBeenCalled();
	});

	it("saves a valid value for its level once the admin has changed it", async () => {
		const settingsService = givenTheSavedValues();
		whenTheRefreshSettingsAreShown(settingsService);
		const teamsValue = await screen.findByDisplayValue("240");

		typeInto(teamsValue, "90");
		leave(teamsValue);
		await pastTheSaveWindow();

		expect(settingsService.updateDataFreshness).toHaveBeenCalledWith({
			levelId: 1,
			maxAgeMinutes: 90,
		});
		expect(settingsService.updateDataFreshness).not.toHaveBeenCalledWith(
			expect.objectContaining({ levelId: 2 }),
		);
	});

	it("sends nothing while the admin is still in the field", async () => {
		const settingsService = givenTheSavedValues();
		whenTheRefreshSettingsAreShown(settingsService);
		const teamsValue = await screen.findByDisplayValue("240");

		typeInto(teamsValue, "90");
		await pastTheSaveWindow();

		expect(screen.getByDisplayValue("90")).toBeInTheDocument();
		expect(settingsService.updateDataFreshness).not.toHaveBeenCalled();
	});

	it("sends nothing when the admin leaves the field with the value it already had", async () => {
		const settingsService = givenTheSavedValues();
		whenTheRefreshSettingsAreShown(settingsService);
		const teamsValue = await screen.findByDisplayValue("240");

		typeInto(teamsValue, "91");
		typeInto(teamsValue, "240");
		leave(teamsValue);
		await pastTheSaveWindow();

		expect(screen.getByDisplayValue("240")).toBeInTheDocument();
		expect(settingsService.updateDataFreshness).not.toHaveBeenCalled();
	});

	it("still saves a valid change on one level while another level holds a value below 1 minute", async () => {
		const settingsService = givenTheSavedValues();
		whenTheRefreshSettingsAreShown(settingsService);
		const teamsValue = await screen.findByDisplayValue("240");
		const portfoliosValue = screen.getByDisplayValue("150");

		typeInto(teamsValue, "0");
		leave(teamsValue);
		typeInto(portfoliosValue, "120");
		leave(portfoliosValue);
		await pastTheSaveWindow();

		expect(screen.getAllByText("At least 1 minute")).toHaveLength(1);
		expect(settingsService.updateDataFreshness).toHaveBeenCalledTimes(1);
		expect(settingsService.updateDataFreshness).toHaveBeenCalledWith({
			levelId: 2,
			maxAgeMinutes: 120,
		});
	});

	it("shows the last saved value again when saving fails", async () => {
		const settingsService = givenTheSavedValues();
		givenSavingFails(settingsService);
		whenTheRefreshSettingsAreShown(settingsService);
		const teamsValue = await screen.findByDisplayValue("240");

		typeInto(teamsValue, "90");
		leave(teamsValue);
		await pastTheSaveWindow();

		expect(settingsService.updateDataFreshness).toHaveBeenCalledWith({
			levelId: 1,
			maxAgeMinutes: 90,
		});
		expect(screen.getByDisplayValue("240")).toBeInTheDocument();
		expect(screen.queryByDisplayValue("90")).not.toBeInTheDocument();
		expect(screen.getByText(/Squads:/)).toBeInTheDocument();
		expect(
			screen.queryByTestId("loading-animation-error-message"),
		).not.toBeInTheDocument();
	});

	it("shows the spinner while the values are on their way", async () => {
		const settingsService = givenTheSettingsServiceAnswers(
			() => new Promise<ILevelDataFreshness[]>(() => {}),
		);

		whenTheRefreshSettingsAreShown(settingsService);

		expect(
			await screen.findByTestId("loading-animation-progress-indicator"),
		).toBeInTheDocument();
		expect(settingsService.getDataFreshness).toHaveBeenCalledTimes(1);
		expect(screen.queryByText(/Squads:/)).not.toBeInTheDocument();
	});

	it("shows the could-not-load look when the values cannot be loaded", async () => {
		const settingsService = givenTheSettingsServiceAnswers(() =>
			Promise.reject(new Error("the server is away")),
		);

		whenTheRefreshSettingsAreShown(settingsService);

		expect(
			await screen.findByTestId("loading-animation-error-message"),
		).toHaveTextContent("Error loading data. Please try again later.");
		expect(screen.queryByText(/Squads:/)).not.toBeInTheDocument();
	});
});
