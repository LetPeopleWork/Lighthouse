import { describe, expect, it } from "vitest";
import {
	aDraftWith,
	withRepeatingSections,
} from "../../../../../tests/SectionsOfAMadeUpType";
import type { IReportTemplates } from "../../../models/Report";
import { sectionsStepOf } from "./sectionsStepOf";

describe("the Sections step of a type", () => {
	it("is complete when the name of the report is made of the instance's words", () => {
		const templates: IReportTemplates = {
			today: "2026-10-02",
			earliestStart: null,
			minimumLengthDays: 14,
			templates: [],
		};
		const step = sectionsStepOf({
			...withRepeatingSections,
			nameOf: (_, { getTerm }) => getTerm("throughput"),
		});

		expect(step.isComplete(aDraftWith("guide"), templates)).toBe(true);
	});
});
