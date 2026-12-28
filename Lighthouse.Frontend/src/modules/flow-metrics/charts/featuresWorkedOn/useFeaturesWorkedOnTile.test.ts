import { notifyManager } from "@tanstack/react-query";
import { renderHook } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { actAndSettle } from "../../../../tests/actAndSettle";
import { flowMetricsComeFrom } from "../../../../tests/flowMetricsFromService";
import {
	january,
	leafUnit,
	surroundings,
} from "../../../../tests/flowMetricsHarness";
import { useFeaturesWorkedOnTile } from "./useFeaturesWorkedOnTile";

vi.mock(
	"../../../../services/Api/askGraphQl",
	() => import("../../../../tests/flowMetricsFromService"),
);
vi.mock("../../../../pages/Common/MetricsView/useRagTerms", () => ({
	useRagTerms: () => ({
		feature: "Goal",
		features: "Goals",
		workItem: "Task",
		workItems: "Tasks",
		sle: "Promise",
	}),
}));

const unit = { ...leafUnit, featureWip: 4, sleRangeInDays: 10 };

const open = async (ids: number[], hiddenCount: number) => {
	flowMetricsComeFrom({
		getInProgressItems: async () => [{ id: 1, referenceId: "ZEN-1" }],
		getSleRisk: async () => [{ referenceId: "EP-6", risk: 86 }],
		getFeaturesInProgress: async () => ({
			items: ids.map((id) => ({ id, referenceId: `EP-${id}` })),
			hiddenCount,
		}),
	});
	const { result } = renderHook(() => useFeaturesWorkedOnTile(unit, january), {
		wrapper: surroundings(),
	});
	await actAndSettle(() => {});
	return result.current;
};

beforeEach(() => {
	notifyManager.setScheduler(queueMicrotask);
});

describe("The tile of the Features being worked on", () => {
	it.each([
		["some may not be opened", [6, 7, 8], 2, 5],
		["the only one may not be opened", [], 1, 1],
		["every one may be opened", [6, 7, 8, 9, 10], 0, 5],
	])("counts every Feature when %s", async (_name, ids, hiddenCount, total) => {
		const { body, viewData } = await open(ids, hiddenCount);

		expect(body).toMatchObject({
			props: { featureCount: total, featureWip: 4 },
		});
		expect(viewData?.items.map(({ id }) => id)).toEqual(ids);
		expect(viewData?.hiddenCount).toBe(hiddenCount);
	});

	it("rates the number with the hidden ones against the limit", async () => {
		const { header } = await open([6, 7, 8], 2);

		expect(header?.tipText).toContain(
			"Working on 5 Goals, exceeding the limit of 4.",
		);
	});

	it("lists its Features, in the unit's own words and without a risk column", async () => {
		const { viewData } = await open([6], 0);

		expect(viewData).toMatchObject({
			title: "Goals being Worked On",
			context: "inProgress",
			ownerKind: "team",
			hiddenWord: "feature",
			items: [{ id: 6 }],
		});
		expect(viewData?.sleRiskColumn).toBeUndefined();
	});
});
