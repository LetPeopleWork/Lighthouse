import { render, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router";
import { describe, expect, it, vi } from "vitest";
import type { Team } from "../../../models/Team/Team";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { createMockApiServiceContext } from "../../../tests/MockApiServiceProvider";
import TeamFeaturesView from "./TeamFeaturesView";

// Mock the useTerminology hook
vi.mock("../../../services/TerminologyContext", () => ({
	useTerminology: () => ({
		getTerm: (key: string) => {
			const terms: Record<string, string> = {
				[TERMINOLOGY_KEYS.FEATURES]: "Features",
			};
			return terms[key] || key;
		},
		isLoading: false,
		error: null,
		refetchTerminology: () => {},
	}),
}));

// Mock LeafUnitFeatureList component
vi.mock("./LeafUnitFeatureList", () => ({
	default: ({ team }: { team: Team }) => (
		<div data-testid="team-feature-list">
			LeafUnitFeatureList for {team.name}
		</div>
	),
}));

describe("TeamFeaturesView component", () => {
	const mockTeam: Team = {
		id: 1,
		name: "Test Team",
		features: [],
		portfolios: [],
		tags: [],
		featureWip: 5,
		lastUpdated: new Date(),
		useFixedDatesForThroughput: false,
		throughputStartDate: new Date(),
		throughputEndDate: new Date(),
		workItemTypes: ["User Story", "Bug", "Task"],
		serviceLevelExpectationProbability: 85,
		serviceLevelExpectationRange: 14,
		systemWIPLimit: 3,
		remainingFeatures: 5,
		hasThroughputBlackoutOverlap: false,
		hasForecastFilter: false,
		refinementConfigured: false,
	} as Team;

	const mockApiServiceContext = createMockApiServiceContext({});

	const renderWithProviders = (component: React.ReactElement) => {
		return render(
			<MemoryRouter>
				<ApiServiceContext.Provider value={mockApiServiceContext}>
					{component}
				</ApiServiceContext.Provider>
			</MemoryRouter>,
		);
	};

	it("should render LeafUnitFeatureList component", () => {
		renderWithProviders(<TeamFeaturesView team={mockTeam} />);

		expect(screen.getByTestId("team-feature-list")).toBeInTheDocument();
		expect(
			screen.getByText("LeafUnitFeatureList for Test Team"),
		).toBeInTheDocument();
	});

	it("should pass team prop to LeafUnitFeatureList", () => {
		renderWithProviders(<TeamFeaturesView team={mockTeam} />);

		expect(screen.getByTestId("team-feature-list")).toBeInTheDocument();
	});
});
