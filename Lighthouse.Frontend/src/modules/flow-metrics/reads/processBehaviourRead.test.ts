import { describe, expect, it } from "vitest";
import { chartDataOf } from "./processBehaviourRead";

type Answered = Parameters<typeof chartDataOf>[0];

const answered = (words: {
	status?: string;
	xAxisKind?: string;
	cause?: string;
}) =>
	({
		status: words.status ?? "READY",
		statusReason: "",
		xAxisKind: words.xAxisKind ?? "DATE",
		average: 2,
		upperNaturalProcessLimit: 5,
		lowerNaturalProcessLimit: 0,
		baselineConfigured: true,
		points: [
			{
				xValue: "2026-01-01",
				yValue: 3,
				specialCauses: [words.cause ?? "NONE"],
				itemIds: [1],
				isBlackout: false,
			},
		],
	}) as unknown as Answered;

describe("The words of a process behaviour answer", () => {
	it.each([
		["BASELINE_MISSING", "BaselineMissing"],
		["BASELINE_INVALID", "BaselineInvalid"],
		["INSUFFICIENT_DATA", "InsufficientData"],
		["READY", "Ready"],
	])("read the status %s as %s", (status, read) => {
		expect(chartDataOf(answered({ status })).status).toBe(read);
	});

	it.each([
		["DATE", "Date"],
		["DATE_TIME", "DateTime"],
	])("read the axis %s as %s", (xAxisKind, read) => {
		expect(chartDataOf(answered({ xAxisKind })).xAxisKind).toBe(read);
	});

	it.each([
		["NONE", "None"],
		["LARGE_CHANGE", "LargeChange"],
		["MODERATE_CHANGE", "ModerateChange"],
		["MODERATE_SHIFT", "ModerateShift"],
		["SMALL_SHIFT", "SmallShift"],
	])("read the signal %s as %s", (cause, read) => {
		const [point] = chartDataOf(answered({ cause })).dataPoints;

		expect(point.specialCauses).toEqual([read]);
	});

	it("refuse a word the page was not built for, rather than draw it as something else", () => {
		expect(() => chartDataOf(answered({ cause: "SLOW_DRIFT" }))).toThrow(
			"SLOW_DRIFT",
		);
	});
});
