import { act, fireEvent, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import SnackbarErrorHandler from "../../../components/Common/SnackbarErrorHandler/SnackbarErrorHandler";
import type { Team } from "../../../models/Team/Team";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { actAndSettle } from "../../../tests/actAndSettle";
import {
	createMockApiServiceContext,
	createMockUnitService,
} from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import TeamForecastView from "./TeamForecastView";

const askGraphQl = vi.hoisted(() =>
	vi.fn((_document: unknown, _variables: object) => new Promise(() => {})),
);

vi.mock("../../../services/Api/askGraphQl", () => ({ askGraphQl }));

vi.mock("../../../services/TerminologyContext", () => ({
	useTerminology: () => ({
		getTerm: (key: string) => {
			const terms: Record<string, string> = {
				[TERMINOLOGY_KEYS.TEAM]: "Team",
				[TERMINOLOGY_KEYS.WORK_ITEMS]: "Work Items",
				[TERMINOLOGY_KEYS.THROUGHPUT]: "Throughput",
			};
			return terms[key] || key;
		},
	}),
}));

vi.mock("../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({
		licenseStatus: { canUsePremiumFeatures: true },
	}),
}));

vi.mock("../../../components/Common/InputGroup/InputGroup", () => ({
	default: ({
		title,
		children,
	}: {
		title: string;
		children: React.ReactNode;
	}) => (
		<section aria-label={title}>
			<h2>{title}</h2>
			{children}
		</section>
	),
}));

vi.mock("../../../components/Common/ItemListManager/ItemListManager", () => ({
	default: ({
		suggestions,
		onAddItem,
	}: {
		suggestions: string[];
		onAddItem: (type: string) => void;
	}) =>
		suggestions.map((type) => (
			<button key={type} type="button" onClick={() => onAddItem(type)}>
				Add {type}
			</button>
		)),
}));

vi.mock("./BacktestForecaster", () => ({
	default: ({
		onInputChange,
		onClearBacktestResult,
	}: {
		onInputChange: (complete: boolean) => void;
		backtestResult: unknown;
		onClearBacktestResult?: () => void;
	}) => (
		<div data-testid="backtest-forecaster">
			<button
				type="button"
				onClick={() => onInputChange(true)}
				data-testid="backtest-valid-change"
			>
				Valid backtest input change
			</button>
			<button
				type="button"
				onClick={() => onInputChange(false)}
				data-testid="backtest-incomplete-change"
			>
				Incomplete backtest input change
			</button>
			<button
				type="button"
				onClick={() => onClearBacktestResult?.()}
				data-testid="clear-backtest-result"
			>
				Clear Backtest Result
			</button>
		</div>
	),
}));

describe("TeamForecastView component", () => {
	const mockTeam: Team = {
		id: 1,
		name: "Test Team",
		workItemTypes: ["User Story", "Bug", "Task"],
	} as Team;

	const mockForecastService = {
		runManualForecast: vi.fn(),
		runItemPrediction: vi.fn(),
		runBacktest: vi.fn(),
		runRealityCheck: vi.fn(),
	};
	const unitService = createMockUnitService();

	const mockApiServiceContext = createMockApiServiceContext({
		forecastService: mockForecastService,
		unitService,
	});

	const renderWithProviders = (component: React.ReactElement) =>
		renderWithQueryClient(
			<SnackbarErrorHandler>
				<ApiServiceContext.Provider value={mockApiServiceContext}>
					{component}
				</ApiServiceContext.Provider>
			</SnackbarErrorHandler>,
		);

	const theUnitsFilterHas = (conditions: object[]) => {
		unitService.getUnitSettings = vi.fn().mockResolvedValue({
			forecastFilterRuleSetJson: JSON.stringify({ conditions }),
		});
	};

	/** What was asked with the named query. */
	const asked = (query: string) =>
		askGraphQl.mock.calls
			.filter(([document]) => String(document).includes(`query ${query}(`))
			.map(([, variables]) => variables);

	beforeEach(() => {
		vi.clearAllMocks();
		theUnitsFilterHas([]);
	});

	it("asks both forecasts for the leaf unit it shows, each once its form is filled in", async () => {
		renderWithProviders(<TeamForecastView team={mockTeam} />);

		fireEvent.change(screen.getByLabelText("Number of Work Items"), {
			target: { value: "15" },
		});
		fireEvent.click(screen.getByRole("button", { name: "Add Bug" }));

		await waitFor(() => {
			expect(asked("ManualForecast")).toEqual([
				expect.objectContaining({ level: 1, number: 1, remainingItems: 15 }),
			]);
			expect(asked("NewItemForecast")).toEqual([
				expect.objectContaining({ level: 1, number: 1, itemTypes: ["Bug"] }),
			]);
		});
		expect(screen.getByText("Team Forecast")).toBeInTheDocument();
		expect(
			screen.getByText("New Work Items Creation Forecast"),
		).toBeInTheDocument();
	});

	it("offers to leave the forecast filter out when the unit's settings have one", async () => {
		theUnitsFilterHas([{ fieldKey: "workitem.type" }]);
		renderWithProviders(<TeamForecastView team={mockTeam} />);

		expect(
			await screen.findByLabelText("Use filtered Throughput"),
		).toBeChecked();
	});

	it("offers no filter to leave out when the unit's settings have none", async () => {
		await actAndSettle(() => {
			renderWithProviders(<TeamForecastView team={mockTeam} />);
		});

		expect(unitService.getUnitSettings).toHaveBeenCalled();
		expect(screen.queryByLabelText("Use filtered Throughput")).toBeNull();
	});

	describe("BacktestForecaster functionality", () => {
		it("should render the Forecast Backtesting section", () => {
			renderWithProviders(<TeamForecastView team={mockTeam} />);

			expect(screen.getByText("Forecast Backtesting")).toBeInTheDocument();
			expect(screen.getByTestId("backtest-forecaster")).toBeInTheDocument();
		});

		it("should auto-run the backtest service after a valid input change", async () => {
			const mockBacktestResult = {
				startDate: new Date(),
				endDate: new Date(),
				historicalStartDate: new Date(),
				historicalEndDate: new Date(),
				percentiles: [
					{ probability: 50, value: 10 },
					{ probability: 70, value: 12 },
					{ probability: 85, value: 15 },
					{ probability: 95, value: 18 },
				],
				actualThroughput: 12,
				interpretation: "Actual throughput within expected range",
			};
			mockForecastService.runBacktest.mockResolvedValueOnce(mockBacktestResult);

			vi.useFakeTimers();
			try {
				await actAndSettle(() => {
					renderWithProviders(<TeamForecastView team={mockTeam} />);
				});

				await actAndSettle(() => {
					fireEvent.click(screen.getByTestId("backtest-valid-change"));
				});
				await act(async () => {
					await vi.advanceTimersByTimeAsync(300);
				});

				expect(mockForecastService.runBacktest).toHaveBeenCalledWith(
					mockTeam.id,
					expect.any(Date),
					expect.any(Date),
					expect.any(Date),
					expect.any(Date),
					undefined,
				);
			} finally {
				vi.useRealTimers();
			}
		});

		it("should display error snackbar when the auto-run backtest service fails", async () => {
			const errorMessage = "Backtest service failed";
			mockForecastService.runBacktest.mockRejectedValueOnce(
				new Error(errorMessage),
			);

			vi.useFakeTimers();
			try {
				await actAndSettle(() => {
					renderWithProviders(<TeamForecastView team={mockTeam} />);
				});

				await actAndSettle(() => {
					fireEvent.click(screen.getByTestId("backtest-valid-change"));
				});
				await act(async () => {
					await vi.advanceTimersByTimeAsync(300);
				});

				expect(screen.getByText(errorMessage)).toBeInTheDocument();
			} finally {
				vi.useRealTimers();
			}
		});

		it("should display generic error message for non-Error objects in the auto-run backtest", async () => {
			mockForecastService.runBacktest.mockRejectedValueOnce(
				"String error message",
			);

			vi.useFakeTimers();
			try {
				await actAndSettle(() => {
					renderWithProviders(<TeamForecastView team={mockTeam} />);
				});

				await actAndSettle(() => {
					fireEvent.click(screen.getByTestId("backtest-valid-change"));
				});
				await act(async () => {
					await vi.advanceTimersByTimeAsync(300);
				});

				expect(
					screen.getByText("Failed to run backtest. Please try again."),
				).toBeInTheDocument();
			} finally {
				vi.useRealTimers();
			}
		});

		it("should not run the backtest while inputs are incomplete", async () => {
			vi.useFakeTimers();
			try {
				await actAndSettle(() => {
					renderWithProviders(<TeamForecastView team={mockTeam} />);
				});

				await actAndSettle(() => {
					fireEvent.click(screen.getByTestId("backtest-incomplete-change"));
				});
				act(() => {
					vi.advanceTimersByTime(300);
				});

				expect(mockForecastService.runBacktest).not.toHaveBeenCalled();
			} finally {
				vi.useRealTimers();
			}
		});

		it("should not run backtest when team is missing", async () => {
			const nullTeam = {} as Team;

			vi.useFakeTimers();
			try {
				await actAndSettle(() => {
					renderWithProviders(<TeamForecastView team={nullTeam} />);
				});

				await actAndSettle(() => {
					fireEvent.click(screen.getByTestId("backtest-valid-change"));
				});
				await act(async () => {
					await vi.advanceTimersByTimeAsync(300);
				});

				expect(mockForecastService.runBacktest).not.toHaveBeenCalled();
			} finally {
				vi.useRealTimers();
			}
		});

		it("should provide onClearBacktestResult callback to BacktestForecaster", () => {
			renderWithProviders(<TeamForecastView team={mockTeam} />);

			const clearButton = screen.getByTestId("clear-backtest-result");
			expect(clearButton).toBeInTheDocument();

			expect(() => fireEvent.click(clearButton)).not.toThrow();
		});
	});
});
