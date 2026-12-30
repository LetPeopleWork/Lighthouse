import { screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { renderWithQueryClient } from "../../../../../tests/renderWithQueryClient";
import ChartSettingsPanel from "./ChartSettingsPanel";

const drawWith = (settings: string[]) =>
	renderWithQueryClient(
		<ChartSettingsPanel
			sectionId="s1"
			draft={{
				daysBack: "30",
				name: null,
				sections: [{ id: "s1", chart: "some-chart" }],
			}}
			onChange={vi.fn()}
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
							charts: [{ key: "some-chart", settings }],
						},
					],
				},
			}}
			disabled={false}
		/>,
	);

/** As in the wizard for several units, where the units are picked last. */
describe("the settings of a chart without a unit", () => {
	it.each(["namedCycleTime", "sizeAgainst", "filtered"])(
		"offer the title alone where %s would need to know the unit",
		(setting) => {
			drawWith([setting]);

			expect(screen.getByRole("textbox", { name: "Title" })).toBeVisible();
			for (const role of ["combobox", "checkbox", "progressbar", "button"]) {
				expect(screen.queryByRole(role)).not.toBeInTheDocument();
			}
		},
	);

	it("still offer what is the same for every unit", () => {
		drawWith(["sleLine", "filtered"]);

		expect(screen.getAllByRole("checkbox")).toHaveLength(1);
	});
});
