import { describe, expect, it } from "vitest";
import type { ReportOwnerRole } from "../../models/Report";
import type { IReportCreationOptions } from "../../models/ReportsAcrossOwners";
import { templatesForOwnersOf } from "./reportTypes";

/** What the wizard for several units offers of a metrics report, by the levels a report may be created on. */
const aging = (settings: string[], columns: string[]) => ({
	key: "work-item-aging",
	settings,
	columns,
});

const onALeafUnit = [
	aging(["sleLine", "background"], ["name", "state", "sleRisk"]),
	{ key: "leaf-only-chart", settings: [], columns: [] },
];

const onAnUpperUnit = [
	aging(["sleLine", "percentileLines"], ["name", "state", "size"]),
	{ key: "feature-size-process-behaviour", settings: [], columns: [] },
];

const options: IReportCreationOptions = {
	today: "2026-10-02",
	minimumLengthDays: 14,
	templates: [
		{
			templateKey: "metrics",
			metricKeysByRole: { leaf: [], upper: [] },
			metrics: [],
			chartsByRole: { leaf: onALeafUnit, upper: onAnUpperUnit },
		},
	],
	owners: [],
};

const offeredOn = (...roles: ReportOwnerRole[]) =>
	templatesForOwnersOf(options, roles).templates[0].charts;

describe("the charts offered for several units", () => {
	it("are those every level has, with only the settings and columns both have", () => {
		expect(offeredOn("leaf", "upper")).toEqual([
			aging(["sleLine"], ["name", "state"]),
		]);
	});

	it.each<[ReportOwnerRole, typeof onALeafUnit]>([
		["leaf", onALeafUnit],
		["upper", onAnUpperUnit],
	])("are all a %s unit has where every unit is one", (role, everything) => {
		expect(offeredOn(role)).toEqual(everything);
	});

	it("break nothing where there is no level to create on", () => {
		expect(() => offeredOn()).not.toThrow();
		expect(offeredOn() ?? []).toEqual([]);
	});
});
