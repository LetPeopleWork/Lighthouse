import { screen, waitFor } from "@testing-library/react";
import { MemoryRouter, Route, Routes } from "react-router";
import { describe, expect, it, vi } from "vitest";
import { Portfolio } from "../../../models/Portfolio/Portfolio";
import type { IPortfolioSettings } from "../../../models/Portfolio/PortfolioSettings";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import {
	createMockApiServiceContext,
	createMockLicensingService,
	createMockOptionalFeatureService,
	createMockPortfolioService,
	createMockTeamService,
	createMockUpdateSubscriptionService,
} from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient as render } from "../../../tests/renderWithQueryClient";
import UpperUnitDetail from "./UpperUnitDetail";

let validate: ((settings: IPortfolioSettings) => Promise<boolean>) | undefined;

vi.mock(
	"../../../components/Common/ProjectSettings/ModifyUpperUnitSettings",
	() => ({
		default: (props: {
			title: string;
			validateProjectSettings: (
				settings: IPortfolioSettings,
			) => Promise<boolean>;
		}) => {
			validate = props.validateProjectSettings;
			return (
				<div data-testid="settings-editor">
					<h2>{props.title}</h2>
				</div>
			);
		},
	}),
);

describe("the settings tab of an upper unit", () => {
	it("validates the settings on the level of the unit's address", async () => {
		const portfolioService = createMockPortfolioService();
		const unit = new Portfolio();
		unit.id = 9;
		unit.name = "Strategy";
		portfolioService.getPortfolio = vi.fn().mockResolvedValue(unit);
		portfolioService.getPortfolioSettings = vi
			.fn()
			.mockResolvedValue({ id: 9, name: "Strategy", workItemTypes: [] });
		const services = createMockApiServiceContext({
			portfolioService,
			teamService: createMockTeamService(),
			licensingService: createMockLicensingService(),
			optionalFeatureService: createMockOptionalFeatureService(),
			updateSubscriptionService: createMockUpdateSubscriptionService(),
		});
		services.unitService.validateUnit = vi.fn().mockResolvedValue(true);
		const settings = { id: 9, name: "Strategy" } as IPortfolioSettings;

		render(
			<ApiServiceContext.Provider value={services}>
				<MemoryRouter initialEntries={["/levels/3/units/9/settings"]}>
					<Routes>
						<Route
							path="/levels/:level/units/:unit/:tab"
							element={<UpperUnitDetail />}
						/>
					</Routes>
				</MemoryRouter>
			</ApiServiceContext.Provider>,
		);
		await waitFor(() => {
			expect(screen.getByTestId("settings-editor")).toBeInTheDocument();
		});

		// No level is read, so level 3 has no word to put in the title.
		expect(screen.getByRole("heading", { name: "Edit" })).toBeInTheDocument();
		await expect(validate?.(settings)).resolves.toBe(true);
		expect(services.unitService.validateUnit).toHaveBeenCalledWith(3, settings);
	});
});
