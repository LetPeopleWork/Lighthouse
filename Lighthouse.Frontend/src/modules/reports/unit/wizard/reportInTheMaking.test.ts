import { describe, expect, it } from "vitest";
import type { IMetricsReport } from "../../models/Report";
import { reportBeingChanged } from "./reportInTheMaking";

const theStoredReport: IMetricsReport = {
	templateKey: "metrics",
	id: 5,
	name: "Flow review",
	ownerLevel: 1,
	ownerId: 7,
	createdOn: "2026-09-01",
	concurrencyToken: "token-1",
	notesInPdf: "NONE",
	metrics: {
		daysBack: 45,
		from: "2026-08-19",
		to: "2026-10-02",
		sections: [{ id: "s1", chart: "throughput" }],
	},
};

describe("a metrics report being changed", () => {
	// A frozen step counts as complete, so wrong days or an empty name could be saved.
	it("has no frozen step, neither its days nor its sections", () => {
		const report = reportBeingChanged(theStoredReport);

		expect(
			report.stepLabels.map((label, position) => [
				label,
				report.stepAt(position)?.frozenOnEdit,
			]),
		).toEqual([
			["Start", false],
			["Sections", false],
		]);
	});
});
