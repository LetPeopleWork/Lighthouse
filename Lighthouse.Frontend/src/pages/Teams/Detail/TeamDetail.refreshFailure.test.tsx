import { screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { BrowserRouter } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import type { IUnitService } from "../../../services/Api/UnitService";
import {
	createMockApiServiceContext,
	createMockTeamService,
	createMockUnitService,
	createMockUpdateSubscriptionService,
} from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import LeafUnitDetail from "./LeafUnitDetail";

// Mock components
vi.mock("./LeafUnitFeaturesView", () => ({
	default: () => <div data-testid="team-features-view">Team Features View</div>,
}));

vi.mock("./TeamForecastView", () => ({
	default: () => <div data-testid="team-forecast-view">Team Forecast View</div>,
}));

vi.mock("./TeamMetricsView", () => ({
	default: () => <div data-testid="team-metrics-view">Team Metrics View</div>,
}));

// The stand-in loads connections the way the real form does and shows which one it selected, or that
// the load was refused.
vi.mock("../../../components/Common/Team/ModifyTeamSettings", async () => {
	const { useEffect, useState } = await import("react");
	return {
		default: ({
			getWorkTrackingSystems,
		}: {
			getWorkTrackingSystems: () => Promise<{ name: string }[]>;
		}) => {
			const [outcome, setOutcome] = useState("Settings Editor");
			useEffect(() => {
				Promise.resolve()
					.then(getWorkTrackingSystems)
					.then(
						(systems) => setOutcome(`Connection: ${systems[0]?.name}`),
						() => setOutcome("Connections refused"),
					);
			}, [getWorkTrackingSystems]);
			return <div data-testid="team-settings-editor">{outcome}</div>;
		},
	};
});

// Mock the useTerminology hook
vi.mock("../../../services/TerminologyContext", () => ({
	useTerminology: () => ({
		getTerm: (key: string) => {
			const terms: Record<string, string> = {
				[TERMINOLOGY_KEYS.TEAM]: "Team",
				[TERMINOLOGY_KEYS.FEATURES]: "Features",
				[TERMINOLOGY_KEYS.PORTFOLIO]: "Portfolio",
			};
			return terms[key] || key;
		},
		isLoading: false,
		error: null,
		refetchTerminology: () => {},
	}),
}));

// Mock license restrictions hook
vi.mock("../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({
		canUpdateTeamData: true,
		updateTeamDataTooltip: "",
		canUpdateTeamSettings: true,
		updateTeamSettingsTooltip: "",
	}),
}));

const mockTeam = {
	id: 1,
	name: "Test Team",
	involvedProjectIds: [],
	features: [{ id: 1, name: "Feature 1", key: "F-1" }], // Default to having features
	workItemTypes: [],
	lastUpdated: new Date().toISOString(),
	throughputStartDate: new Date("2024-01-01"),
	throughputEndDate: new Date("2024-01-31"),
	serviceLevelExpectationProbability: 85,
	serviceLevelExpectationRange: 10,
	systemWIPLimit: 0,
	featureWip: 1,
	useFixedDatesForThroughput: false,
};

// Mock react-router params
let mockParams: { unit: string; tab?: string } = { unit: "1", tab: "features" };
const mockNavigate = vi.fn();

vi.mock("react-router", async () => {
	const actual = await vi.importActual("react-router");
	return {
		...actual,
		useParams: () => mockParams,
		useNavigate: () => mockNavigate,
	};
});

const renderTeamDetailWith = (unitService: IUnitService) => {
	const mockTeamService = createMockTeamService();
	mockTeamService.getTeam = vi.fn().mockResolvedValue(mockTeam);
	const mockUpdateSubscriptionService = createMockUpdateSubscriptionService();
	mockUpdateSubscriptionService.getUpdateStatus = vi
		.fn()
		.mockResolvedValue(null);
	mockUpdateSubscriptionService.unsubscribeFromTeamUpdates = vi
		.fn()
		.mockResolvedValue(undefined);
	const unitServiceOverTheTeamMock = {
		...unitService,
		getUnit: (_level: number, unit: number) => mockTeamService.getTeam(unit),
	} as IUnitService;

	return renderWithQueryClient(
		<BrowserRouter>
			<ApiServiceContext.Provider
				value={createMockApiServiceContext({
					teamService: mockTeamService,
					updateSubscriptionService: mockUpdateSubscriptionService,
					unitService: unitServiceOverTheTeamMock,
				})}
			>
				<LeafUnitDetail />
			</ApiServiceContext.Provider>
		</BrowserRouter>,
	);
};

describe("TeamDetail asking for a data update", () => {
	beforeEach(() => {
		mockParams = { unit: "1", tab: "features" };
	});

	it("asks the leaf unit's own refresh address, and logs when that is refused", async () => {
		const logged = vi.spyOn(console, "error").mockImplementation(() => {});
		const unitService = createMockUnitService();
		unitService.refreshUnit = vi.fn().mockRejectedValue(new Error("refused"));
		renderTeamDetailWith(unitService);

		await userEvent.click(
			await screen.findByRole("button", { name: "Update Team Data" }),
		);

		await waitFor(() => {
			expect(logged).toHaveBeenCalledWith(
				"Error requesting a team data update:",
				expect.any(Error),
			);
		});
		expect(unitService.refreshUnit).toHaveBeenCalledWith(1, 1);
		logged.mockRestore();
	});
});
