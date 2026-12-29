import { fireEvent, screen, waitFor } from "@testing-library/react";
import { MemoryRouter, Route, Routes } from "react-router";
import { describe, expect, it, vi } from "vitest";
import { Portfolio } from "../../../models/Portfolio/Portfolio";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import {
	createMockApiServiceContext,
	createMockUnitService,
	createMockUpdateSubscriptionService,
} from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import UpperUnitDetail from "./UpperUnitDetail";

const forecasting = vi.hoisted(() => ({ askForForecasts: vi.fn() }));

vi.mock("../../../modules/forecasting", () => forecasting);
vi.mock("../../Units/Detail/UpperUnitFeatureList", () => ({
	default: () => null,
}));
vi.mock("./InvolvedTeamsList", () => ({ default: () => null }));
vi.mock(
	"../../../components/Common/QuickSettings/PortfolioFeatureWipQuickSetting",
	() => ({
		default: ({
			onSave,
		}: {
			onSave: (leafUnit: number, featureWip: number) => void;
		}) => (
			<button type="button" onClick={() => onSave(5, 3)}>
				save feature wip
			</button>
		),
	}),
);

describe("Saving the Feature WIP of a leaf unit from an upper unit", () => {
	it("asks for a new forecast of the upper unit, on its own level", async () => {
		const upperUnit = new Portfolio();
		upperUnit.id = 12;
		upperUnit.name = "Release Codename Daniel";
		const unitService = createMockUnitService();
		unitService.getUnit = vi.fn().mockResolvedValue(upperUnit);
		unitService.getUnitSettings = vi.fn().mockResolvedValue({ id: 12 });
		const updates = createMockUpdateSubscriptionService();
		updates.getUpdateStatus = vi.fn().mockResolvedValue(null);

		renderWithQueryClient(
			<ApiServiceContext.Provider
				value={createMockApiServiceContext({
					unitService,
					updateSubscriptionService: updates,
				})}
			>
				<MemoryRouter initialEntries={["/levels/3/units/12"]}>
					<Routes>
						<Route
							path="/levels/:level/units/:unit/:tab?"
							element={<UpperUnitDetail />}
						/>
					</Routes>
				</MemoryRouter>
			</ApiServiceContext.Provider>,
		);

		fireEvent.click(await screen.findByText("save feature wip"));

		await waitFor(() =>
			expect(forecasting.askForForecasts.mock.calls).toEqual([
				[{ level: 3, number: 12 }],
			]),
		);
	});
});
