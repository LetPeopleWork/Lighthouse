import { render, screen, waitFor } from "@testing-library/react";
import type { ComponentProps, ReactNode } from "react";
import { expect, it, vi } from "vitest";
import { flowMetricsComeFrom } from "../../../../tests/flowMetricsFromService";
import { leafUnit, surroundings } from "../../../../tests/flowMetricsHarness";
import PrintedMetricsReport from "./PrintedMetricsReport";

vi.mock("../../../flow-metrics/charts/useChartUnit", () => ({
	useChartUnit: () => ({ unit: leafUnit, status: "ready" }),
}));
vi.mock(
	"../../../../services/Api/askGraphQl",
	() => import("../../../../tests/flowMetricsFromService"),
);
vi.mock("../../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({
		licenseStatus: { canUsePremiumFeatures: true },
	}),
}));
vi.mock("./PrintedPages", () => ({
	default: ({ children }: { children: ReactNode }) => children,
}));

it("prints the sentence of a list whose chart cannot be shown, and no list", async () => {
	flowMetricsComeFrom({});
	const tellSection = vi.fn();
	const section = {
		id: "s1",
		chart: "cycle-time-scatterplot",
		showChart: false,
		list: { columns: ["name"], orderBy: "name", descending: false },
		settings: { namedCycleTime: 99 },
	};
	const report = {
		ownerLevel: 1,
		ownerId: 7,
		metrics: {
			daysBack: 45,
			from: "2026-08-19",
			to: "2026-10-02",
			sections: [section],
		},
	};

	render(
		<PrintedMetricsReport
			{...({ report, tellSection } as unknown as ComponentProps<
				typeof PrintedMetricsReport
			>)}
		/>,
		{ wrapper: surroundings() },
	);

	await waitFor(() =>
		expect(tellSection).toHaveBeenLastCalledWith("s1", "loaded"),
	);
	expect(screen.getAllByText(/cannot be shown|no longer/)).toHaveLength(1);
	expect(screen.queryByRole("progressbar")).toBeNull();
	expect(screen.queryByRole("table")).toBeNull();
});
