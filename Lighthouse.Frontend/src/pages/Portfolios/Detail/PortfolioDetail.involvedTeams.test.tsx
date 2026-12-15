import { fireEvent, screen } from "@testing-library/react";
import { MemoryRouter, Route, Routes } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { Portfolio } from "../../../models/Portfolio/Portfolio";
import type { ITeamSettings } from "../../../models/Team/TeamSettings";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import {
	createMockApiServiceContext,
	createMockLicensingService,
	createMockOptionalFeatureService,
	createMockPortfolioService,
	createMockTeamService,
	createMockUnitService,
	createMockUpdateSubscriptionService,
} from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient as render } from "../../../tests/renderWithQueryClient";
import UpperUnitDetail from "./UpperUnitDetail";

vi.mock("../../../components/Common/LoadingAnimation/LoadingAnimation", () => ({
	default: ({
		children,
		hasError,
		isLoading,
	}: {
		children: React.ReactNode;
		hasError: boolean;
		isLoading: boolean;
	}) => (
		<>
			{isLoading && <div>Loading...</div>}
			{hasError && <div>Error loading data</div>}
			{!isLoading && !hasError && children}
		</>
	),
}));

vi.mock(
	"../../../components/Common/LocalDateTimeDisplay/LocalDateTimeDisplay",
	() => ({
		default: ({ utcDate }: { utcDate: Date }) => (
			<span>{utcDate.toString()}</span>
		),
	}),
);

vi.mock("../../Units/Detail/UpperUnitFeatureList", () => ({
	default: ({ upperUnit }: { upperUnit: Portfolio }) => (
		<div data-testid="portfolio-feature-list">
			{upperUnit.features.length} features
		</div>
	),
}));

vi.mock("./InvolvedTeamsList", () => ({
	default: ({ teams }: { teams: ITeamSettings[] }) => (
		<div data-testid="involved-teams-list">{teams.length} teams</div>
	),
}));

vi.mock("../../../components/Common/ActionButton/ActionButton", () => ({
	default: ({
		buttonText,
		onClickHandler,
		externalIsWaiting,
	}: {
		buttonText: string;
		onClickHandler: () => Promise<void>;
		externalIsWaiting: boolean;
	}) => (
		<button type="button" onClick={onClickHandler} disabled={externalIsWaiting}>
			{buttonText}
		</button>
	),
}));

// The stand-in loads connections the way the real form does and shows which one it selected, or that
// the load was refused.
vi.mock(
	"../../../components/Common/ProjectSettings/ModifyUpperUnitSettings",
	async () => {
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
				return <div data-testid="portfolio-settings-editor">{outcome}</div>;
			},
		};
	},
);

const navigate = vi.fn();
vi.mock("react-router", async () => ({
	...(await vi.importActual("react-router")),
	useNavigate: () => navigate,
}));

const involved = [5, 6];

const renderWithUnitService = () => {
	const portfolio = new Portfolio();
	portfolio.id = 2;
	portfolio.name = "Release Codename Daniel";
	portfolio.involvedTeams = involved.map(
		(id) => ({ id }) as Portfolio["involvedTeams"][number],
	);
	const unitService = createMockUnitService();
	unitService.getUnit = vi.fn().mockResolvedValue(portfolio);
	unitService.getUnitSettings = vi.fn().mockResolvedValue({ id: 2 });
	const updates = createMockUpdateSubscriptionService();
	updates.getUpdateStatus = vi.fn().mockResolvedValue(null);

	render(
		<ApiServiceContext.Provider
			value={createMockApiServiceContext({
				unitService,
				updateSubscriptionService: updates,
				portfolioService: createMockPortfolioService(),
				teamService: createMockTeamService(),
				licensingService: createMockLicensingService(),
				optionalFeatureService: createMockOptionalFeatureService(),
			})}
		>
			<MemoryRouter initialEntries={["/levels/2/units/2"]}>
				<Routes>
					<Route
						path="/levels/:level/units/:unit"
						element={<UpperUnitDetail />}
					/>
				</Routes>
			</MemoryRouter>
		</ApiServiceContext.Provider>,
	);
	return unitService;
};

describe("PortfolioDetail reading an upper unit", () => {
	beforeEach(() => navigate.mockClear());

	it("reads the settings of every involved leaf unit from the Teams level", async () => {
		const unitService = renderWithUnitService();
		await screen.findByText("Release Codename Daniel");

		expect(unitService.getUnitSettings).toHaveBeenCalledWith(2, 2);
		expect(unitService.getUnitSettings).toHaveBeenCalledWith(1, 5);
		expect(unitService.getUnitSettings).toHaveBeenCalledWith(1, 6);
	});

	it("moves to the address of the tab chosen, replacing the history entry", async () => {
		renderWithUnitService();
		await screen.findByText("Release Codename Daniel");

		fireEvent.click(screen.getAllByRole("tab")[1]);

		expect(navigate).toHaveBeenCalledWith(
			expect.stringMatching(/^\/levels\/2\/units\/2\/\w+/),
			{ replace: true },
		);
	});
});
