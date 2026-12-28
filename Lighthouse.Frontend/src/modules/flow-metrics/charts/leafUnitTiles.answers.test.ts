import { notifyManager } from "@tanstack/react-query";
import { renderHook } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { computeSleRiskRag } from "../../../pages/Common/MetricsView/ragRulesTimeAndAge";
import { actAndSettle } from "../../../tests/actAndSettle";
import {
	january,
	leafUnit,
	surroundings,
} from "../../../tests/flowMetricsHarness";
import { useFeaturesWorkedOnTile } from "./featuresWorkedOn/useFeaturesWorkedOnTile";
import { useSleRiskTile } from "./sleRisk/useSleRiskTile";

const server = vi.hoisted(() => ({
	ask: vi.fn<(document: unknown) => Promise<unknown>>(),
}));

vi.mock("../../../services/Api/askGraphQl", () => ({
	askGraphQl: server.ask,
}));

const terms = vi.hoisted(() => ({
	feature: "Goal",
	features: "Goals",
	workItem: "Task",
	workItems: "Tasks",
	sle: "Promise",
	cycleTime: "Time",
	throughput: "Flow",
	wip: "Open",
	workItemAge: "Age",
	blocked: "Stuck",
}));

vi.mock("../../../pages/Common/MetricsView/useRagTerms", () => ({
	useRagTerms: () => terms,
}));

const sle = { percentile: 85, value: 10 };
const unit = { ...leafUnit, featureWip: 4, sle, sleRangeInDays: 10 };

const item = (id: number) => ({
	id,
	referenceId: `ZEN-${id}`,
	name: `Item ${id}`,
	type: "Story",
	state: "Doing",
	stateCategory: "DOING",
	isBlocked: false,
	staleness: { isStale: false, reasons: [] },
});

const answers = (sleRisk: () => Promise<unknown>) =>
	server.ask.mockImplementation((document) =>
		String(document).includes("sleRisk")
			? sleRisk()
			: Promise.resolve({
					unit: {
						flowMetricsOn: { itemsInProgress: [item(1), item(2)] },
					},
				}),
	);

const openSleRisk = async () => {
	const { result } = renderHook(() => useSleRiskTile(unit, january), {
		wrapper: surroundings(),
	});
	await actAndSettle(() => {});
	return result.current;
};

beforeEach(() => {
	notifyManager.setScheduler(queueMicrotask);
	vi.spyOn(console, "error").mockImplementation(() => {});
	server.ask.mockReset();
});

describe("The SLE risk tile", () => {
	it("rates the items at risk against the items in progress and the target", async () => {
		answers(async () => ({
			unit: { sleRisk: [{ referenceId: "ZEN-1", risk: 100 }] },
		}));

		const { header, body } = await openSleRisk();

		expect(header).toEqual(computeSleRiskRag(1, 2, sle, terms));
		expect(body).toMatchObject({ props: { atRisk: { count: 1 } } });
	});

	it("claims no number at risk when the risk cannot be loaded", async () => {
		answers(() => Promise.reject(new Error("The server said no.")));

		const { body } = await openSleRisk();

		expect(body).toHaveProperty("props.atRisk", undefined);
	});
});

describe("The tile of the Features before and after its first answer", () => {
	it("shows no number and no rating before it, and can be dimmed only after it", async () => {
		server.ask.mockImplementation(() => new Promise(() => {}));
		const waiting = renderHook(() => useFeaturesWorkedOnTile(unit, january), {
			wrapper: surroundings(),
		});
		await actAndSettle(() => {});

		expect(waiting.result.current.hasContentToDim).toBe(false);
		expect(waiting.result.current.header).toBeUndefined();
		expect(waiting.result.current.body).toBeFalsy();

		server.ask.mockImplementation(async () => ({
			unit: {
				flowMetricsOn: { featuresInProgress: { items: [], hiddenCount: 2 } },
				flowMetrics: { featuresWorkedOnComparison: null },
			},
		}));
		const answered = renderHook(() => useFeaturesWorkedOnTile(unit, january), {
			wrapper: surroundings(),
		});
		await actAndSettle(() => {});

		expect(answered.result.current.hasContentToDim).toBe(true);
	});
});
