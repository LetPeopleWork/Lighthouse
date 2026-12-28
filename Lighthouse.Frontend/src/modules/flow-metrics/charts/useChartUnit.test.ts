import { notifyManager, QueryClient } from "@tanstack/react-query";
import { renderHook } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { actAndSettle } from "../../../tests/actAndSettle";
import { surroundings } from "../../../tests/flowMetricsHarness";
import { deferred } from "../../../tests/HeldMetricsService";
import { useChartUnit } from "./useChartUnit";

const entity = { id: 7, lastUpdated: new Date(5), systemWIPLimit: 0 };
const withFilter = {
	forecastFilterRuleSetJson: JSON.stringify({
		conditions: [
			{ fieldKey: "workitem.type", operator: "equals", value: "Bug" },
		],
	}),
};

let unitAnswer: ReturnType<typeof deferred<unknown>>;

const premium = async () => ({ canUsePremiumFeatures: true });
const readTheUnit = (
	settings: object = withFilter,
	getLicenseStatus: () => Promise<unknown> = premium,
) =>
	renderHook(() => useChartUnit({ level: 1, number: 7 }), {
		wrapper: surroundings(new QueryClient(), {
			unitService: {
				getUnit: () => unitAnswer.promise,
				getUnitSettings: async () => settings,
			} as never,
			licensingService: { getLicenseStatus } as never,
		}),
	}).result;

beforeEach(() => {
	// Tells the hook about an answer in the same tick, so that each step sees it.
	notifyManager.setScheduler(queueMicrotask);
	unitAnswer = deferred();
});

describe("The unit of a chart that stands alone", () => {
	it.each([
		["a stored filter", withFilter, true],
		["an emptied filter", { forecastFilterRuleSetJson: "" }, false],
		["no filter setting", {}, false],
	])(
		"is read from the server, with %s",
		async (_filter, settings, hasFilter) => {
			const unit = readTheUnit(settings);
			expect(unit.current).toEqual({ unit: null, status: "loading" });

			await actAndSettle(() => unitAnswer.resolve(entity));

			expect(unit.current.status).toBe("ready");
			expect(unit.current.unit).toMatchObject({
				level: 1,
				number: 7,
				updatedAt: 5,
				hasThroughputFilter: hasFilter,
				wipLimit: undefined,
			});
		},
	);

	it.each([
		["cannot be read", () => unitAnswer.reject(new Error("gone"))],
		["does not exist", () => unitAnswer.resolve(null)],
	])("is a failure when it %s", async (_why, answer) => {
		const logged = vi.spyOn(console, "error").mockImplementation(() => {});
		const unit = readTheUnit();

		await actAndSettle(answer);

		expect(unit.current).toEqual({ unit: null, status: "error" });
		logged.mockRestore();
	});

	it.each([
		["a state threshold only", { stalenessThresholdDays: 5 }, true],
		["a blocked threshold only", { blockedStalenessThresholdDays: 5 }, true],
		[
			"both thresholds",
			{ stalenessThresholdDays: 5, blockedStalenessThresholdDays: 5 },
			true,
		],
		["no threshold", {}, false],
		[
			"both thresholds at zero",
			{ stalenessThresholdDays: 0, blockedStalenessThresholdDays: 0 },
			false,
		],
	])(
		"says whether items can go stale when it has %s",
		async (_thresholds, settings, canGoStale) => {
			const unit = readTheUnit(settings);

			await actAndSettle(() => unitAnswer.resolve(entity));

			expect(unit.current.unit?.hasStaleConfig).toBe(canGoStale);
		},
	);

	it.each<[string, string | null, boolean]>([
		["a rule with a condition", withFilter.forecastFilterRuleSetJson, true],
		["a rule without conditions", JSON.stringify({ conditions: [] }), false],
		["no rule", null, false],
	])("knows whether blocked work is set up: %s", async (_, rule, isSetUp) => {
		const unit = readTheUnit({ blockedRuleSetJson: rule });

		await actAndSettle(() => unitAnswer.resolve(entity));

		expect(unit.current.unit?.hasBlockedConfig).toBe(isSetUp);
	});

	it("knows the Cycle Times of its own that a reader may choose", async () => {
		const cycleTimeDefinitions = [{ id: 4, name: "To Review" }];
		const unit = readTheUnit({ cycleTimeDefinitions });

		await actAndSettle(() => unitAnswer.resolve(entity));

		expect(unit.current.unit?.cycleTimeDefinitions).toEqual(
			cycleTimeDefinitions,
		);
	});

	it("offers no Cycle Times of its own before the licence is known", async () => {
		const unit = readTheUnit(
			{ cycleTimeDefinitions: [{ id: 4, name: "To Review" }] },
			() => new Promise(() => {}),
		);

		await actAndSettle(() => unitAnswer.resolve(entity));

		expect(unit.current.unit?.cycleTimeDefinitions).toEqual([]);
	});
});
