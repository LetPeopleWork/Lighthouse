import { render, screen } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { flowMetricsComeFrom } from "../../../tests/flowMetricsFromService";
import {
	january,
	leafUnit,
	surroundings,
} from "../../../tests/flowMetricsHarness";
import type { ChartUnit } from "../charts/chartUnit";
import { ChartInAFrame } from "./ChartInAFrame";
import { PrintedChart } from "./PrintedChart";

let unit: ChartUnit;
vi.mock("../charts/useChartUnit", () => ({
	useChartUnit: () => ({ unit, status: "ready" }),
}));
vi.mock(
	"../../../services/Api/askGraphQl",
	() => import("../../../tests/flowMetricsFromService"),
);
vi.mock("../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({
		licenseStatus: { canUsePremiumFeatures: true },
	}),
}));

beforeEach(() => {
	unit = leafUnit;
	flowMetricsComeFrom({});
});

describe("A chart that cannot show what it is set to", () => {
	it.each([
		["shown with its list", false],
		["left out for its list", true],
	])("says so once and has nothing below, %s", (_how, isChartHidden) => {
		render(
			<ChartInAFrame
				chart="cycleScatter"
				unit={leafUnit}
				range={january}
				settings={{ namedCycleTime: 99 }}
				isChartHidden={isChartHidden}
				renderBelow={() => <table />}
			/>,
			{ wrapper: surroundings() },
		);

		expect(screen.getAllByText(/cannot be shown|no longer/)).toHaveLength(1);
		expect(screen.queryByRole("table")).toBeNull();
	});
});

describe("What stands below a chart", () => {
	const withAndWithoutAnSle: [string, number | undefined, boolean][] = [
		["is told that the unit has no SLE", undefined, true],
		["is told nothing of the kind where it has one", 12, false],
	];

	it.each(withAndWithoutAnSle)("%s", (_what, sleRangeInDays, hasNoSle) => {
		unit = { ...leafUnit, sleRangeInDays };
		const renderBelow = vi.fn(() => null);

		render(
			<ChartInAFrame
				chart="aging"
				unit={leafUnit}
				range={january}
				renderBelow={renderBelow}
			/>,
			{ wrapper: surroundings() },
		);

		expect(renderBelow).toHaveBeenLastCalledWith(
			expect.objectContaining({ hasNoSle }),
		);
	});

	it.each(withAndWithoutAnSle)(
		"%s, on paper too",
		(_what, sleRangeInDays, hasNoSle) => {
			unit = { ...leafUnit, sleRangeInDays };
			const renderPrinted = vi.fn(() => null);

			render(
				<PrintedChart
					chart="aging"
					unit={leafUnit}
					range={january}
					roomForTheList={null}
					tell={() => undefined}
					renderPrinted={renderPrinted}
				/>,
				{ wrapper: surroundings() },
			);

			expect(renderPrinted).toHaveBeenLastCalledWith(
				expect.objectContaining({
					behind: expect.objectContaining({ hasNoSle }),
				}),
			);
		},
	);
});
