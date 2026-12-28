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
import { useSleRiskTile } from "./useSleRiskTile";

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

const unit = { ...leafUnit, itemsWord: "Zen Items", sleRangeInDays: 10 };
const items = [
	{ id: 1, referenceId: "ZEN-1" },
	{ id: 2, referenceId: "ZEN-2" },
];

const open = async (risks: unknown[], level = unit.level) => {
	flowMetricsComeFrom({
		getInProgressItems: async () => items,
		getSleRisk: async () => risks,
		getFeaturesInProgress: async () => ({
			items: [{ id: 6, referenceId: "EP-6" }],
			hiddenCount: 0,
		}),
	});
	const { result } = renderHook(
		() => useSleRiskTile({ ...unit, level }, january),
		{ wrapper: surroundings() },
	);
	await actAndSettle(() => {});
	return result.current;
};

beforeEach(() => {
	notifyManager.setScheduler(queueMicrotask);
});

describe("The list behind the SLE risk tile", () => {
	it.each([
		[leafUnit.level, "team"],
		[upperUnit.level, "portfolio"],
	])(
		"holds the items in progress, in the unit's own words, on level %i",
		async (level, ownerKind) => {
			const { viewData } = await open(
				[{ referenceId: "ZEN-1", risk: 86 }],
				level,
			);

			expect(viewData).toMatchObject({
				title: "Zen Items in Progress",
				context: "inProgress",
				ownerKind,
				items: [{ id: 1 }, { id: 2 }],
			});
			expect(viewData?.sleRiskColumn).toBeDefined();
		},
	);

	it("has no risk column for a unit that published no target", async () => {
		const { viewData } = await open([]);

		expect(viewData?.items).toHaveLength(2);
		expect(viewData?.sleRiskColumn).toBeUndefined();
	});
});
