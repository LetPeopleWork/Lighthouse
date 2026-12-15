import { render, screen } from "@testing-library/react";
import { MemoryRouter, Route, Routes } from "react-router";
import { describe, expect, it, vi } from "vitest";
import { ApiServiceContext } from "../../services/Api/ApiServiceContext";
import { createMockApiServiceContext } from "../../tests/MockApiServiceProvider";
import UpperUnitDetail from "./Detail/UpperUnitDetail";
import EditUpperUnit from "./Edit/EditUpperUnit";

const anAddressWithoutALevel = (page: "detail" | "edit") => {
	const services = createMockApiServiceContext({});
	services.unitService.getUnit = vi.fn(() => new Promise<never>(() => {}));
	services.unitService.getUnitSettings = vi.fn(
		() => new Promise<never>(() => {}),
	);
	render(
		<ApiServiceContext.Provider value={services}>
			<MemoryRouter initialEntries={["/units/7"]}>
				<Routes>
					<Route
						path="/units/:unit"
						element={
							page === "detail" ? <UpperUnitDetail /> : <EditUpperUnit />
						}
					/>
				</Routes>
			</MemoryRouter>
		</ApiServiceContext.Provider>,
	);
	return services.unitService;
};

describe("An upper unit's page at an address that names no level", () => {
	it.each(["detail", "edit"] as const)(
		"the %s page shows the unit as not there and reads no unit",
		(page) => {
			const unitService = anAddressWithoutALevel(page);

			expect(screen.getByTestId("portfolio-no-access-alert")).toBeVisible();
			expect(unitService.getUnit).not.toHaveBeenCalled();
			expect(unitService.getUnitSettings).not.toHaveBeenCalled();
		},
	);
});
