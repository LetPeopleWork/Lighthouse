import { waitFor } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { ApiServiceContext } from "../../../../services/Api/ApiServiceContext";
import { createMockApiServiceContext } from "../../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../../tests/renderWithQueryClient";
import { metricsReportSections } from "../wizard/metricsReport/metricsReportSections";
import { useShownSections } from "./useShownSections";

const unit = { id: 7, number: 7, level: 1 };
const sections = [
	{ id: "s1", chart: "cycle-time-scatterplot", title: "Ours", settings: {} },
	{
		id: "s2",
		chart: "cycle-time-scatterplot",
		settings: { namedCycleTime: 4 },
	},
];

const services = () => {
	const all = createMockApiServiceContext({});
	return {
		...all,
		licensingService: {
			...all.licensingService,
			getLicenseStatus: vi
				.fn()
				.mockResolvedValue({ canUsePremiumFeatures: true }),
		},
		unitService: {
			...all.unitService,
			getUnit: vi.fn().mockResolvedValue({ id: 7, systemWIPLimit: 0 }),
			getUnitSettings: vi.fn().mockResolvedValue({
				cycleTimeDefinitions: [
					{ id: 3, name: "Review Time" },
					{ id: 4, name: "Lead Time" },
				],
			}),
		},
	};
};

const rendered = <T,>(hook: () => T) => {
	const result = {} as { current: T };
	const Probe = () => {
		result.current = hook();
		return null;
	};
	renderWithQueryClient(
		<ApiServiceContext.Provider value={services()}>
			<Probe />
		</ApiServiceContext.Provider>,
	);
	return { result };
};

describe("A copy that shows a Cycle Time of the unit's own", () => {
	it("is named by it on the report page, beside the title of the other", async () => {
		const { result } = rendered(() => useShownSections(unit, sections));

		await waitFor(() =>
			expect(result.current(sections[1]).headingOf("Scatterplot")).toBe(
				"Scatterplot (Lead Time)",
			),
		);
		expect(result.current(sections[0]).headingOf("Scatterplot")).toBe("Ours");
	});

	it("is named by it in the wizard, where the title of a row stays beside the chart's name", async () => {
		const { result } = rendered(() =>
			metricsReportSections.useUnitContext?.(unit),
		);
		await waitFor(() =>
			expect(result.current?.namedCycleTimeName?.(4)).toBe("Lead Time"),
		);

		const rows = metricsReportSections.inReport(
			{ daysBack: "30", name: "", sections },
			{ getTerm: (key: string) => key, unit, ...result.current } as never,
		);

		expect(rows.map(({ title }) => title)).toEqual(["Ours", undefined]);
		expect(rows[1].name).toMatch(/\(Lead Time\)$/);
	});
});
