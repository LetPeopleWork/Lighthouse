import { describe, expect, it } from "vitest";
import type { IWithinSleInfo } from "../../../models/Metrics/WithinSleInfo";
import {
	getFetchRequirementsForWidget,
	getTrendPolicy,
} from "./categoryMetadata";
import { computeWithinSleRag } from "./ragRulesTimeAndAge";
import type { RagTerms } from "./ragTypes";

const terms: RagTerms = {
	workItem: "Item",
	workItems: "Items",
	feature: "Feature",
	features: "Features",
	cycleTime: "Cycle Time",
	throughput: "Throughput",
	wip: "WIP",
	workItemAge: "Work Item Age",
	blocked: "Blocked",
	sle: "Target Time",
};

describe("Within SLE tip once the answer is in", () => {
	it("names the minimum when too few closed to judge", () => {
		const tooFew = {
			verdict: "TooFew",
			closedCount: 2,
			withinCount: 1,
			minimumClosed: 6,
		} as IWithinSleInfo;

		expect(computeWithinSleRag(tooFew, terms).tipText).toBe(
			"Too few closed Items to judge; at least 6 are needed.",
		);
	});

	it("states the share, the SLE days and the target when measured", () => {
		const measured = {
			verdict: "Measured",
			closedCount: 10,
			withinCount: 8,
			sharePercent: 80,
			slePercentile: 70,
			sleDays: 12,
		} as IWithinSleInfo;

		expect(computeWithinSleRag(measured, terms).tipText).toBe(
			"80% of closed Items finished within 12 days or less, against a target of 70%.",
		);
	});
});

describe("Within SLE Over Time metadata", () => {
	it("draws no trend arrow and fetches nothing through the shared metrics data", () => {
		expect(getTrendPolicy("withinSleOverTime")).toBe("none");
		expect(getFetchRequirementsForWidget("withinSleOverTime")).toEqual([]);
	});
});
