import { render, screen, waitFor, within } from "@testing-library/react";
import type { UserEvent } from "@testing-library/user-event";
import { useState } from "react";
import { expect } from "vitest";
import { TERMINOLOGY_KEYS } from "../models/TerminologyKeys";
import type {
	IReportTemplates,
	ReportNotesInPdf,
} from "../modules/reports/models/Report";
import {
	requestWithNotes,
	type WithoutNotesInPdf,
} from "../modules/reports/unit/wizard/notesInPdf";
import { newSectionId } from "../modules/reports/unit/wizard/sections/newSectionId";
import type {
	OfferedSection,
	ReportTypeSections,
} from "../modules/reports/unit/wizard/sections/reportTypeSections";
import { moved } from "../modules/reports/unit/wizard/sections/sectionOrder";
import { sectionsStepOf } from "../modules/reports/unit/wizard/sections/sectionsStepOf";
import { useNotesInPdf } from "../modules/reports/unit/wizard/useNotesInPdf";
import { LIGHTSPEED, readingOf } from "./ReportsTestKit";

/**
 * The Sections step as a person uses it, for any type of report, and two types made up for the tests. Neither is a
 * type Lighthouse has, and neither says a word about notes.
 */

const WORDS: Record<string, string> = {
	[TERMINOLOGY_KEYS.CYCLE_TIME]: "Lead Time",
	[TERMINOLOGY_KEYS.THROUGHPUT]: "Delivery Rate",
	[TERMINOLOGY_KEYS.WIP]: "Open Work",
	[TERMINOLOGY_KEYS.WORK_ITEM_AGE]: "Work Item Age",
};

/** For the mock of the terminology, which each test file declares for itself; most words are renamed. */
export const theRenamedTerms = () => ({
	getTerm: (key: string) => WORDS[key] ?? key,
	isLoading: false,
	error: null,
	refetchTerminology: () => {},
});

// --- The types made up for the tests ---

interface MadeUpDraft {
	name: string;
	sections: readonly { id: string; key: string }[];
}

type MadeUpType = ReportTypeSections<MadeUpDraft>;

const aMadeUpType = (
	mayRepeat: boolean,
	offered: (getTerm: (key: string) => string) => OfferedSection[],
): MadeUpType => ({
	mayRepeat,
	offered: (_, { getTerm }) => offered(getTerm),
	inReport: ({ sections }, { getTerm }) =>
		sections.map(({ id, key }) => ({
			id,
			key,
			name: offered(getTerm).find((one) => one.key === key)?.name ?? key,
		})),
	add: (draft, _, key) => ({
		...draft,
		sections: [
			...draft.sections,
			{ id: newSectionId(draft.sections.map(({ id }) => id)), key },
		],
	}),
	remove: (draft, _, id) => ({
		...draft,
		sections: draft.sections.filter((section) => section.id !== id),
	}),
	move: (draft, _, id, direction) => ({
		...draft,
		sections: moved(
			draft.sections.map((section) => section.id),
			id,
			direction,
		).flatMap((movedId) =>
			draft.sections.filter((section) => section.id === movedId),
		),
	}),
	nameOf: ({ name }) => name,
	withName: (draft, name) => ({ ...draft, name }),
});

export const NO_LONGER_MEASURED = "No longer measured";

/** Two categories, one section without any, and one that cannot be added; a section can be there several times. */
export const withRepeatingSections = aMadeUpType(true, (getTerm) => [
	{ key: "guide", name: "Reading Guide" },
	{
		key: "ct-spread",
		name: `${getTerm(TERMINOLOGY_KEYS.CYCLE_TIME)} Spread`,
		category: "Speed",
	},
	{
		key: "wip-days",
		name: `${getTerm(TERMINOLOGY_KEYS.WIP)} per Day`,
		category: "Load",
	},
	{
		key: "ct-history",
		name: `${getTerm(TERMINOLOGY_KEYS.CYCLE_TIME)} History`,
		category: "Speed",
	},
	{
		key: "old",
		name: "Blocked Days",
		category: "Load",
		notAddableBecause: NO_LONGER_MEASURED,
	},
]);

/** A single category; each section can be there once. */
export const withEachSectionOnce = aMadeUpType(false, (getTerm) => [
	{
		key: "ct-spread",
		name: `${getTerm(TERMINOLOGY_KEYS.CYCLE_TIME)} Spread`,
		category: "Speed",
	},
	{
		key: "wip-days",
		name: `${getTerm(TERMINOLOGY_KEYS.WIP)} per Day`,
		category: "Speed",
	},
	{ key: "guide", name: "Reading Guide", category: "Speed" },
]);

/** A draft holding the sections of these keys, each saved before. */
export const aDraftWith = (...keys: string[]): MadeUpDraft => ({
	name: "Weekly review",
	sections: keys.map((key, place) => ({ id: `saved-${place}`, key })),
});

interface SentByTheMadeUpType {
	name: string;
	sections: string[];
	notesInPdf?: ReportNotesInPdf;
}

const NOTHING_TO_ASK_THE_SERVER: IReportTemplates = {
	today: "2026-10-02",
	earliestStart: null,
	minimumLengthDays: 14,
	templates: [],
};

/** The step as a wizard holds it, with the wizard's Save; answers what was sent. */
export const renderTheStepOf = (
	type: MadeUpType,
	start: MadeUpDraft,
	notesOfTheReport?: ReportNotesInPdf,
): { sent: SentByTheMadeUpType[] } => {
	const sent: SentByTheMadeUpType[] = [];
	const step = sectionsStepOf(type);
	const Step = step.component;

	const Wizard = () => {
		const [draft, setDraft] = useState(start);
		const { notesInPdf, touched, onNotesInPdfChange } =
			useNotesInPdf(notesOfTheReport);
		const save = () => {
			const content: WithoutNotesInPdf<SentByTheMadeUpType> = {
				name: draft.name,
				sections: draft.sections.map(({ key }) => key),
			};
			sent.push(requestWithNotes(content, touched));
		};
		return (
			<>
				<Step
					owner={LIGHTSPEED}
					templates={NOTHING_TO_ASK_THE_SERVER}
					draft={draft}
					onChange={setDraft}
					notesInPdf={notesInPdf}
					onNotesInPdfChange={onNotesInPdfChange}
					disabled={false}
				/>
				<button
					type="button"
					disabled={!step.isComplete(draft, NOTHING_TO_ASK_THE_SERVER)}
					onClick={save}
				>
					Save
				</button>
			</>
		);
	};
	render(<Wizard />);
	return { sent };
};

// --- Reading and using the step, whatever the type ---

export const NO_SECTIONS_YET = "No sections yet";
export const NO_SECTION_MATCHES = "No section matches";
export const ADD_SECTIONS = "Add sections";
export const INCLUDE_NOTES = "Include notes in the PDF";
export const WITH_NAMES = "With author names";

const spokenNameOf = (button: HTMLElement): string =>
	button.getAttribute("aria-label") ?? readingOf(button);

/** The sections the step lists, from top to bottom, read from their remove buttons; also behind an open picker. */
export const theSectionsInTheReport = (): string[] =>
	screen
		.queryAllByRole("button", { name: /^Remove /, hidden: true })
		.map((button) => spokenNameOf(button).replace("Remove ", ""));

/** Every box to tick on the page, by its label. */
export const theBoxes = (): string[] =>
	screen
		.queryAllByRole<HTMLInputElement>("checkbox")
		.map((box) => readingOf(box.labels?.[0] ?? box));

/** What a screen reader was told, in the step or in its picker. */
export const theSpokenLine = (): string =>
	screen
		.queryAllByRole("status", { hidden: true })
		.map(readingOf)
		.join(" ")
		.trim();

/** Presses a button that is there and can be pressed; the first one where several share a name. */
export const press = async (user: UserEvent, name: string): Promise<void> => {
	const [button] = screen.getAllByRole("button", { name });
	expect(button).toBeEnabled();
	await user.click(button);
};

/** The picker, while it is open. */
export const thePicker = (): HTMLElement => {
	const picker = screen
		.getByRole("button", { name: "Done" })
		.closest<HTMLElement>('[role="dialog"]');
	if (picker === null) throw new Error("the picker is no dialog");
	return picker;
};

export const openThePicker = async (user: UserEvent): Promise<void> => {
	await press(user, ADD_SECTIONS);
	await screen.findByRole("button", { name: "Done" });
};

export const closeThePicker = async (user: UserEvent): Promise<void> => {
	await press(user, "Done");
	await waitFor(() =>
		expect(screen.queryByRole("button", { name: "Done" })).toBeNull(),
	);
};

/** The sections the open picker can add, from top to bottom. */
export const theAddableSections = (): string[] =>
	within(thePicker())
		.queryAllByRole("button", { name: /^Add / })
		.map((button) => spokenNameOf(button).replace("Add ", ""));

const withoutBlanks = (text: string): string => text.replaceAll(/\s+/g, "");

/** Those of the given words the open picker shows, from top to bottom. */
export const theLinesOfThePicker = (...words: string[]): string[] => {
	const text = withoutBlanks(readingOf(thePicker()));
	const placeOf = (word: string) => text.indexOf(withoutBlanks(word));
	return words
		.filter((word) => placeOf(word) >= 0)
		.sort((one, other) => placeOf(one) - placeOf(other));
};

/** How many times the open picker says something. */
export const timesThePickerSays = (words: string): number =>
	readingOf(thePicker()).split(words).length - 1;

export const searchFor = async (
	user: UserEvent,
	text: string,
): Promise<void> => {
	const fields = [
		...within(thePicker()).queryAllByRole("searchbox"),
		...within(thePicker()).queryAllByRole("textbox"),
	];
	expect(fields).toHaveLength(1);
	const [field] = fields as HTMLInputElement[];
	expect(field.placeholder || field.labels?.[0]?.textContent).toMatch(
		/^Search sections/,
	);
	await user.clear(field);
	await user.type(field, text);
};
