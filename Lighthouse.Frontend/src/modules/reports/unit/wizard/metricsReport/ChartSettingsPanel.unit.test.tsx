import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import ChartSettingsPanel from "./ChartSettingsPanel";

const { useItemFields } = vi.hoisted(() => ({ useItemFields: vi.fn() }));

vi.mock("../../../../flow-metrics", () => ({ useItemFields }));

describe("the list settings of a chart in the report of one unit", () => {
	it("ask for the additional fields of that unit", () => {
		useItemFields.mockReturnValue({
			fields: [],
			isPending: false,
			isFailed: true,
		});
		render(
			<ChartSettingsPanel
				sectionId="s1"
				draft={{
					daysBack: "30",
					name: null,
					sections: [
						{
							id: "s1",
							chart: "throughput",
							list: { columns: ["name"], orderBy: "name", descending: false },
						},
					],
				}}
				onChange={vi.fn()}
				context={{
					getTerm: (key: string) => key,
					unit: { level: 2, id: 7 },
					templates: {
						today: "2026-10-02",
						earliestStart: null,
						minimumLengthDays: 14,
						templates: [
							{
								templateKey: "metrics",
								metrics: [],
								charts: [
									{ key: "throughput", settings: [], columns: ["name"] },
								],
							},
						],
					},
				}}
				disabled={false}
			/>,
		);

		expect(
			screen.getByText("Could not load the additional fields."),
		).toBeVisible();
		expect(useItemFields).toHaveBeenCalledWith(
			{ level: 2, number: 7 },
			expect.anything(),
			true,
		);
	});
});
