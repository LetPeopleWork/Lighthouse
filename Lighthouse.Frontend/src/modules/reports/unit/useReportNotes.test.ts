import { describe, expect, it } from "vitest";
import { reportQueryKeyOf } from "./reportOwner";
import { reportNotesQueryKeyOf } from "./useReportNotes";

const aUnit = { level: 1, id: 7 };

describe("The cache entry of a report's notes", () => {
	it.each([
		["another report", aUnit, 15],
		["the same number on another level", { level: 2, id: 7 }, 14],
	])("is not shared with %s", (_, owner, reportId) => {
		expect(reportNotesQueryKeyOf(owner, reportId)).not.toEqual(
			reportNotesQueryKeyOf(aUnit, 14),
		);
	});

	it("lies below the entry of its report, so it is dropped with it", () => {
		const ofTheReport = reportQueryKeyOf(aUnit, 14);

		expect(
			reportNotesQueryKeyOf(aUnit, 14).slice(0, ofTheReport.length),
		).toEqual(ofTheReport);
	});
});
