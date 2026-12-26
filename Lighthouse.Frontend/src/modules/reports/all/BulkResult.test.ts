import { describe, expect, it } from "vitest";
import type { IReportCreationOutcome } from "../models/ReportsAcrossOwners";
import { headlineOf, namedAsPicked, notCreatedLineOf } from "./BulkResult";
import { ownerKeyOf } from "./OwnerStep";

/** What the result of a bulk creation says: its headline, and the line of each unit nothing was created on. */

const refused = (
	code: string,
	ownerName: string | undefined = "Pulsar",
	earliestStart?: string,
): IReportCreationOutcome => ({
	ownerLevel: 1,
	ownerId: 3,
	ownerName,
	status: "notCreated",
	code,
	earliestStart,
});

const created: IReportCreationOutcome = {
	ownerLevel: 1,
	ownerId: 1,
	status: "created",
	reportId: 9,
};

const terms = { unit: "Team", workItems: "Work Items" };

describe("the headline of a bulk creation", () => {
	it.each([
		[
			[created, created, refused("not-admin")],
			"2 reports created, 1 not created",
		],
		[[created], "1 report created, 0 not created"],
		[
			[refused("not-admin"), refused("not-saved"), refused("x")],
			"0 reports created, 3 not created",
		],
	])("counts what was and was not created (%#)", (outcomes, headline) => {
		expect(headlineOf(outcomes)).toBe(headline);
	});
});

describe("the line of a unit nothing was created on", () => {
	it.each([
		["not-admin", "Not created: you are no longer Admin of Pulsar."],
		["owner-not-found", "Not created: Pulsar no longer exists."],
		["not-saved", "Not created: it couldn't be saved. Try again."],
		[
			"report-cap-reached",
			"Not created: Pulsar already has its one Then & Now report; Premium lifts this limit.",
		],
	])("says why for %s", (code, line) => {
		expect(notCreatedLineOf(refused(code), terms, 14)).toBe(line);
	});

	it("names the day the unit's kept history starts when that is too short", () => {
		expect(
			notCreatedLineOf(
				refused("then-before-cutoff", "Equinox", "2026-07-30"),
				terms,
				14,
			),
		).toBe(
			"Not created: its kept history starts 30 Jul 2026. Keep more history under Closed Items Cutoff in its settings.",
		);
	});

	it("speaks of a unit nobody names by its level's word", () => {
		expect(
			notCreatedLineOf(
				{ ...refused("owner-not-found"), ownerName: undefined },
				terms,
				14,
			),
		).toBe("Not created: this Team no longer exists.");
	});
});

describe("the name of a unit in the result", () => {
	const unnamed = { ...refused("not-admin"), ownerName: undefined };
	const picked = new Map([[ownerKeyOf(unnamed), "Zenith"]]);

	it("is the one it was picked under when the answer names none", () => {
		expect(namedAsPicked(unnamed, picked).ownerName).toBe("Zenith");
	});

	it("is the answer's own when it names one", () => {
		expect(namedAsPicked(refused("not-admin"), picked).ownerName).toBe(
			"Pulsar",
		);
	});
});
