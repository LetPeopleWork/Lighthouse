import { describe, expect, it } from "vitest";
import { bundleLookOf, keyOf } from "./bundleLook";
import type { PrintPageLook } from "./printPageLook";

const reports = [1, 2, 3].map((id) => ({
	owner: { level: 1, id },
	reportId: 7,
}));

const looksOf = (...looks: PrintPageLook[]) =>
	Object.fromEntries(looks.map((look, index) => [keyOf(reports[index]), look]));

const ready: PrintPageLook = {
	state: "ready",
	failure: { retry: false, failedSections: [] },
	sectionCount: 2,
};
const failedOn = (...failedSections: string[]): PrintPageLook => ({
	state: "failedPart",
	failure: { message: "one report's own words", retry: true, failedSections },
	sectionCount: 3,
});

describe("What a PDF of several reports says", () => {
	it("names the charts that failed in any of them, in print order", () => {
		const look = bundleLookOf(
			reports,
			looksOf(failedOn("Throughput"), ready, failedOn("Blocked Over Time")),
		);

		expect(look).toMatchObject({
			state: "failedPart",
			failure: {
				message:
					"Throughput and Blocked Over Time could not be loaded, so no PDF was made.",
				retry: true,
			},
		});
	});

	it("keeps the words of the report that failed on something else than a chart", () => {
		const { failure } = bundleLookOf(
			reports,
			looksOf(ready, failedOn(), ready),
		);

		expect(failure.message).toBe("one report's own words");
	});

	it.each([
		["could not be read", "failedRetryable"],
		["no longer exists", "failedFinal"],
	] as const)("names the report that %s before any chart", (_why, state) => {
		const { failure } = bundleLookOf(
			reports,
			looksOf(failedOn("Throughput"), ready, {
				state,
				failure: { message: "the report's words", retry: true },
				sectionCount: 0,
			}),
		);

		expect(failure).toMatchObject({
			message: "the report's words",
			failedReports: [reports[2]],
		});
	});

	it("counts the sections of all reports, also while one has not told yet", () => {
		expect(bundleLookOf(reports, looksOf(ready, failedOn("A")))).toMatchObject({
			state: "preparing",
			sectionCount: 5,
		});
	});
});
