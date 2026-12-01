import { screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { createMockApiServiceContext } from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import LevelsBox from "./LevelsBox";

/**
 * Once the levels have come, the box says it is ready, which is what an end-to-end page object waits for before it
 * reads the levels, and it is no longer dimmed under a spinner.
 */
describe("LevelsBox once the levels have come", () => {
	it("marks itself ready, undimmed and without a spinner", async () => {
		renderWithQueryClient(
			<ApiServiceContext.Provider value={createMockApiServiceContext({})}>
				<LevelsBox />
			</ApiServiceContext.Provider>,
		);

		await screen.findByText("Your organization has two levels.");

		expect(document.querySelector("[data-widget-status]")).toHaveAttribute(
			"data-widget-status",
			"ready",
		);
		expect(screen.queryByRole("progressbar")).toBeNull();
		expect(screen.getByTestId("widget-shell-body-levels")).not.toHaveStyle({
			opacity: "0.4",
		});
	});
});
