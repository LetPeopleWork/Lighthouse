import { describe, expect, it, vi } from "vitest";
import { aRefusal } from "../../../../tests/ReportsTestKit";
import { NO_LONGER_EXISTS } from "../wizard/reportRefusalCopy";
import { failureLookOf } from "./printFailureLook";
import {
	PART_OF_THE_PAGE_COULD_NOT_BE_LOADED,
	THE_REPORT_COULD_NOT_BE_LOADED,
} from "./usePrintOnce";

const NO_ERRORS = { ofTheReport: null, ofTheNotes: null };

const askAgain = { forTheReport: vi.fn(), forTheFailedPart: vi.fn() };

describe("What a page that cannot be printed says", () => {
	it("says the report could not be loaded, and Retry reads the report again", () => {
		expect(failureLookOf("failedRetryable", NO_ERRORS, askAgain, [])).toEqual({
			message: THE_REPORT_COULD_NOT_BE_LOADED,
			retry: askAgain.forTheReport,
		});
	});

	it("says part of the page could not be loaded, and Retry asks for that part again", () => {
		expect(failureLookOf("failedPart", NO_ERRORS, askAgain, [])).toEqual({
			message: PART_OF_THE_PAGE_COULD_NOT_BE_LOADED,
			retry: askAgain.forTheFailedPart,
		});
	});

	it.each([
		[["Work Distribution"], "Work Distribution"],
		[
			["Work Distribution", "Work Item Aging", "Work Distribution"],
			"Work Distribution and Work Item Aging",
		],
		[["A", "B", "C"], "A, B, and C"],
	])(
		"names the sections %j that could not be loaded, each once",
		(failedSections, named) => {
			expect(
				failureLookOf("failedPart", NO_ERRORS, askAgain, failedSections),
			).toEqual({
				message: `${named} could not be loaded, so no PDF was made.`,
				retry: askAgain.forTheFailedPart,
			});
		},
	);

	it.each([
		["the report is gone", aRefusal(404, "not-found"), NO_LONGER_EXISTS],
		[
			"a newer version made it",
			aRefusal(422, "template-not-supported"),
			"This report was made by a newer version of Lighthouse and can't be shown here.",
		],
		[
			"the refusal has no sentence of its own",
			aRefusal(422, "then-too-short"),
			THE_REPORT_COULD_NOT_BE_LOADED,
		],
	])("offers no Retry when %s", (_why, error, message) => {
		expect(
			failureLookOf(
				"failedFinal",
				{ ofTheReport: error, ofTheNotes: null },
				askAgain,
				[],
			),
		).toEqual({ message });
	});

	it("gives the reason the notes could not be read, unless the report has one of its own", () => {
		const gone = aRefusal(404, "not-found");
		const madeByANewerVersion = aRefusal(422, "template-not-supported");

		expect(
			failureLookOf(
				"failedFinal",
				{ ofTheReport: null, ofTheNotes: gone },
				askAgain,
				[],
			),
		).toEqual({ message: NO_LONGER_EXISTS });
		expect(
			failureLookOf(
				"failedFinal",
				{ ofTheReport: gone, ofTheNotes: madeByANewerVersion },
				askAgain,
				[],
			),
		).toEqual({ message: NO_LONGER_EXISTS });
	});

	it.each(["preparing", "ready"] as const)(
		"says nothing while the page is %s",
		(state) => {
			expect(failureLookOf(state, NO_ERRORS, askAgain, [])).toEqual({});
		},
	);
});
