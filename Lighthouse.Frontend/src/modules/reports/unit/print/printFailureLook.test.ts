import { describe, expect, it, vi } from "vitest";
import { aRefusal } from "../../../../tests/ReportsTestKit";
import { NO_LONGER_EXISTS } from "../wizard/reportRefusalCopy";
import { failureLookOf } from "./printFailureLook";
import {
	PART_OF_THE_PAGE_COULD_NOT_BE_LOADED,
	THE_REPORT_COULD_NOT_BE_LOADED,
} from "./usePrintOnce";

const askAgain = { forTheReport: vi.fn(), forTheFailedPart: vi.fn() };

describe("What a page that cannot be printed says", () => {
	it("says the report could not be loaded, and Retry reads the report again", () => {
		expect(failureLookOf("failedRetryable", null, askAgain)).toEqual({
			message: THE_REPORT_COULD_NOT_BE_LOADED,
			retry: askAgain.forTheReport,
		});
	});

	it("says part of the page could not be loaded, and Retry asks for that part again", () => {
		expect(failureLookOf("failedPart", null, askAgain)).toEqual({
			message: PART_OF_THE_PAGE_COULD_NOT_BE_LOADED,
			retry: askAgain.forTheFailedPart,
		});
	});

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
		expect(failureLookOf("failedFinal", error, askAgain)).toEqual({ message });
	});

	it.each(["preparing", "ready"] as const)(
		"says nothing while the page is %s",
		(state) => {
			expect(failureLookOf(state, null, askAgain)).toEqual({});
		},
	);
});
