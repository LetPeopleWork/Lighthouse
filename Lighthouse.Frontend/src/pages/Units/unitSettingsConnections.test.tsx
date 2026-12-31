import { screen } from "@testing-library/react";
import { useEffect, useState } from "react";
import { MemoryRouter, Route, Routes } from "react-router";
import { expect, it, vi } from "vitest";
import { Portfolio } from "../../models/Portfolio/Portfolio";
import { Team } from "../../models/Team/Team";
import { ApiError } from "../../services/Api/ApiError";
import { ApiServiceContext } from "../../services/Api/ApiServiceContext";
import {
	createMockApiServiceContext,
	createMockPortfolioService,
	createMockTeamService,
	createMockUpdateSubscriptionService,
} from "../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../tests/renderWithQueryClient";
import UpperUnitDetail from "../Portfolios/Detail/UpperUnitDetail";
import LeafUnitDetail from "../Teams/Detail/LeafUnitDetail";

// Stands in for the settings form of either level: it asks for its connections as the form does and
// shows the one it was given, or why it was given none.
function OfferedConnection({
	read,
}: {
	read: () => Promise<{ name: string }[]>;
}) {
	const [shown, setShown] = useState("");
	useEffect(() => {
		read().then(
			(connections) => setShown(`Connection: ${connections[0]?.name}`),
			(error: Error) => setShown(error.message),
		);
	}, [read]);
	return <div>{shown}</div>;
}

vi.mock("../../components/Common/Team/ModifyTeamSettings", () => ({
	default: (props: {
		getWorkTrackingSystems: () => Promise<{ name: string }[]>;
	}) => <OfferedConnection read={props.getWorkTrackingSystems} />,
}));

vi.mock(
	"../../components/Common/ProjectSettings/ModifyUpperUnitSettings",
	() => ({
		default: (props: {
			getWorkTrackingSystems: () => Promise<{ name: string }[]>;
		}) => <OfferedConnection read={props.getWorkTrackingSystems} />,
	}),
);

const onlyForASystemAdmin = () =>
	Promise.reject(new ApiError(403, "Only a System Admin may read this."));

it.each([
	["a leaf unit", "/teams/9/settings", "/teams/:unit/:tab"],
	[
		"a unit above",
		"/levels/3/units/9/settings",
		"/levels/:level/units/:unit/:tab",
	],
])(
	"offers the admin of %s the connections to choose from",
	async (_, address, route) => {
		const teamService = createMockTeamService();
		const leafUnit = Object.assign(new Team(), { id: 9, name: "Checkout" });
		teamService.getTeam = vi.fn().mockResolvedValue(leafUnit);
		const portfolioService = createMockPortfolioService();
		const unitAbove = Object.assign(new Portfolio(), {
			id: 9,
			name: "Payments",
		});
		portfolioService.getPortfolio = vi.fn().mockResolvedValue(unitAbove);
		portfolioService.getPortfolioSettings = vi
			.fn()
			.mockResolvedValue({ id: 9, name: "Payments", workItemTypes: [] });
		const updateSubscriptionService = createMockUpdateSubscriptionService();
		updateSubscriptionService.getUpdateStatus = vi.fn().mockResolvedValue(null);
		const services = createMockApiServiceContext({
			teamService,
			portfolioService,
			updateSubscriptionService,
		});
		Object.assign(services, {
			connectionsApi: {
				getConnectionChoices: () =>
					Promise.resolve([{ id: 12, name: "Payments" }]),
				getConnections: onlyForASystemAdmin,
			},
			workTrackingSystemService: {
				getConnectionSummaries: onlyForASystemAdmin,
				getConfiguredWorkTrackingSystems: onlyForASystemAdmin,
			},
		});

		renderWithQueryClient(
			<ApiServiceContext.Provider value={services}>
				<MemoryRouter initialEntries={[address]}>
					<Routes>
						<Route
							path={route}
							element={
								route.startsWith("/teams") ? (
									<LeafUnitDetail />
								) : (
									<UpperUnitDetail />
								)
							}
						/>
					</Routes>
				</MemoryRouter>
			</ApiServiceContext.Provider>,
		);

		expect(await screen.findByText("Connection: Payments")).toBeInTheDocument();
	},
);
