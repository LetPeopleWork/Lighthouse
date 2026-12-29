import * as fc from "fast-check";
import { describe, expect, it } from "vitest";
import type { PrintLoadState } from "./printLoadState";
import type { PrintPageInputs } from "./printPageInputs";
import { type PrintPageState, printPageStateOf } from "./printPageState";

/**
 * A report made of sections, each asking for its own answer, is printed only once every section has its answer. A failed one is
 * told once no other is on its way, so the reader hears of all of them at once, and one still on its way when time runs out has
 * failed too. Held by the one function that decides what the print page shows, for any number of sections in any order.
 */
const everythingElseIn: Omit<PrintPageInputs, "sections"> = {
	fetchedAt: 1_500,
	mountedAt: 1_000,
	reportError: null,
	notes: { wanted: false, fetchedAt: null, error: null, fetching: false },
	ownerName: "Checkout",
	ownerError: null,
	termsLoading: false,
	termsError: null,
	fonts: "loaded",
	mark: "loaded",
};

const stateWith = (states: readonly PrintLoadState[], timedOut: boolean) => {
	const inputs = {
		...everythingElseIn,
		sections: states.map((state, index) => ({
			title: `Chart ${index + 1}`,
			state,
		})),
		timedOut,
	};
	return printPageStateOf(inputs);
};

const none = fc.constant(0);
const some = fc.integer({ min: 1, max: 10 });

const sectionsWith = (
	onTheirWay: fc.Arbitrary<number>,
	failed: fc.Arbitrary<number>,
) =>
	fc
		.tuple(fc.integer({ min: 0, max: 10 }), onTheirWay, failed)
		.chain(([loaded, pending, broken]) => {
			const states: PrintLoadState[] = [
				...Array<PrintLoadState>(loaded).fill("loaded"),
				...Array<PrintLoadState>(pending).fill("pending"),
				...Array<PrintLoadState>(broken).fill("failed"),
			];
			return fc.shuffledSubarray(states, { minLength: states.length });
		});

describe("A report made of sections", () => {
	it.each<
		[
			string,
			fc.Arbitrary<PrintLoadState[]>,
			{ inTime: PrintPageState; tooLate: PrintPageState },
		]
	>([
		[
			"is ready without any section, as a report of another type is",
			fc.constant([]),
			{ inTime: "ready", tooLate: "ready" },
		],
		[
			"is ready when every section is loaded, even if time ran out meanwhile",
			sectionsWith(none, none),
			{ inTime: "ready", tooLate: "ready" },
		],
		[
			"waits for the sections on their way, and has failed when they are not in in time",
			sectionsWith(some, none),
			{ inTime: "preparing", tooLate: "failedPart" },
		],
		[
			"has failed once a section failed and no other is on its way",
			sectionsWith(none, some),
			{ inTime: "failedPart", tooLate: "failedPart" },
		],
		[
			"does not tell a failed section while another is on its way, until time runs out",
			sectionsWith(some, some),
			{ inTime: "preparing", tooLate: "failedPart" },
		],
	])("%s", async (_promise, sections, expected) => {
		await fc.assert(
			fc.property(sections, (states) => {
				expect({
					inTime: stateWith(states, false),
					tooLate: stateWith(states, true),
				}).toEqual(expected);
			}),
		);
	});
});
