import { describe, expect, it, vi } from "vitest";
import type { IReportTemplates } from "../models/Report";
import { newReportForUnitsInTheMaking } from "../unit/wizard/reportInTheMaking";
import { newThenAndNowDraft } from "../unit/wizard/thenAndNow/thenAndNowDraft";
import {
	createActionOf,
	createLabelOf,
	nextActionOf,
	ownerStepOf,
	rolesToOfferFor,
	runOf,
	stepLabelsOf,
	unitsToCreateOn,
	withToggled,
} from "./bulkWizardSteps";
import { OVER_THE_CEILING_ID } from "./OwnerStep";
import type { useBulkReportCreation } from "./useBulkReportCreation";

const templates: IReportTemplates = {
	today: "2026-10-02",
	earliestStart: "2025-10-02",
	minimumLengthDays: 14,
	templates: [],
};

const THEN_STEP = 1;

const thenAndNow = newReportForUnitsInTheMaking("then-and-now");
const OWNER_STEP = ownerStepOf(thenAndNow);

/** A Then & Now report with these entries, taken in the way its Then step takes them. */
const entered = (entries: object) => {
	let report = thenAndNow;
	const content = thenAndNow.stepAt(0)?.contentWith({
		templates,
		notesInPdf: "NONE",
		onNotesInPdfChange: () => undefined,
		disabled: false,
		onChange: (next) => {
			report = next;
		},
	});
	const props = content?.props as
		| { onChange: (draft: object) => void }
		| undefined;
	props?.onChange({
		...newThenAndNowDraft(),
		...entries,
	});
	return report;
};

describe("the steps of the bulk wizard, in order", () => {
	it("lists Type, then the type's own steps, then Owners", () => {
		expect(stepLabelsOf(thenAndNow)).toEqual([
			"Type",
			"Then",
			"Sections",
			"Owners",
		]);
		expect(stepLabelsOf(newReportForUnitsInTheMaking("metrics"))).toEqual([
			"Type",
			"Start",
			"Sections",
			"Owners",
		]);
	});

	it("puts the owner step last", () => {
		expect(OWNER_STEP).toBe(3);
	});
});

describe("what Next does on each step", () => {
	const onNext = vi.fn();

	it("is offered on the Type step, enabled", () => {
		expect(nextActionOf(0, thenAndNow, templates, onNext)).toEqual({
			label: "Next",
			onClick: onNext,
			disabled: false,
		});
	});

	it("is not offered on the owner step", () => {
		expect(
			nextActionOf(OWNER_STEP, thenAndNow, templates, onNext),
		).toBeUndefined();
	});

	it.each([
		["Then's length is no number of days", THEN_STEP, { thenLength: "" }],
		["Then's length is not a whole number", THEN_STEP, { thenLength: "14.5" }],
		["Then is shorter than the shortest Then", THEN_STEP, { thenLength: "13" }],
		[
			"Then ends after today",
			THEN_STEP,
			{ thenEnd: "2026-10-03", thenLength: "30" },
		],
	])("is held while %s", (_why, step, entries) => {
		expect(
			nextActionOf(step, entered(entries), templates, onNext)?.disabled,
		).toBe(true);
	});

	it("is enabled on the Then step for the draft a new wizard starts with", () => {
		expect(
			nextActionOf(THEN_STEP, thenAndNow, templates, onNext)?.disabled,
		).toBe(false);
	});
});

describe("what Create does on the owner step", () => {
	const onCreate = vi.fn();

	it("is not offered before the owner step", () => {
		expect(createActionOf(false, 3, "ready", onCreate)).toBeUndefined();
	});

	it("counts the picked owners in its label, in the singular for one", () => {
		expect(createLabelOf(1)).toBe("Create 1 report");
		expect(createLabelOf(0)).toBe("Create 0 reports");
		expect(createLabelOf(50)).toBe("Create 50 reports");
	});

	it("is held while nothing is picked", () => {
		expect(createActionOf(true, 0, "ready", onCreate)?.disabled).toBe(true);
	});

	it.each(["loading", "failed"] as const)(
		"is held while the owners' roles are %s",
		(status) => {
			expect(createActionOf(true, 3, status, onCreate)?.disabled).toBe(true);
		},
	);

	it("is enabled for one pick and for exactly 50, with nothing to describe it", () => {
		for (const count of [1, 50]) {
			const action = createActionOf(true, count, "ready", onCreate);

			expect(action?.disabled).toBe(false);
			expect(action?.describedBy).toBeUndefined();
			expect(action?.label).toBe(createLabelOf(count));
		}
	});

	it("is held at 51 and points at the sentence that says at most 50", () => {
		const action = createActionOf(true, 51, "ready", onCreate);

		expect(action?.disabled).toBe(true);
		expect(action?.describedBy).toBe(OVER_THE_CEILING_ID);
	});

	it("calls what it was given when pressed", async () => {
		const onThisCreate = vi.fn();

		await createActionOf(true, 2, "ready", onThisCreate)?.onClick();

		expect(onThisCreate).toHaveBeenCalledTimes(1);
	});
});

describe("how a creation run is shown", () => {
	const creation = (state: object) =>
		state as ReturnType<typeof useBulkReportCreation>;
	const idle = {
		isPending: false,
		isError: false,
		isSuccess: false,
		data: undefined,
	};

	it("shows no run before anything was sent", () => {
		expect(runOf(creation(idle))).toBeNull();
	});

	it("shows a run under way while the answer is awaited", () => {
		expect(runOf(creation({ ...idle, isPending: true }))).toEqual({
			status: "pending",
		});
	});

	it("shows a run that got no answer as an error", () => {
		expect(runOf(creation({ ...idle, isError: true }))).toEqual({
			status: "error",
		});
	});

	it("shows the answered outcomes of a run that succeeded", () => {
		const outcomes = [{ ownerLevel: 1, ownerId: 1 }];

		expect(
			runOf(creation({ ...idle, isSuccess: true, data: outcomes })),
		).toEqual({ status: "success", outcomes });
	});
});

describe("which units are offered to create on", () => {
	const unit = (ownerLevel: number, ownerId: number, ownerName: string) => ({
		ownerLevel,
		ownerId,
		ownerName,
		earliestStart: null,
	});
	const zenith = unit(1, 1, "Zenith");
	const gravity = unit(1, 2, "Gravity");
	const ocean = unit(2, 3, "Ocean Explorer");
	const unnamedLevel = unit(7, 4, "Nowhere");
	const level = (id: number, ordinal: number) => ({
		level: id,
		ordinal,
		unitSingular: "Unit",
		unitPlural: "Units",
		itemSingular: "Item",
		itemPlural: "Items",
	});
	const levels = [level(1, 1), level(2, 2), level(3, 3)];

	it("groups them by the structure's levels, top level first, each group by name, without empty groups", () => {
		expect(
			unitsToCreateOn(
				[zenith, unnamedLevel, ocean, gravity],
				levels,
				() => true,
			),
		).toEqual([
			{ level: 2, owners: [ocean] },
			{ level: 1, owners: [gravity, zenith] },
		]);
	});

	it("leaves out a unit the reader is not Admin of", () => {
		expect(
			unitsToCreateOn(
				[zenith, gravity],
				levels,
				({ ownerId }) => ownerId === 1,
			),
		).toEqual([{ level: 1, owners: [zenith] }]);
	});
});

describe("ticking a unit", () => {
	it("picks it, and ticking it again drops it, leaving the others", () => {
		const once = withToggled(new Set(["a"]), "b");

		expect([...once]).toEqual(["a", "b"]);
		expect([...withToggled(once, "b")]).toEqual(["a"]);
	});
});

describe("which levels' charts are offered for several units", () => {
	const unit = (ownerLevel: number) => ({
		ownerLevel,
		ownerId: ownerLevel,
		ownerName: `Unit ${ownerLevel}`,
		earliestStart: null,
	});
	const listed = [unit(1), unit(2)];
	const mine = [{ level: 2, owners: [unit(2)] }];

	it("is every chart of the one level the reader may create on, though they read two", () => {
		expect(rolesToOfferFor(listed, mine, "ready")).toEqual(["upper"]);
	});

	it.each([
		["the roles are on their way", mine, "loading"],
		["the roles could not be read", mine, "failed"],
		["there is no unit to create on", [], "ready"],
	] as const)("goes by every listed unit while %s", (_why, groups, status) => {
		expect(rolesToOfferFor(listed, groups, status)).toEqual(["leaf", "upper"]);
	});
});
