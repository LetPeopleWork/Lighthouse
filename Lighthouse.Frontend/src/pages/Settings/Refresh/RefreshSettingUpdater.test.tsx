import { act, fireEvent, render, screen } from "@testing-library/react";
import { vi } from "vitest";
import type { ILevelDataFreshness } from "../../../models/AppSettings/DataFreshness";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import type { ISettingsService } from "../../../services/Api/SettingsService";
import {
	createMockApiServiceContext,
	createMockSettingsService,
} from "../../../tests/MockApiServiceProvider";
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

const freshnessOfEachLevel: ILevelDataFreshness[] = [
	{ levelId: "Team", maxAgeMinutes: 240 },
	{ levelId: "Portfolio", maxAgeMinutes: 150 },
];

const givenTheSettingsServiceAnswers = (
	answer: Promise<ILevelDataFreshness[]>,
): ISettingsService => {
	const settingsService = createMockSettingsService();
	vi.mocked(settingsService.getDataFreshness).mockReturnValue(answer);
	vi.mocked(settingsService.updateDataFreshness).mockResolvedValue();
	return settingsService;
};

const whenTheRefreshSettingsAreShown = (settingsService: ISettingsService) => {
	render(
		<ApiServiceContext.Provider
			value={createMockApiServiceContext({ settingsService })}
		>
			<RefreshSettingUpdater />
		</ApiServiceContext.Provider>,
	);
};

const comesBefore = (first: Node, second: Node) =>
	(first.compareDocumentPosition(second) & Node.DOCUMENT_POSITION_FOLLOWING) !==
	0;

describe("The refresh settings of the organisation", () => {
	afterEach(() => {
		vi.useRealTimers();
		vi.restoreAllMocks();
	});

	it("shows one freshness value per level, named in the configured words, and none of the old refresh fields", async () => {
		const settingsService = givenTheSettingsServiceAnswers(
			Promise.resolve(freshnessOfEachLevel),
		);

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
	});

	it("refuses a value below 1 minute and does not save it", async () => {
		const settingsService = givenTheSettingsServiceAnswers(
			Promise.resolve(freshnessOfEachLevel),
		);
		whenTheRefreshSettingsAreShown(settingsService);
		const teamsValue = await screen.findByDisplayValue("240");

		fireEvent.change(teamsValue, { target: { value: "0" } });

		expect(screen.getByText("At least 1 minute")).toBeInTheDocument();
		expect(settingsService.updateDataFreshness).not.toHaveBeenCalled();
	});

	it("saves a valid value for its level once the admin has changed it", async () => {
		vi.useFakeTimers({ shouldAdvanceTime: true });
		const settingsService = givenTheSettingsServiceAnswers(
			Promise.resolve(freshnessOfEachLevel),
		);
		whenTheRefreshSettingsAreShown(settingsService);
		const teamsValue = await screen.findByDisplayValue("240");

		fireEvent.change(teamsValue, { target: { value: "90" } });
		fireEvent.blur(teamsValue);
		await act(() => vi.advanceTimersByTimeAsync(2000));

		expect(settingsService.updateDataFreshness).toHaveBeenCalledWith({
			levelId: "Team",
			maxAgeMinutes: 90,
		});
		expect(settingsService.updateDataFreshness).not.toHaveBeenCalledWith(
			expect.objectContaining({ levelId: "Portfolio" }),
		);
		vi.useRealTimers();
	});

	it("shows the spinner while the values are on their way", async () => {
		const settingsService = givenTheSettingsServiceAnswers(
			new Promise<ILevelDataFreshness[]>(() => {}),
		);

		whenTheRefreshSettingsAreShown(settingsService);

		expect(
			await screen.findByTestId("loading-animation-progress-indicator"),
		).toBeInTheDocument();
		expect(settingsService.getDataFreshness).toHaveBeenCalledTimes(1);
		expect(screen.queryByText(/Squads:/)).not.toBeInTheDocument();
	});

	it("shows the could-not-load look when the values cannot be loaded", async () => {
		const settingsService = givenTheSettingsServiceAnswers(
			Promise.reject(new Error("the server is away")),
		);

		whenTheRefreshSettingsAreShown(settingsService);

		expect(
			await screen.findByTestId("loading-animation-error-message"),
		).toHaveTextContent("Error loading data. Please try again later.");
		expect(screen.queryByText(/Squads:/)).not.toBeInTheDocument();
	});
});
