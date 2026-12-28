import { waitFor } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import SnackbarErrorHandler from "../../../components/Common/SnackbarErrorHandler/SnackbarErrorHandler";
import type { Team } from "../../../models/Team/Team";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import {
	createMockApiServiceContext,
	createMockTeamMetricsService,
	createMockUnitService,
} from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient as render } from "../../../tests/renderWithQueryClient";
import TeamForecastView from "./TeamForecastView";

vi.mock("../../../services/Api/askGraphQl", async (importOriginal) => ({
	...(await importOriginal<object>()),
	askGraphQl: (await import("../../../tests/flowMetricsFromService"))
		.askGraphQl,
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

const viewOf = (team: Team, unitService = createMockUnitService()) => {
	unitService.getUnitSettings = vi.fn().mockResolvedValue({});
	const teamMetricsService = createMockTeamMetricsService();
	teamMetricsService.getForecastInputCandidates = vi
		.fn()
		.mockResolvedValue({ currentWipCount: 0, backlogCount: 0, features: [] });
	const context = createMockApiServiceContext({
		unitService,
		teamMetricsService,
		forecastService: {
			runManualForecast: vi.fn(),
			runItemPrediction: vi.fn(),
			runBacktest: vi.fn(),
			runRealityCheck: vi.fn(),
		},
	});
	return {
		unitService,
		element: (
			<SnackbarErrorHandler>
				<ApiServiceContext.Provider value={context}>
					<TeamForecastView team={team} />
				</ApiServiceContext.Provider>
			</SnackbarErrorHandler>
		),
	};
};

describe("TeamForecastView reads the leaf unit's settings", () => {
	it("asks the settings of the leaf unit it shows", async () => {
		const { unitService, element } = viewOf({
			id: 4,
			name: "A",
			workItemTypes: [],
		} as unknown as Team);
		render(element);

		await waitFor(() =>
			expect(unitService.getUnitSettings).toHaveBeenCalledWith(
				expect.anything(),
				4,
			),
		);
	});

	it("asks nothing for a leaf unit that has no id yet", async () => {
		const { unitService, element } = viewOf({
			name: "A",
			workItemTypes: [],
		} as unknown as Team);
		render(element);
		await new Promise((resolve) => setTimeout(resolve, 50));

		expect(unitService.getUnitSettings).not.toHaveBeenCalled();
	});

	it("asks again for the settings of the next leaf unit", async () => {
		const { unitService, element } = viewOf({
			id: 4,
			name: "A",
			workItemTypes: [],
		} as unknown as Team);
		const view = render(element);
		await waitFor(() => expect(unitService.getUnitSettings).toHaveBeenCalled());

		const next = viewOf(
			{ id: 9, name: "B", workItemTypes: [] } as unknown as Team,
			unitService,
		);
		view.rerender(next.element);

		await waitFor(() =>
			expect(unitService.getUnitSettings).toHaveBeenCalledWith(
				expect.anything(),
				9,
			),
		);
	});
});
