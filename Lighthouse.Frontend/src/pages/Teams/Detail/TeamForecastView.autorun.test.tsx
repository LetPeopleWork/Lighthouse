import { act, screen } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import SnackbarErrorHandler from "../../../components/Common/SnackbarErrorHandler/SnackbarErrorHandler";
import type { Team } from "../../../models/Team/Team";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { createMockApiServiceContext } from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient as render } from "../../../tests/renderWithQueryClient";
import TeamForecastView from "./TeamForecastView";

vi.mock("../../../services/Api/askGraphQl", async (importOriginal) => ({
	...(await importOriginal<object>()),
	// No check here depends on an answer of the server, and no test may ask a real one.
	askGraphQl: () => new Promise(() => {}),
}));

vi.mock("../../../services/TerminologyContext", () => ({
	useTerminology: () => ({
		getTerm: (key: string) => key,
		isLoading: false,
		error: null,
		refetchTerminology: () => {},
	}),
}));

vi.mock("../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({
		canUseNewItemForecaster: true,
		newItemForecasterTooltip: "",
		isLoading: false,
		licenseStatus: {
			hasLicense: true,
			isValid: true,
			canUsePremiumFeatures: true,
		},
	}),
}));

vi.mock("../../../components/Common/InputGroup/InputGroup", () => ({
	default: ({ children }: { children: React.ReactNode }) => (
		<div data-testid="input-group">{children}</div>
	),
}));

vi.mock("../../../modules/forecasting/manual/ManualForecaster", () => ({
	default: () => <div data-testid="manual-forecaster" />,
}));

vi.mock("../../../modules/forecasting/new-items/NewItemForecaster", () => ({
	default: () => <div data-testid="new-item-forecaster" />,
}));

const backtestWindowSpy = vi.fn<(value: number | "") => void>();

vi.mock("./BacktestForecaster", () => ({
	default: (props: Record<string, unknown>) => {
		const onInputChange = props.onInputChange as
			| ((complete: boolean) => void)
			| undefined;
		backtestWindowSpy(props.historicalWindowDays as number | "");
		return (
			<div data-testid="backtest-forecaster">
				<button
					type="button"
					data-testid="adjust-backtest-window"
					onClick={() => onInputChange?.(true)}
				>
					Adjust historical window
				</button>
				<button
					type="button"
					data-testid="toggle-backtest-mode-incomplete"
					onClick={() => onInputChange?.(false)}
				>
					Switch mode mid-edit
				</button>
			</div>
		);
	},
}));

const DEBOUNCE_MS = 300;

const atlasTeam: Team = {
	id: 42,
	name: "Atlas",
	workItemTypes: ["User Story", "Bug"],
} as Team;

const forecastService = {
	runManualForecast: vi.fn(),
	runItemPrediction: vi.fn(),
	runBacktest: vi.fn().mockResolvedValue({}),
	runRealityCheck: vi.fn(),
};

const apiServiceContext = createMockApiServiceContext({
	forecastService,
});

const renderForecastView = () =>
	render(
		<SnackbarErrorHandler>
			<ApiServiceContext.Provider value={apiServiceContext}>
				<TeamForecastView team={atlasTeam} />
			</ApiServiceContext.Provider>
		</SnackbarErrorHandler>,
	);

describe("auto-run backtest", () => {
	beforeEach(() => {
		vi.useFakeTimers();
		vi.clearAllMocks();
		forecastService.runBacktest.mockResolvedValue({});
	});

	it("recomputes the backtest automatically after a valid input change", async () => {
		renderForecastView();
		await act(async () => {
			await vi.runAllTimersAsync();
		});
		forecastService.runBacktest.mockClear();

		act(() => {
			screen.getByTestId("adjust-backtest-window").click();
		});
		act(() => {
			vi.advanceTimersByTime(DEBOUNCE_MS);
		});

		expect(forecastService.runBacktest).toHaveBeenCalledTimes(1);
	});

	it("fires no run when the mode is switched while inputs are incomplete", async () => {
		renderForecastView();
		await act(async () => {
			await vi.runAllTimersAsync();
		});
		forecastService.runBacktest.mockClear();

		act(() => {
			screen.getByTestId("toggle-backtest-mode-incomplete").click();
		});
		act(() => {
			vi.advanceTimersByTime(DEBOUNCE_MS);
		});

		expect(forecastService.runBacktest).not.toHaveBeenCalled();
	});

	it("fires no backtest run on page load until an input changes", async () => {
		renderForecastView();

		await act(async () => {
			await vi.advanceTimersByTimeAsync(DEBOUNCE_MS * 2);
		});

		expect(forecastService.runBacktest).not.toHaveBeenCalled();
	});

	it("starts with no forecast until a rolling window is entered (no predefined window)", async () => {
		renderForecastView();
		await act(async () => {
			await vi.advanceTimersByTimeAsync(DEBOUNCE_MS * 2);
		});

		expect(backtestWindowSpy).toHaveBeenLastCalledWith("");
		expect(forecastService.runBacktest).not.toHaveBeenCalled();

		act(() => {
			screen.getByTestId("adjust-backtest-window").click();
		});
		act(() => {
			vi.advanceTimersByTime(DEBOUNCE_MS);
		});

		expect(forecastService.runBacktest).toHaveBeenCalledTimes(1);
	});
});
