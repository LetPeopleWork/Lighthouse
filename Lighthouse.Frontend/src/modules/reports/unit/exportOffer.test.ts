import { describe, expect, it } from "vitest";
import { exportOfferOf } from "./exportOffer";

const report = { templateKey: "then-and-now" };
const ofALaterType = { templateKey: "a-type-from-a-later-version" };
const atRest = { isFetching: false, isError: false };

describe("whether a report on screen offers its PDF", () => {
	it.each([
		["is on its way", { report: undefined, isFetching: true }, "waiting"],
		["has arrived", { report }, "ready"],
		["is read again", { report, isFetching: true }, "ready"],
		["could not be loaded", { report: undefined, isError: true }, "none"],
		["could not be read again", { report, isError: true }, "none"],
		["is of a Type this version cannot show", { report: ofALaterType }, "none"],
	])("when it %s", (_when, read, offer) => {
		expect(exportOfferOf({ ...atRest, ...read })).toBe(offer);
	});
});
