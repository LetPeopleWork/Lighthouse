import { notifyManager } from "@tanstack/react-query";
import { renderHook } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { actAndSettle } from "../../../../tests/actAndSettle";
import { flowMetricsComeFrom } from "../../../../tests/flowMetricsFromService";
import {
	january,
	leafUnit,
	surroundings,
	upperUnit,
} from "../../../../tests/flowMetricsHarness";
import { useAgingChart } from "../aging/useAgingChart";
import { useWipTile } from "../workInProgress/useWipTile";

vi.mock(
	"../../../../services/Api/askGraphQl",
	() => import("../../../../tests/flowMetricsFromService"),
);

const charts = [
	["The aging chart", useAgingChart],
	["The tile of the work in progress", useWipTile],
] as const;

const open = async (
	useChart: (typeof charts)[number][1],
	risk: () => Promise<unknown>,
	unit = leafUnit,
) => {
	flowMetricsComeFrom({
		getInProgressItems: async () => [{ id: 1, referenceId: "ZEN-1" }],
		getCycleTimePercentiles: async () => [],
		getAgeInStatePercentiles: async () => [],
		getWorkItemAgePercentiles: async () => [],
		getSleRisk: risk,
	});
	const { result } = renderHook(() => useChart(unit, january), {
		wrapper: surroundings(),
	});
	await actAndSettle(() => {});
	return result;
};

beforeEach(() => {
	notifyManager.setScheduler(queueMicrotask);
});

describe("What the aging chart tells about the risk of its items", () => {
	it.each([
		[
			"that it is missing when it could not be loaded",
			Promise.reject.bind(Promise),
			true,
		],
		["nothing when it is there", async () => [], false],
	])("is %s", async (_what, risk, isIncomplete) => {
		const { current } = await open(useAgingChart, () =>
			risk(new Error("the server is gone")),
		);

		expect(current).toMatchObject({ status: "ready", isIncomplete });
	});
});

describe.each(charts)("%s", (_name, useChart) => {
	it("is loading until the risk of its items is there, and never reads as items without a risk", async () => {
		let answer: (risks: unknown[]) => void = () => {};
		const result = await open(
			useChart,
			() =>
				new Promise((resolve) => {
					answer = resolve;
				}),
		);
		expect(result.current).toMatchObject({
			status: "loading",
			hasContentToDim: true,
		});

		await actAndSettle(() => answer([{ referenceId: "ZEN-1", risk: 86 }]));

		expect(result.current.status).toBe("ready");
	});

	it("shows its items without a risk when the risk could not be loaded", async () => {
		const { current } = await open(useChart, () =>
			Promise.reject(new Error("the server is gone")),
		);

		expect(current.status).toBe("ready");
		expect(current.viewData?.items).toHaveLength(1);
	});

	it("waits for no risk on an upper unit, which has none", async () => {
		const { current } = await open(
			useChart,
			() => new Promise(() => {}),
			upperUnit,
		);

		expect(current.status).toBe("ready");
	});
});
