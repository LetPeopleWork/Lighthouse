import { describe, expect, it } from "vitest";
import type { IWorkItem } from "../../../models/WorkItem";
import { shownPopulation } from "./shownPopulation";

const items = (...names: string[]) =>
	names.map((name) => ({ name })) as IWorkItem[];
const closed = items("closed");
const toReview = { id: 4, name: "To Review", endState: "Review" };
const inReview = { definitionId: 4, items: items("in review") };

describe("shownPopulation", () => {
	it.each([
		["the default Cycle Time is chosen", null, closed, null],
		[
			"the first answer is on its way",
			{ answer: null, status: "loading" },
			closed,
			null,
		],
		[
			"the next answer is on its way",
			{ answer: inReview, status: "loading" },
			inReview.items,
			4,
		],
		[
			"the answer cannot be loaded",
			{ answer: inReview, status: "error" },
			[],
			null,
		],
		[
			"the chosen Cycle Time is no longer offered",
			{ answer: { ...inReview, definitionId: 9 }, status: "ready" },
			closed,
			null,
		],
	] as const)("while %s", (_, named, shown, measuredBy) => {
		const population = shownPopulation(closed, [toReview], named);

		expect(population.items).toEqual(shown);
		expect(population.measure.definitionId).toBe(measuredBy);
	});
});
