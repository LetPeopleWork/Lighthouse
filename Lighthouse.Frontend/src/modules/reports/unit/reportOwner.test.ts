import { describe, expect, it } from "vitest";
import type { IReportOwner } from "../models/Report";
import { reportWindowPresetsFor } from "./panels/reportWindowPresets";
import {
	ownerOfReport,
	ownerPathOf,
	ownerReportQueryKeysOf,
	printedNotesQueryKeyOf,
	reportNotesQueryKeyOf,
	reportPathOf,
	reportQueryKeyOf,
	reportsPathOf,
	reportsQueryKeyOf,
	roleOfOwner,
} from "./reportOwner";

const team: IReportOwner = { level: 1, id: 7 };
const unitRightAboveTheTeams: IReportOwner = { level: 2, id: 7 };
const unitTwoLevelsAboveTheTeams: IReportOwner = { level: 3, id: 8 };
const sameNumberOnTheLevelBelow: IReportOwner = { level: 2, id: 8 };

describe("a report's owner", () => {
	it("is read from a listed report by its level and number", () => {
		expect(ownerOfReport({ ownerLevel: 3, ownerId: 8 })).toEqual(
			unitTwoLevelsAboveTheTeams,
		);
	});

	it.each([
		[team, "/levels/1/units/7"],
		[unitRightAboveTheTeams, "/levels/2/units/7"],
		[unitTwoLevelsAboveTheTeams, "/levels/3/units/8"],
	])("has its pages under %j at %s", (owner, path) => {
		expect(ownerPathOf(owner)).toBe(path);
		expect(reportsPathOf(owner)).toBe(`${path}/reports`);
		expect(reportPathOf(owner, 14)).toBe(`${path}/reports/14`);
	});

	it("keeps the reports of units with the same number on different levels apart", () => {
		expect(reportsQueryKeyOf(unitTwoLevelsAboveTheTeams)).not.toEqual(
			reportsQueryKeyOf(sameNumberOnTheLevelBelow),
		);
		expect(ownerReportQueryKeysOf(unitTwoLevelsAboveTheTeams)).not.toEqual(
			ownerReportQueryKeysOf(sameNumberOnTheLevelBelow),
		);
		expect(reportQueryKeyOf(unitTwoLevelsAboveTheTeams, 14)).not.toEqual(
			reportQueryKeyOf(sameNumberOnTheLevelBelow, 14),
		);
	});

	it.each([
		[team, "leaf", [30, 90]],
		[unitRightAboveTheTeams, "upper", [90, 180]],
		[unitTwoLevelsAboveTheTeams, "upper", [90, 180]],
	])(
		"%j is a %s unit and offers its own window presets",
		(owner, role, presets) => {
			expect(roleOfOwner(owner)).toBe(role);
			expect(reportWindowPresetsFor(owner)).toEqual(presets);
		},
	);
});

describe("the cache entry of a report's notes", () => {
	it.each([
		["another report", team, 15],
		["the same number on another level", unitRightAboveTheTeams, 14],
	])("is not shared with %s", (_, owner, reportId) => {
		expect(reportNotesQueryKeyOf(owner, reportId)).not.toEqual(
			reportNotesQueryKeyOf(team, 14),
		);
	});

	it.each([
		["another report", team, 15],
		["the same number on another level", unitRightAboveTheTeams, 14],
		["another unit", { level: 1, id: 8 }, 14],
	])("is not shared with %s in a PDF either", (_, owner, reportId) => {
		expect(printedNotesQueryKeyOf(owner, reportId)).not.toEqual(
			printedNotesQueryKeyOf(team, 14),
		);
	});

	it("lies below the entry of its report, so it is dropped with it", () => {
		const ofTheReport = reportQueryKeyOf(team, 14);

		expect(
			reportNotesQueryKeyOf(team, 14).slice(0, ofTheReport.length),
		).toEqual(ofTheReport);
	});
});
