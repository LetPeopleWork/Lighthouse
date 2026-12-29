import { readFileSync } from "node:fs";
import { dirname, resolve } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";
import { aRefusal } from "../../../../tests/ReportsTestKit";
import type { PrintLoadState } from "./printLoadState";
import type { PrintNotesRead, PrintPageInputs } from "./printPageInputs";
import {
	failedSectionsOf,
	type PrintPageState,
	printPageStateOf,
} from "./printPageState";

/**
 * What the print page shows is decided from what it has, and from nothing else. It is ready only when a report
 * answer that arrived after the page opened, the owner's name, the instance's terms, the fonts and the Lighthouse mark are all in. A
 * report that no longer exists or was made by a newer version is a failure nothing can mend; any other failure of the
 * report read can be tried again, and so can a page whose report was read but whose owner's name, terms, fonts or mark were
 * not, which says so in its own words. An answer the page was already holding when it opened is never enough.
 */

const OPENED = 1_000;

const everythingIn: PrintPageInputs = {
	fetchedAt: OPENED + 500,
	mountedAt: OPENED,
	reportError: null,
	notes: { wanted: false, fetchedAt: null, error: null, fetching: false },
	ownerName: "Lightspeed",
	ownerError: null,
	termsLoading: false,
	termsError: null,
	fonts: "loaded",
	mark: "loaded",
	sections: [],
};

describe("the print page's state", () => {
	it.each<[string, Partial<PrintPageInputs>, PrintPageState]>([
		["everything is in", {}, "ready"],
		[
			"everything is in and the report is being read again",
			{ reportFetching: true },
			"ready",
		],
		[
			"the report read failed and nothing is reading it again",
			{ reportError: new Error("the network dropped"), reportFetching: false },
			"failedRetryable",
		],
		[
			"the answer arrived the moment the page opened",
			{ fetchedAt: OPENED },
			"ready",
		],
		["there is no answer yet", { fetchedAt: null }, "preparing"],
		[
			"the only answer is from before the page opened",
			{ fetchedAt: OPENED - 1 },
			"preparing",
		],
		["the owner's name has not arrived", { ownerName: null }, "preparing"],
		["the terms are still loading", { termsLoading: true }, "preparing"],
		["the fonts are still being asked for", { fonts: "pending" }, "preparing"],
		["a font could not be loaded", { fonts: "failed" }, "failedPart"],
		[
			"the Lighthouse mark is still on its way",
			{ mark: "pending" },
			"preparing",
		],
		[
			"the Lighthouse mark could not be loaded",
			{ mark: "failed" },
			"failedPart",
		],
		[
			"the report read failed, though an answer is held",
			{ reportError: new Error("the network dropped") },
			"failedRetryable",
		],
		[
			"the report read was refused for another reason",
			{ reportError: aRefusal(500, "unexpected") },
			"failedRetryable",
		],
		[
			"the owner's name could not be read",
			{ ownerError: new Error("the network dropped") },
			"failedPart",
		],
		[
			"the terms could not be read",
			{ termsError: new Error("the network dropped") },
			"failedPart",
		],
		[
			"the report read failed and a font failed too",
			{ reportError: new Error("the network dropped"), fonts: "failed" },
			"failedRetryable",
		],
		[
			"the report no longer exists, though an answer is held",
			{ reportError: aRefusal(404, "not-found") },
			"failedFinal",
		],
		[
			"a newer version made the report, though an answer is held",
			{ reportError: aRefusal(422, "template-not-supported") },
			"failedFinal",
		],
		[
			"the report no longer exists and a font failed too",
			{ reportError: aRefusal(404, "not-found"), fonts: "failed" },
			"failedFinal",
		],
	])("decides the state when %s", (_when, change, expected) => {
		expect(printPageStateOf({ ...everythingIn, ...change })).toBe(expected);
	});

	// A failed read stays in hand while Retry asks again; what the page has then is an answer on its way, not a failure.
	it.each<[string, Partial<PrintPageInputs>, PrintPageState]>([
		[
			"Retry is reading the report again after its read failed, though an answer is held",
			{ reportError: new Error("the network dropped"), reportFetching: true },
			"preparing",
		],
		[
			"Retry is reading the report again after it was refused for another reason",
			{ reportError: aRefusal(500, "unexpected"), reportFetching: true },
			"preparing",
		],
	])(`decides the state when %s`, (_when, change, expected) => {
		expect(printPageStateOf({ ...everythingIn, ...change })).toBe(expected);
	});

	// The hidden frame gives up after 30 seconds, so its spinner never turns forever; the sentence follows what was
	// still missing, and a failure already decided stays as it was.
	it.each<
		[
			string,
			Partial<PrintPageInputs> & { readonly timedOut: boolean },
			PrintPageState,
		]
	>([
		[
			"time ran out before any fresh answer arrived",
			{ fetchedAt: null, timedOut: true },
			"failedRetryable",
		],
		[
			"time ran out holding only an answer from before the page opened",
			{ fetchedAt: OPENED - 1, timedOut: true },
			"failedRetryable",
		],
		[
			"time ran out while Retry was reading the report again",
			{
				reportError: new Error("the network dropped"),
				reportFetching: true,
				timedOut: true,
			},
			"failedRetryable",
		],
		[
			"time ran out with the report in and the fonts still being asked for",
			{ fonts: "pending", timedOut: true },
			"failedPart",
		],
		[
			"time ran out with the report in and the owner's name on its way",
			{ ownerName: null, timedOut: true },
			"failedPart",
		],
		[
			"time ran out after the report was found to be gone",
			{ reportError: aRefusal(404, "not-found"), timedOut: true },
			"failedFinal",
		],
		["everything was in when time ran out", { timedOut: true }, "ready"],
	])(`decides the state when %s`, (_when, change, expected) => {
		expect(printPageStateOf({ ...everythingIn, ...change })).toBe(expected);
	});

	// Notes that should be printed are part of the report: without the ones of now there is no PDF, and a report whose
	// notes nobody wants printed takes no notice of them.
	it.each<
		[string, Partial<PrintNotesRead>, Partial<PrintPageInputs>, PrintPageState]
	>([
		["are in", {}, {}, "ready"],
		["have not arrived", { fetchedAt: null, fetching: true }, {}, "preparing"],
		[
			"are only those from before the page opened",
			{ fetchedAt: OPENED - 1, fetching: true },
			{},
			"preparing",
		],
		[
			"could not be read again, though the ones of now are held",
			{ error: new Error("the network dropped") },
			{},
			"failedRetryable",
		],
		[
			"are being read again after a failure",
			{
				fetchedAt: null,
				error: new Error("the network dropped"),
				fetching: true,
			},
			{},
			"preparing",
		],
		[
			"were still being read again when time ran out",
			{ error: new Error("the network dropped"), fetching: true },
			{ timedOut: true },
			"failedRetryable",
		],
		[
			"had not arrived when time ran out",
			{ fetchedAt: null, fetching: true },
			{ timedOut: true },
			"failedRetryable",
		],
		[
			"had not arrived when time ran out, and a font failed too",
			{ fetchedAt: null, fetching: true },
			{ timedOut: true, fonts: "failed" },
			"failedRetryable",
		],
		[
			"were in when time ran out and the fonts were not",
			{},
			{ timedOut: true, fonts: "pending" },
			"failedPart",
		],
		[
			"are gone with their report",
			{ error: aRefusal(404, "not-found") },
			{},
			"failedFinal",
		],
		[
			"are gone, but reading the report failed first",
			{ error: aRefusal(404, "not-found") },
			{ reportError: new Error("the network dropped") },
			"failedRetryable",
		],
		[
			"are not to be printed, whatever became of them",
			{
				wanted: false,
				fetchedAt: null,
				error: aRefusal(404, "not-found"),
			},
			{ timedOut: true },
			"ready",
		],
	])(
		"decides the state when the notes %s",
		(_when, notes, change, expected) => {
			expect(
				printPageStateOf({
					...everythingIn,
					...change,
					notes: {
						wanted: true,
						fetchedAt: OPENED + 800,
						error: null,
						fetching: false,
						...notes,
					},
				}),
			).toBe(expected);
		},
	);

	// Every combination of the five inputs without a failure: ready exactly when all five are in, else preparing.
	it("is ready exactly when all five inputs are in, and preparing otherwise", () => {
		const answers = [null, OPENED - 1, OPENED, OPENED + 1];
		const owners = [null, "Lightspeed"];
		const termsLoading = [true, false];
		const loads: PrintLoadState[] = ["pending", "loaded"];
		let combinations = 0;

		for (const fetchedAt of answers)
			for (const ownerName of owners)
				for (const loading of termsLoading)
					for (const font of loads)
						for (const mark of loads) {
							combinations++;
							const allIn =
								fetchedAt !== null &&
								fetchedAt >= OPENED &&
								ownerName !== null &&
								!loading &&
								font === "loaded" &&
								mark === "loaded";
							expect(
								printPageStateOf({
									...everythingIn,
									fetchedAt,
									ownerName,
									termsLoading: loading,
									fonts: font,
									mark,
								}),
							).toBe(allIn ? "ready" : "preparing");
						}

		expect(combinations).toBe(64);
	});

	// Holds today and must keep holding: a decision that reaches for React, the router or the cache is no longer a plain function of its inputs.
	it("keeps the decision free of React, the router and the query library", () => {
		const source = readFileSync(
			resolve(dirname(fileURLToPath(import.meta.url)), "printPageState.ts"),
			"utf8",
		);

		expect(source).toContain("printPageStateOf");
		expect(source).not.toMatch(
			/from\s+"(react|react-router|@tanstack\/react-query)(\/[^"]*)?"/,
		);
	});
});

describe("the sections a page fails on", () => {
	const sections = [
		{ title: "Work Item Aging", state: "failed" },
		{ title: "Work Distribution", state: "loaded" },
		{ title: "Throughput", state: "pending" },
	] as const;

	it("are none while one is still on its way, and all that are not in once time ran out", () => {
		expect(failedSectionsOf({ sections })).toEqual([]);
		expect(failedSectionsOf({ sections, timedOut: true })).toEqual([
			"Work Item Aging",
			"Throughput",
		]);
	});
});
