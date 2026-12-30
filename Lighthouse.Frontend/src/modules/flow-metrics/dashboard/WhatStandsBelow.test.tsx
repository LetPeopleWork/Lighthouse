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
	it.each([
		["is told that the unit has no SLE", undefined, true],
		["is told nothing of the kind where it has one", 12, false],
	])("%s", (_what, sleRangeInDays, hasNoSle) => {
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
});
