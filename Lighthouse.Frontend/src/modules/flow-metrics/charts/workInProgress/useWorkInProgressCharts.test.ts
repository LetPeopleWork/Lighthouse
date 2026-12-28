import { notifyManager } from "@tanstack/react-query";
import { renderHook } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { RunChartData } from "../../../../models/Metrics/RunChartData";
import type { IWorkItem } from "../../../../models/WorkItem";
import { actAndSettle } from "../../../../tests/actAndSettle";
import { flowMetricsComeFrom } from "../../../../tests/flowMetricsFromService";
import {
	january,
	leafUnit,
	surroundings,
} from "../../../../tests/flowMetricsHarness";
import { useAgingChart } from "../aging/useAgingChart";
import { useFlowDiagram } from "./useFlowDiagram";
import { useStaleTile } from "./useStaleTile";
import { useTotalAgeOverTimeChart } from "./useTotalAgeOverTimeChart";
import { useTotalAgeTile } from "./useTotalAgeTile";
import { useWipTile } from "./useWipTile";
import { useWorkInProgressChart } from "./useWorkInProgressChart";

vi.mock(
	"../../../../services/Api/askGraphQl",
	() => import("../../../../tests/flowMetricsFromService"),
);

const item = (id: number, closedDate: Date | null = null) =>
	({ id, name: `Item ${id}`, closedDate }) as IWorkItem;

// Item 1 is in progress on every day, items 2 and 3 on one day each.
const inProgress = new RunChartData(
	{
		0: [item(1), item(2)],
		1: [item(1)],
		2: [item(1)],
		3: [item(1), item(3)],
	},
	4,
	6,
);
const started = new RunChartData({ 0: [item(4), item(5, new Date())] }, 1, 2);
const closed = new RunChartData({ 0: [item(6, new Date())] }, 1, 1);

const itemsNow = [
	{ ...item(1), workItemAge: 3, isStale: true },
	{ ...item(2), workItemAge: 5, isStale: false },
];
const cycleTimes = [{ percentile: 85, value: 12 }];
const paces = [
	{ state: "Review", percentiles: [{ percentile: 50, value: 2 }] },
];
const ages = [{ percentile: 85, value: 4 }];
const lastDay = new Date(2026, 0, 10);

const idsListed = (items: readonly { id: number }[] | undefined) =>
	(items ?? []).map(({ id }) => id).sort((a, b) => a - b);

const open = async <T>(chart: () => T) => {
	const { result } = renderHook(chart, { wrapper: surroundings() });
	await actAndSettle(() => {});
	return result;
};

const usualAnswers = {
	getWorkInProgressOverTime: async () => inProgress,
	getArrivals: async () => started,
	getThroughput: async () => closed,
	getInProgressItems: async () => itemsNow,
	getTotalWorkItemAge: async () => 8,
	getWipOverviewInfo: async () => ({
		comparison: { direction: "up", metricLabel: "WIP" },
	}),
	getTotalWorkItemAgeInfo: async () => ({
		comparison: { direction: "down", metricLabel: "Total Age" },
	}),
	getCycleTimePercentiles: async () => cycleTimes,
	getAgeInStatePercentiles: async () => paces,
	getWorkItemAgePercentiles: async () => ages,
};

beforeEach(() => {
	// Tells the hook about an answer in the same tick, so that each step sees it.
	notifyManager.setScheduler(queueMicrotask);
	flowMetricsComeFrom(usualAnswers);
});

describe("The charts of work in progress over a range", () => {
	it.each([
		["work in progress", useWorkInProgressChart, "Stories In Progress"],
		[
			"total age",
			useTotalAgeOverTimeChart,
			"Stories Contributing to Total Age",
		],
	] as const)(
		"%s lists each item in progress during the range once, with ages read on the last day",
		async (_name, useChart, title) => {
			const result = await open(() => useChart(leafUnit, january));

			expect(result.current.viewData).toMatchObject({
				title,
				context: "inProgress",
				ownerKind: "team",
				ageOn: new Date(2026, 0, 10),
			});
			expect(idsListed(result.current.viewData?.items)).toEqual([1, 2, 3]);
		},
	);

	it("draws the flow diagram from where the range began, and lists what is still open and what finished", async () => {
		const result = await open(() => useFlowDiagram(leafUnit, january));

		expect(result.current.status).toBe("ready");
		expect(result.current.body).toMatchObject({
			props: { areas: [{ startOffset: 2 }, { title: "Done" }] },
		});
		expect(result.current.viewData).toMatchObject({
			context: "startedAndClosed",
		});
		expect(idsListed(result.current.viewData?.items)).toEqual([4, 6]);
	});
});

describe("The charts of what is in progress on the last day", () => {
	it.each([
		["the WIP tile", useWipTile, "inProgress"],
		["the total age tile", useTotalAgeTile, "inProgress"],
		["the aging chart", useAgingChart, "aging"],
	] as const)(
		"%s lists the items with their risk of missing the expectation",
		async (_name, useChart, context) => {
			flowMetricsComeFrom({
				...usualAnswers,
				getSleRisk: async () => [{ referenceId: "ZEN-1" }],
			});
			const result = await open(() =>
				useChart({ ...leafUnit, sleRangeInDays: 10 }, january),
			);

			expect(result.current.status).toBe("ready");
			expect(result.current.viewData?.context).toBe(context);
			expect(result.current.viewData?.sleRiskColumn).toBeDefined();
			expect(idsListed(result.current.viewData?.items)).toEqual([1, 2]);

			flowMetricsComeFrom(usualAnswers);
			const unanswered = await open(() =>
				useChart({ ...leafUnit, sleRangeInDays: 10 }, january),
			);
			expect(unanswered.current.viewData?.sleRiskColumn).toBeUndefined();
		},
	);

	it.each([
		["the WIP tile", useWipTile, { wipCount: 2, systemWipLimit: 4 }, "up"],
		["the total age tile", useTotalAgeTile, { totalAge: 8 }, "down"],
	] as const)(
		"%s shows its number and how it compares",
		async (_name, useChart, props, direction) => {
			const result = await open(() => useChart(leafUnit, january));

			expect(result.current.body).toMatchObject({ props });
			expect(result.current.trend?.direction).toBe(direction);
		},
	);

	it("counts and lists only the stale items, with time in a state up to the last day", async () => {
		const stale = await open(() => useStaleTile(leafUnit, january));
		const wip = await open(() => useWipTile(leafUnit, january));

		expect(stale.current.body).toMatchObject({ props: { staleCount: 1 } });
		expect(idsListed(stale.current.viewData?.items)).toEqual([1]);
		expect(stale.current.viewData?.timeInStateColumn?.now).toEqual(lastDay);
		expect(wip.current.viewData?.timeInStateColumn?.now).toEqual(lastDay);
	});

	it.each([
		["the WIP tile", useWipTile],
		["the stale items tile", useStaleTile],
		["the total age tile", useTotalAgeTile],
		["the aging chart", useAgingChart],
	] as const)(
		"%s asks for the items in progress on the last day of the range",
		async (_name, useChart) => {
			const asked = vi.fn(async (_unit: number, _day: Date) => itemsNow);
			flowMetricsComeFrom({
				getInProgressItems: asked,
				getTotalWorkItemAge: async () => 8,
				getWipOverviewInfo: async () => null,
				getTotalWorkItemAgeInfo: async () => null,
			});

			await open(() => useChart(leafUnit, january));

			expect(asked.mock.calls.map(([, day]) => day)).toEqual([lastDay]);
		},
	);
});

describe("Each chart of work in progress rates itself", () => {
	const nothingSetUp = {
		...leafUnit,
		wipLimit: undefined,
		hasStaleConfig: false,
	};

	it.each([
		["WIP over time", () => useWorkInProgressChart(nothingSetUp, january)],
		["the flow diagram", () => useFlowDiagram(nothingSetUp, january)],
		["the WIP tile", () => useWipTile(nothingSetUp, january)],
		["the stale items tile", () => useStaleTile(nothingSetUp, january)],
		["the total age tile", () => useTotalAgeTile(nothingSetUp, january)],
		[
			"the aging chart",
			() => useAgingChart(nothingSetUp, january, { hasBlockedConfig: false }),
		],
	])(
		"%s is red while what it is rated against is not set up",
		async (_name, chart) => {
			const result = await open(chart);

			expect(result.current.header?.ragStatus).toBe("red");
		},
	);

	it("rates the total age green while it stays well inside the limit", async () => {
		const result = await open(() =>
			useTotalAgeTile(
				{ ...leafUnit, wipLimit: 5, sleRangeInDays: 14 },
				january,
			),
		);

		expect(result.current.header?.ragStatus).toBe("green");
	});
});

describe("What a chart says from what it has", () => {
	const never = () => new Promise(() => {});

	it.each([
		["says nothing about staleness", undefined, "red"],
		["says when an item is stale", true, "green"],
	])(
		"rates the stale items of a unit that %s, under their own title",
		async (_unit, hasStaleConfig, rating) => {
			flowMetricsComeFrom({ getInProgressItems: async () => [] });

			const result = await open(() =>
				useStaleTile({ ...leafUnit, hasStaleConfig }, january),
			);

			expect(result.current.header?.ragStatus).toBe(rating);
			expect(result.current.viewData?.title).toBe("Stale Work Items");
		},
	);

	it("draws WIP over time against the unit's limit, without a total", async () => {
		const result = await open(() => useWorkInProgressChart(leafUnit, january));

		expect(result.current.body).toMatchObject({
			props: { wipLimit: 4, displayTotal: false },
		});
	});

	it("counts the items in progress against the limit", async () => {
		const result = await open(() =>
			useWipTile({ ...leafUnit, wipLimit: 2 }, january),
		);

		expect(result.current.header?.ragStatus).toBe("green");
		expect(result.current.body).toMatchObject({
			props: { title: "Stories in Progress" },
		});
		expect(result.current.viewData?.title).toBe("Stories in Progress");
	});

	it("counts the items in progress into tomorrow's total age", async () => {
		flowMetricsComeFrom({
			getInProgressItems: async () => itemsNow,
			getTotalWorkItemAge: async () => 9,
			getTotalWorkItemAgeInfo: async () => null,
		});

		const result = await open(() =>
			useTotalAgeTile({ ...leafUnit, wipLimit: 2, sleRangeInDays: 5 }, january),
		);

		expect(result.current.header?.ragStatus).toBe("amber");
	});

	it("draws no total age until its items are there too", async () => {
		flowMetricsComeFrom({
			getInProgressItems: never,
			getTotalWorkItemAge: async () => 8,
			getTotalWorkItemAgeInfo: async () => null,
		});

		const result = await open(() => useTotalAgeTile(leafUnit, january));

		expect(result.current.body).toBe(false);
		expect(result.current.header).toBeDefined();
	});

	it("does not rate a total age it does not have", async () => {
		flowMetricsComeFrom({
			getInProgressItems: async () => itemsNow,
			getTotalWorkItemAge: never,
			getTotalWorkItemAgeInfo: async () => null,
		});

		const result = await open(() => useTotalAgeTile(leafUnit, january));

		expect(result.current.header).toBeUndefined();
	});

	it("draws the aging chart with its own lines and the unit's expectation, and rates it only where the tab says what counts as blocked", async () => {
		const sle = { percentile: 85, value: 14 };

		const result = await open(() =>
			useAgingChart({ ...leafUnit, sle, doingStates: ["Review"] }, january),
		);

		expect(result.current.body).toMatchObject({
			props: {
				sleRiskValues: [],
				percentileValues: cycleTimes,
				perStatePercentileValues: paces,
				workItemAgePercentileValues: ages,
				doingStates: ["Review"],
				serviceLevelExpectation: sle,
			},
		});
		expect(result.current.header).toBeUndefined();
		expect(result.current.viewData).toMatchObject({
			title: "Work Items in Progress",
			ageBandColumn: { headerName: "Work Item Age Band" },
		});
		const older = { ...item(1), state: "Review", workItemAge: 3 };
		expect(result.current.viewData?.ageBandColumn?.bandFor(older)).toBe(
			"Above 50th",
		);
	});
});

describe("The health of the aging chart", () => {
	const unitWithExpectation = {
		...leafUnit,
		sle: { percentile: 85, value: 14 },
	};
	const monthsAgo = new Date(2025, 9, 1);

	// One of ten past the target is within the promise, so only its staleness can turn the chart red.
	it.each([
		["a stale one", true, "red"],
		["one not stale, however long it has been in its state", false, "amber"],
	])(
		"counts an item past the target as %s only when Lighthouse marked it so",
		async (_name, isStale, expected) => {
			flowMetricsComeFrom({
				getInProgressItems: async () =>
					Array.from({ length: 10 }, (_, index) => ({
						...item(index),
						workItemAge: index === 0 ? 20 : 5,
						isBlocked: false,
						isStale: index === 0 && isStale,
						currentStateEnteredAt: monthsAgo,
					})),
			});

			const result = await open(() =>
				useAgingChart(unitWithExpectation, january, { hasBlockedConfig: true }),
			);

			expect(result.current.header?.ragStatus).toBe(expected);
		},
	);
});

describe("The rating of the total age over time", () => {
	it("weighs the last day of the range against the first, not the day after it", async () => {
		const points = [10, 10, 20].map((yValue, day) => ({
			xValue: `2026-01-0${day + 1}`,
			yValue,
			specialCauses: ["NONE"],
			itemIds: [],
			isBlackout: false,
		}));
		flowMetricsComeFrom({
			getWorkInProgressOverTime: async () => inProgress,
			getProcessBehaviour: async () => ({
				status: "READY",
				statusReason: "",
				xAxisKind: "DATE",
				average: 13,
				upperNaturalProcessLimit: 25,
				lowerNaturalProcessLimit: 0,
				baselineConfigured: true,
				points,
				items: [],
			}),
		});

		const result = await open(() =>
			useTotalAgeOverTimeChart(leafUnit, january),
		);

		expect(result.current.header?.tipText).toContain("100.0");
	});
});
