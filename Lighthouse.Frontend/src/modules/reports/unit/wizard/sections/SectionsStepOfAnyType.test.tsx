import { existsSync, readdirSync, readFileSync } from "node:fs";
import { dirname, relative, resolve } from "node:path";
import { fileURLToPath } from "node:url";
import { act, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import {
	ADD_SECTIONS,
	aDraftWith,
	closeThePicker,
	INCLUDE_NOTES,
	NO_LONGER_MEASURED,
	NO_SECTION_MATCHES,
	NO_SECTIONS_YET,
	openThePicker,
	press,
	renderTheStepOf,
	searchFor,
	theAddableSections,
	theBoxes,
	theLinesOfThePicker,
	theRenamedTerms,
	theSectionsInTheReport,
	theSpokenLine,
	timesThePickerSays,
	WITH_NAMES,
	withEachSectionOnce,
	withRepeatingSections,
} from "../../../../../tests/SectionsOfAMadeUpType";
import { reportTypes } from "../reportTypes";

/**
 * Every type of report has the same step for its sections: it lists what is in the report, and a picker adds to it.
 * The step runs here with two types made up for the test, so it cannot lean on a real one.
 */

vi.mock("../../../../../services/TerminologyContext", () => ({
	useTerminology: () => theRenamedTerms(),
}));

const EVERY_LINE = [
	"Reading Guide",
	"Lead Time Spread",
	"Open Work per Day",
	"Lead Time History",
	"Blocked Days",
	"Speed (2)",
	"Load (2)",
	"Other (1)",
];

const theButton = (name: string) => screen.getByRole("button", { name });

describe("the sections of a report of any type", () => {
	it("are added in one go to the end, the same one twice, and saved in that order", async () => {
		const user = userEvent.setup();
		const { sent } = renderTheStepOf(withRepeatingSections, aDraftWith());
		expect(screen.getByText(NO_SECTIONS_YET)).toBeVisible();
		expect(theButton("Save")).toBeDisabled();

		await openThePicker(user);
		await press(user, "Add Open Work per Day");
		expect(theSpokenLine()).toContain("Open Work per Day added");
		await press(user, "Add Lead Time History");
		await press(user, "Add Open Work per Day");
		await closeThePicker(user);

		expect(theSectionsInTheReport()).toEqual([
			"Open Work per Day",
			"Lead Time History",
			"Open Work per Day",
		]);
		expect(theBoxes()).toEqual([INCLUDE_NOTES]);
		expect(screen.queryByText(NO_SECTIONS_YET)).toBeNull();
		await press(user, "Save");
		expect(sent).toEqual([
			{
				name: "Weekly review",
				sections: ["wip-days", "ct-history", "wip-days"],
			},
		]);

		await press(user, "Remove Open Work per Day");
		expect(theSectionsInTheReport()).toEqual([
			"Lead Time History",
			"Open Work per Day",
		]);

		await user.clear(screen.getByRole("textbox", { name: "Name" }));
		expect(theButton("Save")).toBeDisabled();
	});

	it("are picked from groups, narrowed by a search for the names the reader sees", async () => {
		const user = userEvent.setup();
		renderTheStepOf(withRepeatingSections, aDraftWith());

		await openThePicker(user);
		expect(theLinesOfThePicker(...EVERY_LINE)).toEqual([
			"Speed (2)",
			"Lead Time Spread",
			"Lead Time History",
			"Load (2)",
			"Open Work per Day",
			"Blocked Days",
			"Other (1)",
			"Reading Guide",
		]);

		await searchFor(user, "time SPREAD");
		expect(theLinesOfThePicker(...EVERY_LINE, NO_SECTION_MATCHES)).toEqual([
			"Speed (2)",
			"Lead Time Spread",
		]);

		await searchFor(user, "weather");
		expect(theLinesOfThePicker(...EVERY_LINE, NO_SECTION_MATCHES)).toEqual([
			NO_SECTION_MATCHES,
		]);
	});

	it("have no Add when they cannot be added, and say why; one that may repeat keeps it beside 'in report'", async () => {
		const user = userEvent.setup();
		renderTheStepOf(withRepeatingSections, aDraftWith("wip-days"));

		await openThePicker(user);

		expect(theAddableSections()).toEqual([
			"Lead Time Spread",
			"Lead Time History",
			"Open Work per Day",
			"Reading Guide",
		]);
		expect(timesThePickerSays(NO_LONGER_MEASURED)).toBe(1);
		expect(timesThePickerSays("in report")).toBe(1);
	});

	it("are a plain list when all are of one kind, and are added once when they may not repeat", async () => {
		const user = userEvent.setup();
		renderTheStepOf(withEachSectionOnce, aDraftWith());

		await openThePicker(user);
		expect(
			theLinesOfThePicker(
				"Speed",
				"Lead Time Spread",
				"Open Work per Day",
				"Reading Guide",
			),
		).toEqual(["Lead Time Spread", "Open Work per Day", "Reading Guide"]);

		await press(user, "Add Open Work per Day");
		expect(theAddableSections()).toEqual(["Lead Time Spread", "Reading Guide"]);
		expect(timesThePickerSays("in report")).toBe(1);
		expect(theButton("Add Reading Guide")).toHaveFocus();

		await press(user, "Add Reading Guide");
		expect(theAddableSections()).toEqual(["Lead Time Spread"]);
		expect(timesThePickerSays("in report")).toBe(2);
		expect(theButton("Done")).toHaveFocus();
	});

	it("are moved and removed one by one, also when two of them are the same", async () => {
		const user = userEvent.setup();
		const { sent } = renderTheStepOf(
			withRepeatingSections,
			aDraftWith("guide", "wip-days", "guide"),
		);

		await press(user, "Move Open Work per Day up");
		expect(theSpokenLine()).toContain("Open Work per Day is now 1 of 3");
		expect(theSectionsInTheReport()).toEqual([
			"Open Work per Day",
			"Reading Guide",
			"Reading Guide",
		]);

		await press(user, "Move Open Work per Day down");
		expect(theSpokenLine()).toContain("Open Work per Day is now 2 of 3");

		await press(user, "Remove Reading Guide");
		expect(theSpokenLine()).toContain("Reading Guide removed");
		expect(theSectionsInTheReport()).toEqual([
			"Open Work per Day",
			"Reading Guide",
		]);
		await press(user, "Save");
		expect(sent.map(({ sections }) => sections)).toEqual([
			["wip-days", "guide"],
		]);
	});

	it("are removed with the keyboard, which goes on to the next one and at last to adding", async () => {
		const user = userEvent.setup();
		renderTheStepOf(
			withRepeatingSections,
			aDraftWith("ct-spread", "wip-days", "guide"),
		);
		act(() => theButton("Remove Open Work per Day").focus());

		await user.keyboard("{Enter}");
		expect(theButton("Remove Reading Guide")).toHaveFocus();

		await user.keyboard("{Enter}");
		expect(theButton("Remove Lead Time Spread")).toHaveFocus();

		await user.keyboard("{Enter}");
		expect(theButton(ADD_SECTIONS)).toHaveFocus();
		expect(screen.getByText(NO_SECTIONS_YET)).toBeVisible();
		expect(theButton("Save")).toBeDisabled();
	});

	it("stand above the choice for the notes and the name, and the choice is sent once touched, though the type knows of none", async () => {
		const user = userEvent.setup();
		const { sent } = renderTheStepOf(
			withRepeatingSections,
			aDraftWith("guide"),
			"WITHOUT_NAMES",
		);
		const notes = screen.getByRole("checkbox", { name: INCLUDE_NOTES });
		expect(notes).toBeChecked();
		expect(
			screen.getByRole("checkbox", { name: WITH_NAMES }),
		).not.toBeChecked();
		expect(
			theButton("Remove Reading Guide").compareDocumentPosition(notes),
		).toBe(Node.DOCUMENT_POSITION_FOLLOWING);
		expect(
			notes.compareDocumentPosition(
				screen.getByRole("textbox", { name: "Name" }),
			),
		).toBe(Node.DOCUMENT_POSITION_FOLLOWING);

		await press(user, "Save");
		await user.click(notes);
		await press(user, "Save");

		const content = { name: "Weekly review", sections: ["guide"] };
		expect(sent).toEqual([content, { ...content, notesInPdf: "NONE" }]);
	});
});

const here = dirname(fileURLToPath(import.meta.url));
const reportsOfAUnit = resolve(here, "../..");

/** The one part outside the wizard that the step may use: hidden text for screen readers, which says nothing of a type. */
const HIDDEN_TEXT = "panels/visuallyHidden";

/** Whether an import stays among the step's own files and those directly in the wizard's folder, which know no type. */
const isOfNoType = (path: string): boolean => {
	const [folder, file, ...deeper] = path.split("/");
	if (path === HIDDEN_TEXT) return true;
	if (folder !== "wizard" || file === undefined) return false;
	if (file === "sections") return true;
	return (
		deeper.length === 0 && !existsSync(resolve(reportsOfAUnit, "wizard", file))
	);
};

/** What ties a file of the step to one type of report: the type's name, or an import of a part made for one type. */
const tiesToATypeIn = (source: string): string[] => {
	const names = Object.entries(reportTypes)
		.flatMap(([key, { title }]) => [`"${key}"`, title])
		.filter((name) => source.includes(name));
	const imports = Array.from(
		source.matchAll(/(?:from|import)\s*\(?\s*"(\.[^"]+)"/g),
		([, specifier]) =>
			relative(reportsOfAUnit, resolve(here, specifier)).replaceAll("\\", "/"),
	).filter((path) => !path.startsWith("..") && !isOfNoType(path));
	return [...names, ...imports];
};

describe("the parts of the step", () => {
	it("know no type of report: they name none and import no part made for one", () => {
		const parts = readdirSync(here).filter((file) => !file.includes(".test."));
		expect(parts).toContain("sectionsStepOf.ts");

		expect(
			parts.flatMap((file) =>
				tiesToATypeIn(readFileSync(resolve(here, file), "utf8")),
			),
		).toEqual([]);
	});

	it.each([
		['const type = "then-and-now";', ['"then-and-now"']],
		[
			'import { nameOf } from "../thenAndNow/thenAndNowDraft";',
			["wizard/thenAndNow/thenAndNowDraft"],
		],
		['import { nameOf } from "../thenAndNow";', ["wizard/thenAndNow"]],
		[
			'import { Side } from "../../panels/ThenNowLineParts";',
			["panels/ThenNowLineParts"],
		],
		['import Choice from "../NotesInPdfChoice";', []],
		['import { visuallyHidden } from "../../panels/visuallyHidden";', []],
	])("would be tied to a type by %s: %j", (source, ties) => {
		expect(tiesToATypeIn(source)).toEqual(ties);
	});
});
