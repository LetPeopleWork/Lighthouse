import { fireEvent, screen, waitFor } from "@testing-library/react";
import { MemoryRouter, Route, Routes } from "react-router";
import { describe, expect, it, vi } from "vitest";
import { Team } from "../../../models/Team/Team";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import {
	createMockApiServiceContext,
	createMockUnitService,
	createMockUpdateSubscriptionService,
} from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import LeafUnitDetail from "./LeafUnitDetail";

const forecasting = vi.hoisted(() => ({ askForForecasts: vi.fn() }));

vi.mock("../../../modules/forecasting", () => forecasting);
vi.mock("./LeafUnitFeaturesView", () => ({ default: () => null }));
vi.mock("./TeamForecastView", () => ({ default: () => null }));
vi.mock(
	"../../../components/Common/QuickSettings/ThroughputQuickSetting",
	() => ({
		default: ({ onSave }: { onSave: (...saved: unknown[]) => void }) => (
			<button type="button" onClick={() => onSave(false, 30)}>
				save throughput
			</button>
		),
	}),
);
vi.mock(
	"../../../components/Common/QuickSettings/SystemWipQuickSetting",
	() => ({
		default: ({ onSave }: { onSave: (wipLimit: number) => void }) => (
			<button type="button" onClick={() => onSave(4)}>
				save system wip
			</button>
		),
	}),
);
vi.mock(
	"../../../components/Common/QuickSettings/FeatureWipQuickSetting",
	() => ({
		default: ({ onSave }: { onSave: (featureWip: number) => void }) => (
			<button type="button" onClick={() => onSave(3)}>
				save feature wip
			</button>
		),
	}),
);

describe("Saving a quick setting of a leaf unit", () => {
	it("asks for new forecasts after the throughput and the Feature WIP, and not after the System WIP", async () => {
		const unitService = createMockUnitService();
		const leafUnit = new Team();
		leafUnit.id = 7;
		leafUnit.name = "Ocean Explorer";
		unitService.getUnit = vi.fn().mockResolvedValue(leafUnit);
		unitService.getUnitSettings = vi.fn().mockResolvedValue({ id: 7 });
		const updates = createMockUpdateSubscriptionService();
		updates.getUpdateStatus = vi.fn().mockResolvedValue(null);

		renderWithQueryClient(
			<ApiServiceContext.Provider
				value={createMockApiServiceContext({
					unitService,
					updateSubscriptionService: updates,
				})}
			>
				<MemoryRouter initialEntries={["/levels/1/units/7"]}>
					<Routes>
						<Route
							path="/levels/:level/units/:unit/:tab?"
							element={<LeafUnitDetail />}
						/>
					</Routes>
				</MemoryRouter>
			</ApiServiceContext.Provider>,
		);

		fireEvent.click(await screen.findByText("save system wip"));
		// The page reads the unit again as the last step of a save, so the save is over by then.
		await waitFor(() => expect(unitService.getUnit).toHaveBeenCalledTimes(2));
		expect(forecasting.askForForecasts).not.toHaveBeenCalled();

		fireEvent.click(screen.getByText("save throughput"));
		fireEvent.click(screen.getByText("save feature wip"));

		await waitFor(() =>
			expect(forecasting.askForForecasts.mock.calls).toEqual([
				[{ level: 1, number: 7 }],
				[{ level: 1, number: 7 }],
			]),
		);
	});
});
