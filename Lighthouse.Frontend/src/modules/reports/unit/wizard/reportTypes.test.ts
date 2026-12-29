import { describe, expect, it } from "vitest";
import { anOfferedMetric } from "../../../../tests/ReportsTestKit";
import type { IReportTemplates } from "../../models/Report";
import {
	isEditable,
	isExportable,
	reportTypes,
	reportTypeTitleOf,
	templatesForOwnersOf,
} from "./reportTypes";
import {
	newThenAndNowDraft,
	type ThenAndNowDraft,
} from "./thenAndNow/thenAndNowDraft";

const templates: IReportTemplates = {
	today: "2026-10-02",
	earliestStart: null,
	minimumLengthDays: 14,
	templates: [
		{
			templateKey: "then-and-now",
			metrics: [anOfferedMetric("cycle-time"), anOfferedMetric("arrivals")],
		},
	],
};

const thenAndNow = reportTypes["then-and-now"];

const [thenStep, sectionsStep] = thenAndNow.steps;

const NO_NUMBER = { id: "cycle-time", metricSettings: { numbers: [] } };

const ARRIVALS_WITH_A_NUMBER = {
	id: "arrivals",
	metricSettings: { numbers: ["total"] },
};

const draftWith = (changes: Partial<ThenAndNowDraft>): ThenAndNowDraft => ({
	...newThenAndNowDraft(),
	...changes,
});

describe("the Then & Now report type", () => {
	it("adds the Then and Sections steps, in that order, and asks nothing about Now", () => {
		expect(thenAndNow.steps.map((step) => step.label)).toEqual([
			"Then",
			"Sections",
		]);
	});

	it("completes Then once it names a day and an accepted number of days", () => {
		expect(thenStep.isComplete(draftWith({}), templates)).toBe(true);
	});

	it.each([
		["its end is no day", { thenEnd: "not a day" }],
		["its length is no number of days", { thenLength: "" }],
		["the server would refuse it", { thenLength: "13" }],
	])("leaves Then incomplete while %s", (_, changes) => {
		expect(thenStep.isComplete(draftWith(changes), templates)).toBe(false);
	});

	it.each([
		["a name and sections", {}, true],
		["a name of blanks", { name: "   " }, false],
		["no section", { shownMetricKeys: [] }, false],
		["a shown metric without a number", { sections: [NO_NUMBER] }, false],
		[
			"a metric without a number that is not shown",
			{
				sections: [NO_NUMBER, ARRIVALS_WITH_A_NUMBER],
				shownMetricKeys: ["arrivals" as const],
			},
			true,
		],
	])("completes Sections with %s: %j", (_, changes, expected) => {
		expect(sectionsStep.isComplete(draftWith(changes), templates)).toBe(
			expected,
		);
	});
});

describe("templatesForOwnersOf", () => {
	it("offers the metrics any kind of unit offers, in the server's order, and none that no unit does", () => {
		const cycleTime = anOfferedMetric("cycle-time");
		const throughput = anOfferedMetric("throughput");
		const wip = anOfferedMetric("wip");

		const forOwners = templatesForOwnersOf({
			today: "2026-10-02",
			minimumLengthDays: 14,
			templates: [
				{
					templateKey: "then-and-now",
					metricKeysByRole: { leaf: ["wip"], upper: ["cycle-time"] },
					metrics: [cycleTime, throughput, wip],
				},
			],
			owners: [],
		});

		expect(forOwners.templates).toEqual([
			{ templateKey: "then-and-now", metrics: [cycleTime, wip] },
		]);
	});
});

describe("reportTypeTitleOf", () => {
	it.each([
		["then-and-now", "Then & Now"],
		["a-type-from-a-later-version", undefined],
	])("names %j as %j", (templateKey, expected) => {
		expect(reportTypeTitleOf(templateKey)).toBe(expected);
	});
});

describe("what can be done with a report of a type", () => {
	it.each([
		["then-and-now", { editable: true, exportable: true }],
		["metrics", { editable: true, exportable: false }],
		["a-type-from-a-later-version", { editable: false, exportable: false }],
	])("is for %j: %j", (templateKey, expected) => {
		expect({
			editable: isEditable(templateKey),
			exportable: isExportable(templateKey),
		}).toEqual(expected);
	});
});
