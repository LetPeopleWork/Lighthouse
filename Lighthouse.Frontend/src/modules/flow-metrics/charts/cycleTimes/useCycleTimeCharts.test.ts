import { notifyManager } from "@tanstack/react-query";
import { renderHook } from "@testing-library/react";
import type { ReactElement } from "react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type CycleTimeScatterPlotChart from "../../../../components/Common/Charts/CycleTimeScatterPlotChart";
import type { IWorkItem } from "../../../../models/WorkItem";
import { actAndSettle } from "../../../../tests/actAndSettle";
import { flowMetricsComeFrom } from "../../../../tests/flowMetricsFromService";
import {
	february,
	january,
	leafUnit,
	surroundings,
} from "../../../../tests/flowMetricsHarness";
import { deferred } from "../../../../tests/HeldMetricsService";
import { useWorkItemAgePercentilesTile } from "../aging/useWorkItemAgePercentilesTile";
import type { ChartView } from "../standAloneChart";
import { useScopeChoice } from "../useScopeChoice";
import { useCycleTimeScatterplotWithChoices } from "./CycleTimeScatterplot";
import { useCycleTimePercentilesTile } from "./useCycleTimePercentilesTile";
import { useCycleTimeScatterplot } from "./useCycleTimeScatterplot";
import { useWithinSleTile } from "./useWithinSleTile";

vi.mock(
	"../../../../services/Api/askGraphQl",
	() => import("../../../../tests/flowMetricsFromService"),
);

const reportUsage = vi.hoisted(() => vi.fn());
vi.mock("../../../../services/UsageData/usageDataReporter", () => ({
	useUsageDataReporter: () => reportUsage,
}));

const TO_REVIEW: number = 4;
const TO_RELEASE: number = 5;
const unit = {
	...leafUnit,
	sle: { percentile: 85, value: 14 },
	cycleTimeDefinitions: [
		{ id: TO_REVIEW, name: "To Review", endState: "Review" },
		{ id: TO_RELEASE, name: "To Release", endState: "Released" },
	],
};

const items = (...ids: number[]) =>
	ids.map((id) => ({ id, cycleTime: 20, workItemAge: 3 })) as IWorkItem[];
const days = (value: number) => [{ percentile: 85, value }];
const trend = (metricLabel: string) => ({
	comparison: { direction: "up", metricLabel },
});
const outliers = (limit: number, ...outlierWorkItemIds: number[]) => ({
	status: "Ready",
	upperNaturalProcessLimit: limit,
	outlierWorkItemIds,
});
const never = () => new Promise<never>(() => {});
const theServerIsGone = () => Promise.reject(new Error("the server is gone"));

type Asked = [
	unit: number,
	start: Date,
	end: Date,
	definitionId?: number | null,
];
/** Says of the default Cycle Time and of each one of the unit's own something else. */
const itemsOf = async (...[, , , definitionId]: Asked) =>
	items(definitionId ?? 1);
const percentilesOf = async (...[, , , definitionId]: Asked) =>
	days(definitionId ?? 1);
const trendOfOne = async (...[, , , definitionId]: Asked) =>
	trend(`Trend ${definitionId ?? 1}`);
const outliersOf = async (...[, , , definitionId]: Asked) =>
	outliers(definitionId ?? 1);

/** Another answer for the chosen Cycle Time alone. */
const except =
	<V>(
		definitionId: number,
		instead: () => Promise<V>,
		otherwise: (...asked: Asked) => Promise<V>,
	) =>
	(...asked: Asked) =>
		asked[3] === definitionId ? instead() : otherwise(...asked);

const answersOfTheServer = {
	getCycleTimeData: itemsOf,
	getCycleTimePercentiles: percentilesOf,
	getCycleTimePercentilesInfo: trendOfOne,
	getCycleTimeOutliers: outliersOf,
	getWithinSleInfo: async (): Promise<unknown> => ({
		verdict: "TooFew",
		closedCount: 2,
		withinCount: 1,
		minimumClosed: 6,
		comparison: { direction: "down", metricLabel: "Within" },
	}),
	getInProgressItems: async () => items(7),
	getWorkItemAgePercentiles: vi.fn(),
};
const theServerAnswers = (answers: object = {}) =>
	flowMetricsComeFrom({ ...answersOfTheServer, ...answers });

const settled = () => actAndSettle(() => {});

const open = async <P>(chart: (props: P) => ChartView, initialProps: P) => {
	const view = renderHook(chart, { wrapper: surroundings(), initialProps });
	await settled();
	return {
		now: () => view.result.current,
		show: async (props: P) => {
			view.rerender(props);
			await settled();
		},
	};
};

type Drawn = Parameters<typeof CycleTimeScatterPlotChart>[0];
const drawnBy = ({ body }: ChartView) => (body as ReactElement<Drawn>).props;

type Shown = { definitionId?: number | null; range?: typeof january };
const noSettings = {
	onDefinitionChange: () => {},
	onHideOutliersChange: () => {},
};
const scatterplot = ({ definitionId = null, range = january }: Shown) =>
	useCycleTimeScatterplot(unit, range, {
		...noSettings,
		definitionId,
		hideOutliers: true,
	});

beforeEach(() => {
	// Tells the hook about an answer in the same tick, so that each step sees it.
	notifyManager.setScheduler(queueMicrotask);
	vi.spyOn(console, "error").mockImplementation(() => {});
	reportUsage.mockClear();
	answersOfTheServer.getWorkItemAgePercentiles.mockReset();
	answersOfTheServer.getWorkItemAgePercentiles.mockImplementation(
		async (_unit: number, day: Date) => days(day.getMonth() === 0 ? 9 : 4),
	);
	theServerAnswers();
});

describe("The scatterplot of Cycle Times", () => {
	it("draws the closed items, rates them against the expectation and lists them", async () => {
		const { now } = await open<Shown>(scatterplot, {});

		expect(now().status).toBe("ready");
		expect(drawnBy(now())).toMatchObject({
			cycleTimeDataPoints: [{ id: 1 }],
			percentileValues: days(1),
			serviceLevelExpectation: unit.sle,
			named: null,
			outliers: outliers(1),
			outliersPending: false,
		});
		expect(now().header?.ragStatus).toBe("red");
		expect(now().viewData).toMatchObject({
			title: "Closed Work Items",
			context: "closedItems",
			items: [{ id: 1 }],
			sle: 14,
		});
	});

	it("draws nothing before every answer it is made of is there", async () => {
		theServerAnswers({ getCycleTimePercentiles: never });

		const { now } = await open<Shown>(scatterplot, {});

		expect(now().status).toBe("loading");
		expect(now().body).toBeFalsy();
	});

	it("opens on the default Cycle Time with outliers hidden, whatever was set when it was last open", async () => {
		const chart = () => useCycleTimeScatterplotWithChoices(unit, january);
		const first = await open(chart, undefined);
		await actAndSettle(() => {
			drawnBy(first.now()).onHideOutliersChange?.(false);
			drawnBy(first.now()).onDefinitionChange?.(TO_REVIEW);
		});
		expect(drawnBy(first.now())).toMatchObject({
			definitionId: TO_REVIEW,
			hideOutliers: false,
		});

		const again = await open(chart, undefined);

		expect(drawnBy(again.now())).toMatchObject({
			definitionId: null,
			hideOutliers: true,
		});
	});

	it("keeps the dots of the Cycle Time chosen before, without lines or outliers, while the next one is on its way", async () => {
		theServerAnswers({
			getCycleTimeData: except(TO_RELEASE, never, itemsOf),
			getCycleTimePercentiles: except(TO_RELEASE, never, percentilesOf),
			getCycleTimeOutliers: except(TO_RELEASE, never, outliersOf),
		});
		const { now, show } = await open<Shown>(scatterplot, {
			definitionId: TO_REVIEW,
		});
		expect(now().status).toBe("ready");
		expect(drawnBy(now())).toMatchObject({
			named: { answer: { definitionId: TO_REVIEW }, percentiles: days(4) },
			outliers: outliers(4),
		});

		await show({ definitionId: TO_RELEASE });

		expect(now().status).toBe("loading");
		expect(now().hasContentToDim).toBe(true);
		expect(drawnBy(now())).toMatchObject({
			named: {
				status: "loading",
				answer: { definitionId: TO_REVIEW, items: [{ id: TO_REVIEW }] },
				percentiles: [],
			},
			outliers: null,
			outliersPending: true,
		});
	});

	it("never shows a late answer for a Cycle Time the reader has left", async () => {
		const late = deferred<IWorkItem[]>();
		theServerAnswers({
			getCycleTimeData: except(TO_REVIEW, () => late.promise, itemsOf),
		});
		const { now, show } = await open<Shown>(scatterplot, {
			definitionId: TO_REVIEW,
		});
		await show({ definitionId: TO_RELEASE });

		await actAndSettle(() => late.resolve(items(TO_REVIEW)));

		expect(drawnBy(now()).named?.answer?.definitionId).toBe(TO_RELEASE);
	});

	it("shows the default dots again, not those of the last choice, on the way from Default to another Cycle Time", async () => {
		theServerAnswers({
			getCycleTimeData: except(TO_RELEASE, never, itemsOf),
		});
		const { now, show } = await open<Shown>(scatterplot, {
			definitionId: TO_REVIEW,
		});
		await show({ definitionId: null });
		expect(drawnBy(now()).named).toBeNull();

		await show({ definitionId: TO_RELEASE });

		expect(drawnBy(now()).named?.answer).toBeNull();
	});

	it.each([
		["the items", "getCycleTimeData", itemsOf, "error"],
		["the outliers", "getCycleTimeOutliers", outliersOf, "error"],
		["the percentiles", "getCycleTimePercentiles", percentilesOf, "ready"],
	] as const)(
		"without %s of the chosen Cycle Time shows none of the ones before",
		async (_missing, method, otherwise, status) => {
			theServerAnswers({
				[method]: except<unknown>(TO_RELEASE, theServerIsGone, otherwise),
			});
			const { now, show } = await open<Shown>(scatterplot, {
				definitionId: TO_REVIEW,
			});

			await show({ definitionId: TO_RELEASE });

			expect(now().status).toBe(status);
			const { named, outliers: setApart, outliersPending } = drawnBy(now());
			expect(
				{
					getCycleTimeData: named?.answer,
					getCycleTimeOutliers: setApart,
					getCycleTimePercentiles: named?.percentiles.length || null,
				}[method],
			).toBeNull();
			expect(outliersPending).toBe(false);
		},
	);

	it("sets nothing apart by the limit of the range before", async () => {
		theServerAnswers({
			getCycleTimeOutliers: async (...[, start]: Asked) =>
				start.getMonth() === 0 ? outliers(1, 1) : never(),
		});
		const { now, show } = await open<Shown>(scatterplot, {});

		await show({ range: february });

		expect(now().status).toBe("loading");
		expect(drawnBy(now()).outliers).toBeNull();
	});

	it("knows a range without a limit", async () => {
		theServerAnswers({ getCycleTimeOutliers: async () => null });

		const { now } = await open<Shown>(scatterplot, {});

		expect(drawnBy(now()).outliers?.status).toBe("NoLimits");
	});
});

describe("The tile of the Cycle Time percentiles", () => {
	const onDefinitionChange = vi.fn();
	const tile = (definitionId: number | null) =>
		useCycleTimePercentilesTile(unit, january, {
			percentilesOf: { definitionId, onDefinitionChange },
		});
	beforeEach(() => onDefinitionChange.mockClear());

	it("shows, rates and lists the default Cycle Time", async () => {
		const { now } = await open(tile, null);

		expect(now().status).toBe("ready");
		expect(now().body).toMatchObject({
			props: {
				percentileValues: days(1),
				namedCycleTimeDefinitions: unit.cycleTimeDefinitions,
			},
		});
		expect(now().header?.ragStatus).toBe("red");
		expect(now().trend?.metricLabel).toBe("Trend 1");
		expect(now().viewData).toMatchObject({ items: [{ id: 1 }], sle: 14 });
	});

	it("shows and lists the chosen Cycle Time, which has no target", async () => {
		const { now } = await open<number | null>(tile, TO_REVIEW);

		expect(now().body).toMatchObject({
			props: {
				percentileValues: days(TO_REVIEW),
				scopeDefinitionId: TO_REVIEW,
			},
		});
		expect(now().header).toEqual({
			ragStatus: "none",
			tipText:
				"SLE applies to the Default Cycle Time. Named Cycle Times have no SLE target.",
		});
		expect(now().trend?.metricLabel).toBe("Trend 4");
		expect(now().viewData).toEqual({
			title: "Work Items that reached Review",
			items: [expect.objectContaining({ id: TO_REVIEW })],
			context: "closedItems",
			ownerKind: "team",
			cycleTimeScope: TO_REVIEW,
			namedCycleTimeDefinitions: unit.cycleTimeDefinitions,
		});
		expect(onDefinitionChange).not.toHaveBeenCalled();
	});

	it.each([
		["once the reader goes back to it", null],
		["when those of the next choice cannot be loaded", TO_RELEASE],
	])(
		"shows the numbers of the default Cycle Time, not those of the one chosen before, %s",
		async (_when, next) => {
			theServerAnswers({
				getCycleTimePercentiles: except(
					TO_RELEASE,
					theServerIsGone,
					percentilesOf,
				),
				getCycleTimePercentilesInfo: except(
					TO_RELEASE,
					theServerIsGone,
					trendOfOne,
				),
			});
			const { now, show } = await open<number | null>(tile, TO_REVIEW);
			expect(now().trend?.metricLabel).toBe("Trend 4");

			await show(next);

			expect(now().body).toMatchObject({
				props: { percentileValues: days(1) },
			});
			expect(now().trend?.metricLabel).toBe("Trend 1");
		},
	);

	it("lists nothing of the range before while the chosen Cycle Time has not answered for the new one", async () => {
		theServerAnswers({
			getCycleTimeData: async (...asked: Asked) =>
				asked[1].getMonth() === 0 ? itemsOf(...asked) : never(),
		});
		const { now, show } = await open(
			(range: typeof january) =>
				useCycleTimePercentilesTile(unit, range, {
					percentilesOf: { definitionId: TO_REVIEW, onDefinitionChange },
				}),
			january,
		);
		expect(now().viewData?.items).toMatchObject([{ id: TO_REVIEW }]);

		await show(february);

		expect(now().viewData?.items).toEqual([]);
	});

	it("keeps the numbers on screen, but lists nothing, until the chosen Cycle Time answers", async () => {
		theServerAnswers({
			getCycleTimeData: except(TO_RELEASE, never, itemsOf),
			getCycleTimePercentiles: except(TO_RELEASE, never, percentilesOf),
		});
		const { now, show } = await open<number | null>(tile, TO_REVIEW);

		await show(TO_RELEASE);

		expect(now().status).toBe("ready");
		expect(now().body).toMatchObject({
			props: { percentileValues: days(TO_REVIEW) },
		});
		expect(now().viewData).toMatchObject({
			title: "Work Items that reached Released",
			items: [],
		});
	});

	// The tile is not dimmed while the chosen Cycle Time is on its way, so only what is true now may stand there.
	it.each([
		["range", null, unit, february],
		["unit", TO_REVIEW, { ...unit, number: 8 }, january],
	])(
		"shows the default numbers, not the chosen ones of the %s before, until the chosen Cycle Time answers",
		async (_other, inBetween, nextUnit, nextRange) => {
			const onlyAtFirst =
				<V>(first: V, byDefault: V) =>
				(...[number, start, , definitionId]: Asked): Promise<V> => {
					if (!definitionId) return Promise.resolve(byDefault);
					return number === unit.number && start.getMonth() === 0
						? Promise.resolve(first)
						: never();
				};
			theServerAnswers({
				getCycleTimePercentiles: onlyAtFirst(days(111), days(1)),
				getCycleTimePercentilesInfo: onlyAtFirst(
					trend("Before"),
					trend("Default"),
				),
			});
			const { now, show } = await open(
				({ definitionId, of, range }) =>
					useCycleTimePercentilesTile(of, range, {
						percentilesOf: { definitionId, onDefinitionChange },
					}),
				{
					definitionId: TO_REVIEW as number | null,
					of: unit,
					range: january,
				},
			);
			expect(now().body).toMatchObject({
				props: { percentileValues: days(111) },
			});
			await show({ definitionId: inBetween, of: nextUnit, range: nextRange });

			await show({ definitionId: TO_REVIEW, of: nextUnit, range: nextRange });

			expect(now().status).toBe("ready");
			expect(now().body).toMatchObject({
				props: { percentileValues: days(1), scopeDefinitionId: TO_REVIEW },
			});
			expect(now().trend?.metricLabel).toBe("Default");
		},
	);

	it.each([
		["items", "getCycleTimeData"],
		["percentiles", "getCycleTimePercentiles"],
		["trend", "getCycleTimePercentilesInfo"],
	])(
		"goes back to the default Cycle Time when the %s of the chosen one cannot be loaded",
		async (_part, method) => {
			theServerAnswers({
				[method]: except<unknown>(TO_REVIEW, theServerIsGone, async () =>
					method === "getCycleTimePercentilesInfo" ? trend("Trend") : [],
				),
			});

			await open<number | null>(tile, TO_REVIEW);

			expect(onDefinitionChange).toHaveBeenCalledExactlyOnceWith(null);
		},
	);

	it("goes back to the default Cycle Time once the days change, and stays there when they change back", async () => {
		const { now, show } = await open((range: typeof january) => {
			const { scopeDefinitionId, chooseScope } = useScopeChoice(range.from);
			return useCycleTimePercentilesTile(unit, range, {
				percentilesOf: {
					definitionId: scopeDefinitionId,
					onDefinitionChange: chooseScope,
				},
			});
		}, january);
		const shown = () => (now().body as ReactElement<object>).props;
		const ofDefault = { percentileValues: days(1), scopeDefinitionId: null };
		await actAndSettle(() =>
			(
				now().body as ReactElement<{ onScopeChange: (id: number) => void }>
			).props.onScopeChange(TO_REVIEW),
		);
		expect(shown()).toMatchObject({
			percentileValues: days(TO_REVIEW),
			scopeDefinitionId: TO_REVIEW,
		});

		await show(february);
		expect(shown()).toMatchObject(ofDefault);

		await show(january);
		expect(shown()).toMatchObject(ofDefault);
	});

	it("lists every closed item when the unit no longer has the chosen Cycle Time", async () => {
		const { now } = await open(tile, 9);

		expect(now().viewData).toMatchObject({
			title: "Closed Work Items",
			items: [{ id: 1 }],
		});
	});

	it("offers only the default Cycle Time where nobody keeps the choice", async () => {
		const { now } = await open(
			() => useCycleTimePercentilesTile(unit, january),
			undefined,
		);

		expect(now().body).toMatchObject({
			props: { namedCycleTimeDefinitions: undefined, scopeDefinitionId: null },
		});
	});
});

it.each([
	["percentiles", () => useCycleTimePercentilesTile(unit, january)],
	["scatterplot", () => useCycleTimeScatterplotWithChoices(unit, january)],
])(
	"The %s are rated green when every item kept to the expectation",
	async (_chart, chart) => {
		theServerAnswers({
			getCycleTimeData: async () => [{ id: 1, cycleTime: 3 }],
		});

		const { now } = await open(chart, undefined);

		expect(now().header?.ragStatus).toBe("green");
	},
);

describe("The tile of the share within the expectation", () => {
	const tile = () => useWithinSleTile(unit, january);

	it("explains itself without a rating until the share arrives", async () => {
		theServerAnswers({ getWithinSleInfo: never });

		const { now } = await open(tile, undefined);

		expect(now().status).toBe("loading");
		expect(now().header).toEqual({
			ragStatus: "none",
			tipText:
				"The share of closed Work Items that finished within the SLE, next to the target.",
		});
	});

	it("shows the share without waiting for the closed items behind it", async () => {
		theServerAnswers({ getCycleTimeData: never });

		const { now } = await open(tile, undefined);

		expect(now().status).toBe("ready");
		expect(now().body).toMatchObject({
			props: { info: { verdict: "TooFew", minimumClosed: 6 } },
		});
		expect(now().header?.tipText).toContain("at least 6 are needed");
		expect(now().trend?.metricLabel).toBe("Within");
		expect(now().viewData?.items).toEqual([]);
	});

	it("lists the closed items, and says so when the list is opened", async () => {
		const { now } = await open(tile, undefined);
		expect(now().viewData?.items).toMatchObject([{ id: 1 }]);
		expect(reportUsage).not.toHaveBeenCalled();

		now().viewData?.onOpened?.();

		expect(reportUsage).toHaveBeenCalledExactlyOnceWith({
			name: "WithinSleListOpened",
		});
	});
});

describe("The tile of the Work Item Age percentiles", () => {
	it("compares the last day with the day before the range, and rates and lists what is in progress", async () => {
		theServerAnswers({ getSleRisk: async () => [{ referenceId: "ZEN-1" }] });

		const { now } = await open(
			() =>
				useWorkItemAgePercentilesTile(
					{ ...unit, sle: { percentile: 85, value: 2 }, sleRangeInDays: 2 },
					january,
				),
			undefined,
		);

		expect(
			answersOfTheServer.getWorkItemAgePercentiles.mock.calls.map(
				([, day]) => day,
			),
		).toEqual([new Date(2026, 0, 10), new Date(2025, 11, 31)]);
		expect(now().body).toMatchObject({ props: { percentileValues: days(9) } });
		expect(now().trend).toMatchObject({
			direction: "up",
			currentValue: "9 days",
			previousValue: "4 days",
		});
		expect(now().header?.ragStatus).toBe("amber");
		expect(now().viewData).toMatchObject({
			context: "inProgress",
			items: [{ id: 7 }],
		});
		expect(now().viewData?.sleRiskColumn).toBeDefined();
	});
});

describe("The blackout days of the scatterplot", () => {
	it("are the days of the shown range, and another range is asked for its own", async () => {
		theServerAnswers();
		const getBlackoutDays = vi.fn(async (from: string) => [from]);
		const { result, rerender } = renderHook(
			(range: Shown["range"]) => scatterplot({ range }),
			{
				initialProps: january,
				wrapper: surroundings(undefined, {
					organisationApi: { getBlackoutDays } as never,
				}),
			},
		);
		await settled();

		expect(getBlackoutDays).toHaveBeenLastCalledWith(january.from, january.to);
		expect(drawnBy(result.current).blackoutDays).toEqual([january.from]);

		rerender(february);
		await settled();

		expect(getBlackoutDays).toHaveBeenLastCalledWith(
			february.from,
			february.to,
		);
		expect(drawnBy(result.current).blackoutDays).toEqual([february.from]);
	});

	it("are left unmarked when they cannot be read, and the chart says that it lacks something", async () => {
		theServerAnswers();
		const { result } = renderHook(() => scatterplot({}), {
			wrapper: surroundings(undefined, {
				organisationApi: { getBlackoutDays: theServerIsGone } as never,
			}),
		});

		await settled();

		expect(result.current).toMatchObject({
			status: "ready",
			hasContentToDim: true,
			isIncomplete: true,
		});
		expect(drawnBy(result.current).blackoutDays).toEqual([]);
	});
});
