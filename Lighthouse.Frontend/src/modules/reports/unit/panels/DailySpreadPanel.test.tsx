import { render } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { readingOf } from "../../../../tests/ReportsTestKit";
import type {
	IReportMetric,
	ReportMetricSide,
} from "../../models/thenAndNowReport";
import { SPREAD_LINES } from "./DailySpreadPanel";
import WipPanel from "./WipPanel";
import WorkItemAgePanel from "./WorkItemAgePanel";

/** The average, median, min and max of a window, in that order. */
const spread = (...values: number[]): ReportMetricSide => {
	const [average, median, min, max] = values.map((value) => ({
		value,
		sampleSize: 90,
		absentReason: null,
	}));
	return { average, median, min, max };
};

const SPREAD_ICONS = [
	"DragHandleIcon",
	"VerticalAlignCenterIcon",
	"VerticalAlignBottomIcon",
	"VerticalAlignTopIcon",
];

const aPanel = (Panel: typeof WipPanel, metric: IReportMetric) => {
	const { container } = render(
		<Panel
			title="A panel"
			metric={metric}
			lines={SPREAD_LINES}
			chosen={[]}
			workItem="Work Item"
			workItems="Work Items"
			directionOfGood="lower"
		/>,
	);
	const segment = (name: "then" | "now" | "change") =>
		container.querySelector<HTMLElement>(
			`[data-segment="${name}"]`,
		) as HTMLElement;
	return {
		thenSide: segment("then"),
		nowSide: segment("now"),
		change: segment("change"),
	};
};

const iconsIn = (segment: HTMLElement) =>
	Array.from(segment.querySelectorAll<SVGElement>("svg[data-testid]")).map(
		(icon) => icon.dataset.testid,
	);

const verdictsIn = (segment: HTMLElement) =>
	Array.from(segment.querySelectorAll<HTMLElement>("[data-change]")).map(
		(line) => line.dataset.change,
	);

describe("the WIP and Total Work Item Age panels", () => {
	it.each<[string, typeof WipPanel, IReportMetric, string[], string]>([
		[
			// The average 8.62 shows as 9 and 7.38 as 7, and the change is worked out from what is shown.
			"WIP, lower reading as better",
			WipPanel,
			{ atThen: spread(8.62, 9, 6, 12), atNow: spread(7.38, 7, 5, 9) },
			[
				"Then Average 9 Median 9 Min 6 Max 12",
				"Now Average 7 Median 7 Min 5 Max 9",
				"Change Average: 2 (−22 %) Median: 2 (−22 %) Min: 1 (−17 %) Max: 3 (−25 %)",
			],
			"better",
		],
		[
			"Total Work Item Age in days, growing reading as worse",
			WorkItemAgePanel,
			{
				atThen: spread(610, 600, 420, 760),
				atNow: spread(880, 870, 640, 990),
			},
			[
				"Then Average 610 days Median 600 days Min 420 days Max 760 days",
				"Now Average 880 days Median 870 days Min 640 days Max 990 days",
				"Change Average: 270 days (+44 %) Median: 270 days (+45 %) Min: 220 days (+52 %) Max: 230 days (+30 %)",
			],
			"worse",
		],
	])("shows %s", (_, Panel, metric, readings, verdict) => {
		const { thenSide, nowSide, change } = aPanel(Panel, metric);

		expect([thenSide, nowSide, change].map(readingOf)).toEqual(readings);
		expect(verdictsIn(change)).toEqual(Array(4).fill(verdict));
		expect(iconsIn(thenSide)).toEqual(SPREAD_ICONS);
		expect(iconsIn(nowSide)).toEqual(SPREAD_ICONS);
	});

	// A day with nothing in progress is a real 0; only the percentage from a Then of 0 is missing.
	it.each<[string, typeof WipPanel, string]>([
		["WIP", WipPanel, "Then Average 0 Median 0 Min 0 Max 0"],
		[
			"Total Work Item Age",
			WorkItemAgePanel,
			"Then Average 0 days Median 0 days Min 0 days Max 0 days",
		],
	])(
		"shows every %s line as a real 0 when Then had nothing in progress",
		(_, Panel, thenReading) => {
			const { thenSide, nowSide, change } = aPanel(Panel, {
				atThen: spread(0, 0, 0, 0),
				atNow: spread(7, 7, 5, 9),
			});

			expect(readingOf(thenSide)).toBe(thenReading);
			expect(readingOf(change).split("(Then was 0)")).toHaveLength(5);
			expect([thenSide, nowSide, change].map(readingOf).join()).not.toMatch(
				/%|—|in progress/,
			);
		},
	);
});
