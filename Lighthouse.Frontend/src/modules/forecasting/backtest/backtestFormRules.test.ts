import dayjs from "dayjs";
import { describe, expect, it } from "vitest";
import {
	dateLimitsOf,
	isFormComplete,
	windowDaysInRange,
} from "./backtestFormRules";

const day = (iso: string) => dayjs(iso);
const shown = (limits: ReturnType<typeof dateLimitsOf>) =>
	Object.fromEntries(
		Object.entries(limits).map(([name, value]) => [
			name,
			value.format("YYYY-MM-DD"),
		]),
	);

describe("dateLimitsOf", () => {
	it("limits each picker by the days picked beside it", () => {
		const limits = dateLimitsOf(day("2026-06-30"), {
			startDate: day("2026-05-01T12:00"),
			endDate: day("2026-06-01T12:00"),
			historicalFixedStartDate: day("2026-02-01T12:00"),
			historicalFixedEndDate: day("2026-03-01T12:00"),
		});

		expect(shown(limits)).toEqual({
			startAtLeast: "2025-06-30",
			startAtMost: "2026-05-18",
			endAtLeast: "2026-05-15",
			endAtMost: "2026-06-30",
			historyStartAtMost: "2026-02-28",
			historyEndAtLeast: "2026-02-02",
			historyEndAtMost: "2026-04-30",
		});
	});

	it("falls back to the last year and the last two weeks while nothing is picked", () => {
		const limits = dateLimitsOf(day("2026-06-30"), {
			startDate: null,
			endDate: null,
			historicalFixedStartDate: null,
			historicalFixedEndDate: null,
		});

		expect(shown(limits)).toEqual({
			startAtLeast: "2025-06-30",
			startAtMost: "2026-06-16",
			endAtLeast: "2025-06-30",
			endAtMost: "2026-06-30",
			historyStartAtMost: "2025-06-30",
			historyEndAtLeast: "2025-06-30",
			historyEndAtMost: "2026-06-16",
		});
	});
});

describe("isFormComplete", () => {
	const picked = day("2026-05-01");
	const rolling = {
		startDate: picked,
		endDate: picked,
		historicalFixedStartDate: null,
		historicalFixedEndDate: null,
		historicalMode: "rolling" as const,
		historicalWindowDays: 30 as number | "",
	};
	const fixed = {
		...rolling,
		historicalMode: "dateRange" as const,
		historicalWindowDays: "" as const,
		historicalFixedStartDate: picked,
		historicalFixedEndDate: picked,
	};

	it.each([
		{ name: "both days and a window", form: rolling, complete: true },
		{ name: "both days and a history range", form: fixed, complete: true },
		{
			name: "no start",
			form: { ...rolling, startDate: null },
			complete: false,
		},
		{ name: "no end", form: { ...rolling, endDate: null }, complete: false },
		{
			name: "no window",
			form: { ...rolling, historicalWindowDays: "" as const },
			complete: false,
		},
		{
			name: "a window of no days",
			form: { ...rolling, historicalWindowDays: 0 },
			complete: false,
		},
		{
			name: "a window that is no number",
			form: { ...rolling, historicalWindowDays: Number.NaN },
			complete: false,
		},
		{
			name: "no history start",
			form: { ...fixed, historicalFixedStartDate: null },
			complete: false,
		},
		{
			name: "no history end",
			form: { ...fixed, historicalFixedEndDate: null },
			complete: false,
		},
	])("with $name is complete: $complete", ({ form, complete }) => {
		expect(isFormComplete(form)).toBe(complete);
	});
});

describe("windowDaysInRange", () => {
	it.each([
		{ typed: 30, kept: 30 },
		{ typed: 0, kept: 1 },
		{ typed: 400, kept: 365 },
		{ typed: "" as const, kept: null },
		{ typed: Number.NaN, kept: null },
	])("keeps '$typed' as $kept", ({ typed, kept }) => {
		expect(windowDaysInRange(typed)).toBe(kept);
	});
});
