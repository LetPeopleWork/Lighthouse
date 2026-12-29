import { describe, expect, it } from "vitest";
import type { IMetricsReport } from "../../models/Report";
import { printableReport } from "./printableReport";

const aMetricsReport: IMetricsReport = {
	id: 5,
	name: "Are we predictable?",
	templateKey: "metrics",
	ownerLevel: 1,
	ownerId: 7,
	createdOn: "2026-10-02",
	concurrencyToken: "1",
	notesInPdf: "NONE",
	metrics: { daysBack: 1, from: "2026-10-02", to: "2026-10-02", sections: [] },
};

describe("printing a report by its address", () => {
	it("is refused for a metrics report, which has no printed form", () => {
		expect(() => printableReport(aMetricsReport)).toThrow(
			"The report cannot be printed.",
		);
	});
});
