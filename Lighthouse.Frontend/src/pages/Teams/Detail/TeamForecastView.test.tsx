import {
	act,
	fireEvent,
	screen,
	waitFor,
	within,
} from "@testing-library/react";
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

		const manualForecast = screen.getByRole("region", {
			name: "Team Forecast",
		});

		expect(
			await within(manualForecast).findByLabelText("Use filtered Throughput"),
		).toBeChecked();
	});

	it("offers no filter to leave out when the unit's settings have none", async () => {
		await actAndSettle(() => {
			renderWithProviders(<TeamForecastView team={mockTeam} />);
		});

		expect(unitService.getUnitSettings).toHaveBeenCalled();
		expect(screen.queryByLabelText("Use filtered Throughput")).toBeNull();
	});

	it.each([
		{ filter: [{ fieldKey: "workitem.type" }], choice: "ON" },
		{ filter: [], choice: "AS_CONFIGURED" },
	])(
		"runs the reality check of this unit with the filter choice $choice",
		async ({ filter, choice }) => {
			theUnitsFilterHas(filter);
			await actAndSettle(() => {
				renderWithProviders(<TeamForecastView team={mockTeam} />);
			});

			await actAndSettle(() => {
				fireEvent.click(
					screen.getByRole("button", { name: "Run reality check" }),
				);
			});

			expect(asked("RealityCheck")).toEqual([
				{ level: 1, number: mockTeam.id, filter: choice },
			]);
		},
	);

	it("gives the new item forecast no types to choose for a unit that names none", async () => {
		await actAndSettle(() => {
			renderWithProviders(
				<TeamForecastView team={{ id: 1, name: "Test Team" } as Team} />,
			);
		});

		expect(screen.queryByRole("button", { name: /^Add / })).toBeNull();
	});

	describe("Forecast backtesting", () => {
		it("asks for the backtest of this unit once the reader has typed a window", async () => {
			vi.useFakeTimers();
			try {
				await actAndSettle(() => {
					renderWithProviders(<TeamForecastView team={mockTeam} />);
				});

				await actAndSettle(() => {
					fireEvent.change(screen.getByLabelText("Historical Window (Days)"), {
						target: { value: "20" },
					});
				});
				await act(async () => {
					await vi.advanceTimersByTimeAsync(300);
				});

				const backtests = askGraphQl.mock.calls.filter(([document]) =>
					String(document).includes("query Backtest("),
				);
				expect(backtests.map(([, variables]) => variables)).toEqual([
					expect.objectContaining({ level: 1, number: mockTeam.id }),
				]);
			} finally {
				vi.useRealTimers();
			}
		});
	});
});
