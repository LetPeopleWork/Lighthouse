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
	it("prints the report where its Type can be made into a PDF", () => {
		expect(printableReport(aMetricsReport)).toBe(aMetricsReport);
	});

	it("is refused for a Type this version does not know", () => {
		const ofALaterVersion = {
			...aMetricsReport,
			templateKey: "a-type-from-a-later-version",
		} as unknown as IMetricsReport;

		expect(() => printableReport(ofALaterVersion)).toThrow(
			"The report cannot be printed.",
		);
	});
});
