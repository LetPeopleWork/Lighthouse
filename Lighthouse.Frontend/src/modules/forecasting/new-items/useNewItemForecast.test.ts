import { act, fireEvent, render, screen } from "@testing-library/react";
import dayjs from "dayjs";
import { parse, valueFromASTUntyped, visit } from "graphql";
import { type ComponentType, createElement } from "react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { ErrorSnackbarContext } from "../../../components/Common/SnackbarErrorHandler/SnackbarErrorHandler";

/**
 * The forecast of new items as a page composes it: the form is handed what the hook returns, a reader picks days and types,
 * and the server is stood in for. The calendar and the list of types are replaced by ones that hand over a choice at once.
 */
type Choices = Readonly<Record<string, unknown>>;
type Question = {
	readonly choices: Choices;
	readonly answer: (value: unknown) => void;
	readonly fail: (reason: unknown) => void;
};
type PickDay = (day: dayjs.Dayjs | null) => void;
type ChooseType = (type: string) => void;
type Unit = {
	readonly level: number;
	readonly number: number;
	readonly updatedAt: number;
};

const page = vi.hoisted(() => ({
	ask: vi.fn<(document: unknown, variables: object) => Promise<unknown>>(),
	showError: vi.fn(),
	calendars: new Map<string, unknown>(),
	types: { add: undefined as unknown, remove: undefined as unknown },
}));

vi.mock("../../../services/Api/askGraphQl", () => ({ askGraphQl: page.ask }));
vi.mock("../../../services/TerminologyContext", () => ({
	useTerminology: () => ({
		getTerm: (key: string) => (key === "workItems" ? "Work Items" : key),
	}),
}));
vi.mock("@mui/x-date-pickers/DatePicker", () => ({
	DatePicker: ({ label, onChange }: { label: string; onChange: unknown }) => {
		page.calendars.set(label, onChange);
		return null;
	},
}));
vi.mock("../../../components/Common/ItemListManager/ItemListManager", () => ({
	default: ({
		onAddItem,
		onRemoveItem,
	}: {
		onAddItem: unknown;
		onRemoveItem: unknown;
	}) => {
		page.types.add = onAddItem;
		page.types.remove = onRemoveItem;
		return null;
	},
}));

const parts = {
	...import.meta.glob<Record<string, unknown>>("./useNewItemForecast.ts", {
		eager: true,
	}),
	...import.meta.glob<Record<string, unknown>>("./NewItemForecaster.tsx", {
		eager: true,
	}),
};
const useForecast = parts["./useNewItemForecast.ts"]?.useNewItemForecast as (
	unit: Unit,
) => object;
const Form = parts["./NewItemForecaster.tsx"]?.default as ComponentType<
	Record<string, unknown>
>;

const CHOOSING_STOPS = 300;
const POINTING = 1000;

const Page = ({ number }: { readonly number: number }) =>
	createElement(Form, {
		...useForecast({ level: 1, number, updatedAt: 1 }),
		workItemTypes: ["Bug", "User Story"],
	});

/** What was asked for, by the names the server gives the choices, whatever the web app calls its variables. */
const choicesIn = (document: unknown, variables: object): Choices => {
	const choices: Record<string, unknown> = {};
	visit(parse(String(document)), {
		Field: ({ name, arguments: given = [] }) => {
			if (!["unit", "newItemForecast"].includes(name.value)) return;
			for (const { name: choice, value } of given) {
				choices[choice.value] = valueFromASTUntyped(value, { ...variables });
			}
		},
	});
	return choices;
};

let asked: Question[] = [];

const pageOf = (number: number) =>
	createElement(
		ErrorSnackbarContext.Provider,
		{ value: { showError: page.showError } },
		createElement(Page, { number }),
	);

const open = () => {
	expect(
		useForecast,
		"WHAT: the forecasting module has no useNewItemForecast. WHY: the rules of waiting, late answers and kept results need one place. HOW: export the hook from new-items/useNewItemForecast.ts.",
	).toBeDefined();
	expect(
		Form,
		"WHAT: the forecasting module has no form for the forecast of new items. WHY: a reader picks and reads there. HOW: move NewItemForecaster to new-items/NewItemForecaster.tsx.",
	).toBeDefined();
	const { rerender } = render(pageOf(7));
	return { goToUnit: (number: number) => rerender(pageOf(number)) };
};

const pass = (milliseconds: number) =>
	act(async () => {
		await vi.advanceTimersByTimeAsync(milliseconds);
	});
const choose = (type: string) =>
	act(() => (page.types.add as ChooseType)(type));
const remove = (type: string) =>
	act(() => (page.types.remove as ChooseType)(type));
const pick = (calendar: string, day: dayjs.Dayjs | null) =>
	act(() => (page.calendars.get(calendar) as PickDay)(day));
const chooseAndWait = async (type: string) => {
	choose(type);
	await pass(CHOOSING_STOPS);
};
const pickAndWait = async (calendar: string, day: dayjs.Dayjs | null) => {
	pick(calendar, day);
	await pass(CHOOSING_STOPS);
};

const settle = (step: () => void) =>
	act(async () => {
		step();
		await vi.advanceTimersByTimeAsync(0);
	});
const answerWith = (question: number, itemCounts: object[]) =>
	settle(() =>
		asked[question].answer({ unit: { newItemForecast: { itemCounts } } }),
	);
const answer = (question: number, count = 21) =>
	answerWith(question, [{ percentile: 85, count }]);
const fail = (question: number, reason: unknown) =>
	settle(() => asked[question].fail(reason));

/** The chance a reader is told when pointing at a figure. */
const chanceOf = async (figure: string) => {
	const shown = screen.getByText(figure);
	fireEvent.mouseOver(shown);
	await pass(POINTING);
	const told = screen.getByRole("tooltip").textContent;
	fireEvent.mouseLeave(shown);
	await pass(POINTING);
	return told;
};

const headings = () =>
	screen.queryAllByText(/^How many/).map(({ textContent }) => textContent);
const halfPastMidnight = (month: number, day: number) =>
	dayjs(new Date(2026, month - 1, day, 0, 30));
const halfTyped = dayjs(new Date(Number.NaN));

beforeEach(() => {
	vi.useFakeTimers({ now: new Date(2026, 9, 2, 0, 30) });
	asked = [];
	page.calendars.clear();
	page.showError.mockReset();
	page.ask.mockReset();
	page.ask.mockImplementation(
		(document, variables) =>
			new Promise((resolve, reject) => {
				asked.push({
					choices: choicesIn(document, variables),
					answer: resolve,
					fail: reject,
				});
			}),
	);
});
afterEach(() => {
	vi.useRealTimers();
});

describe("The forecast of new items asks", () => {
	it("nothing before a type is chosen", async () => {
		open();
		await pickAndWait("Target Date", halfPastMidnight(10, 23));

		expect(asked).toHaveLength(0);
	});

	it("once the choosing has stopped, for thirty days back and thirty ahead until other days are picked", async () => {
		open();
		choose("Bug");
		await pass(CHOOSING_STOPS - 1);
		choose("User Story");
		await pass(CHOOSING_STOPS - 1);
		expect(asked).toHaveLength(0);

		await pass(1);
		expect(asked.map(({ choices }) => choices)).toEqual([
			{
				level: 1,
				number: 7,
				historyFrom: "2026-09-02",
				historyTo: "2026-10-02",
				targetDate: "2026-11-01",
				itemTypes: ["Bug", "User Story"],
			},
		]);
	});

	it("for days picked just after midnight as those days of the calendar", async () => {
		open();
		choose("Bug");
		pick("From", halfPastMidnight(9, 10));
		pick("To", halfPastMidnight(9, 30));
		await pickAndWait("Target Date", halfPastMidnight(10, 23));

		expect(asked.map(({ choices }) => choices)).toEqual([
			expect.objectContaining({
				historyFrom: "2026-09-10",
				historyTo: "2026-09-30",
				targetDate: "2026-10-23",
			}),
		]);
	});

	it("with four digits for a year that is still being typed", async () => {
		const day = new Date(2026, 0, 5, 0, 30);
		day.setFullYear(2);
		open();
		choose("Bug");
		await pickAndWait("From", dayjs(day));

		expect(asked.map(({ choices }) => choices.historyFrom)).toEqual([
			"0002-01-05",
		]);
	});
});

describe("The forecast of new items shows", () => {
	it("the answered count under the types and the day it was asked for", async () => {
		open();
		choose("Bug");
		await pickAndWait("Target Date", halfPastMidnight(10, 23));
		await answer(0);

		expect(headings()).toEqual([
			"How many Bug Work Items will you add until 2026-10-23?",
		]);
		expect(screen.getByText("21 Work Items")).toBeInTheDocument();
	});

	it("each count with the chance it was answered with", async () => {
		open();
		await chooseAndWait("Bug");
		await answerWith(0, [
			{ percentile: 85, count: 27 },
			{ percentile: 50, count: 19 },
		]);

		expect(await chanceOf("27 Work Items")).toBe("Confident (85% Chance)");
		expect(await chanceOf("19 Work Items")).toBe("Risky (50% Chance)");
	});

	it("only the answer to the newest choice when an older one comes last", async () => {
		open();
		await chooseAndWait("Bug");
		await chooseAndWait("User Story");
		await answer(1, 34);
		await answer(0, 21);

		expect(headings()).toEqual([
			"How many Bug, User Story Work Items will you add until 2026-11-01?",
		]);
		expect(screen.getByText("34 Work Items")).toBeInTheDocument();
	});

	it("nothing more once a day is cleared, and asks nothing", async () => {
		open();
		await chooseAndWait("Bug");
		await answer(0);
		expect(headings()).toHaveLength(1);

		await pickAndWait("From", null);
		expect(headings()).toHaveLength(0);
		expect(asked).toHaveLength(1);
	});

	it("nothing more once the last type is removed, also when a type is chosen again", async () => {
		open();
		await chooseAndWait("Bug");
		await answer(0);
		remove("Bug");
		await pass(CHOOSING_STOPS);
		expect(headings()).toHaveLength(0);
		expect(asked).toHaveLength(1);

		choose("User Story");
		expect(headings()).toHaveLength(0);
	});

	it("nothing when the answer comes after a day was cleared", async () => {
		open();
		await chooseAndWait("Bug");
		await pickAndWait("From", null);
		await answer(0);

		expect(headings()).toHaveLength(0);
	});

	it("nothing of the unit the reader has left", async () => {
		const { goToUnit } = open();
		await chooseAndWait("Bug");
		goToUnit(8);
		await answer(0);

		expect(headings()).toHaveLength(0);
	});
});

describe("A forecast of new items that fails", () => {
	it.each([
		[
			"the reason",
			new Error("The server cannot be reached."),
			"The server cannot be reached.",
		],
		[
			"to try again when there is no reason",
			"gone",
			"Failed to run new item forecast. Please try again.",
		],
	])(
		"says %s and leaves the last result under its own types and day",
		async (_message, reason, message) => {
			open();
			await chooseAndWait("Bug");
			await answer(0);
			choose("User Story");
			await pickAndWait("Target Date", halfPastMidnight(12, 24));
			await fail(1, reason);

			expect(page.showError.mock.calls.map(([text]) => text)).toEqual([
				message,
			]);
			expect(headings()).toEqual([
				"How many Bug Work Items will you add until 2026-11-01?",
			]);
			expect(screen.getByText("21 Work Items")).toBeInTheDocument();
		},
	);

	it("says so while a day is only half typed, asks nothing and leaves the last result", async () => {
		open();
		await chooseAndWait("Bug");
		await answer(0);
		await pickAndWait("Target Date", halfTyped);

		expect(page.showError.mock.calls).toEqual([[expect.stringMatching(/\S/)]]);
		expect(asked).toHaveLength(1);
		expect(headings()).toEqual([
			"How many Bug Work Items will you add until 2026-11-01?",
		]);
		expect(screen.getByText("21 Work Items")).toBeInTheDocument();
	});

	it("says nothing when a newer choice has been asked for since", async () => {
		open();
		await chooseAndWait("Bug");
		await chooseAndWait("User Story");
		await fail(0, new Error("Too late."));

		expect(page.showError).not.toHaveBeenCalled();
	});
});
