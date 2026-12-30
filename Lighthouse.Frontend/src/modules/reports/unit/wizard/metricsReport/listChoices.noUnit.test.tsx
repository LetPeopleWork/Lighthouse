import { fireEvent, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import { renderWithQueryClient } from "../../../../../tests/renderWithQueryClient";
import ChartSettingsPanel from "./ChartSettingsPanel";

/** The settings of a list where no unit is known yet, as in the wizard for several units. */
describe("the list settings without a unit", () => {
	it("lets columns, order and count be chosen, and neither asks for nor offers an additional field", async () => {
		const onChange = vi.fn();
		renderWithQueryClient(
			<ChartSettingsPanel
				sectionId="s1"
				draft={{
					daysBack: "30",
					name: null,
					sections: [
						{
							id: "s1",
							chart: "work-item-aging",
							list: {
								columns: ["name", "state"],
								orderBy: "name",
								descending: false,
							},
						},
					],
				}}
				onChange={onChange}
				context={{
					getTerm: (key: string) => key,
					templates: {
						today: "2026-10-02",
						earliestStart: null,
						minimumLengthDays: 14,
						templates: [
							{
								templateKey: "metrics",
								metrics: [],
								charts: [
									{
										key: "work-item-aging",
										settings: [],
										columns: ["name", "state", "workItemAge"],
									},
								],
							},
						],
					},
				}}
				disabled={false}
			/>,
		);

		expect(screen.getByRole("combobox", { name: "Order by" })).toBeVisible();
		fireEvent.click(screen.getByRole("radio", { name: "First" }));
		expect(onChange.mock.lastCall?.[0].sections[0].list.first).toBe(10);
		await userEvent.click(screen.getByRole("combobox", { name: "Columns" }));

		expect(screen.getAllByRole("option")).toHaveLength(3);
		expect(screen.queryByText(/additional fields/i)).not.toBeInTheDocument();
	});
});
