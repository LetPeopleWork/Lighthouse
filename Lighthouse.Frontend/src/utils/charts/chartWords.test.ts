import { describe, expect, it } from "vitest";
import { TERMINOLOGY_KEYS } from "../../models/TerminologyKeys";
import { chartWordsOf } from "./chartWords";

const renamed: Record<string, string> = {
	[TERMINOLOGY_KEYS.WORK_ITEM]: "Ticket",
	[TERMINOLOGY_KEYS.BLOCKED]: "Stuck",
	[TERMINOLOGY_KEYS.CYCLE_TIME]: "Lead Time",
	[TERMINOLOGY_KEYS.THROUGHPUT]: "Output",
	[TERMINOLOGY_KEYS.WORK_IN_PROGRESS]: "Open Work",
	[TERMINOLOGY_KEYS.WORK_ITEM_AGE]: "Ticket Age",
};

describe("The names of the charts where the organisation has renamed its terms", () => {
	const words = chartWordsOf({
		getTerm: (key) => renamed[key] ?? key,
		itemsWord: "Tickets",
		sizeTitle: "Themes Size",
	});

	it.each([
		["aging", "Ticket Aging"],
		["totalWorkItemAgeOverTime", "Tickets Total Ticket Age Over Time"],
		["stacked", "Simplified Cumulative Flow Diagram"],
		["blockedCountHistory", "Stuck Over Time"],
		["estimationVsCycleTime", "Estimation vs. Lead Time"],
		["throughputPbc", "Output Process Behaviour Chart"],
		["arrivalsPbc", "Arrivals Process Behaviour Chart"],
		["wipPbc", "Open Work Process Behaviour Chart"],
		["totalWorkItemAgePbc", "Total Ticket Age Process Behaviour Chart"],
		["cycleTimePbc", "Lead Time Process Behaviour Chart"],
		["featureSizePbc", "Themes Size Process Behaviour Chart"],
	] as const)("calls %s %s everywhere", (chart, name) => {
		expect(words[chart]).toEqual({ name });
	});

	it("titles the Cycle Times on the Metrics tab with less than their name", () => {
		expect(words.cycleScatter).toEqual({
			name: "Lead Time Scatterplot",
			heading: "Lead Time",
		});
	});
});
