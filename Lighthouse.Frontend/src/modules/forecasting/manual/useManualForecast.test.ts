import { act, fireEvent, render, screen } from "@testing-library/react";
import dayjs from "dayjs";
import { parse, valueFromASTUntyped, visit } from "graphql";
import { type ComponentType, createElement } from "react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { ErrorSnackbarContext } from "../../../components/Common/SnackbarErrorHandler/SnackbarErrorHandler";
import { UsageDataEventName } from "../../../services/Api/UsageDataEventName";

/**
 * The manual forecast as a page composes it: the form is handed what the hook returns, a reader types and picks, and the
 * server is stood in for. Only the calendar control is replaced, by one that hands over a day at once.
 */
type Choices = Readonly<Record<string, unknown>>;
type Question = {
	readonly choices: Choices;
	readonly answer: (value: unknown) => void;
	readonly fail: (reason: unknown) => void;
};
type PickDay = (day: dayjs.Dayjs | null) => void;
type Unit = {
	readonly level: number;
	readonly number: number;
	readonly updatedAt: number;
};

const page = vi.hoisted(() => ({
	ask: vi.fn<(document: unknown, variables: object) => Promise<unknown>>(),
	report: vi.fn(),
	showError: vi.fn(),
	calendars: new Map<string, unknown>(),
}));

vi.mock("../../../services/Api/askGraphQl", () => ({ askGraphQl: page.ask }));
vi.mock("../../../services/UsageData/usageDataReporter", () => ({
	useUsageDataReporter: () => page.report,
}));
vi.mock("../../../services/TerminologyContext", () => ({
	useTerminology: () => ({
		getTerm: (key: string) => (key === "workItems" ? "Work Items" : key),
	}),
}));
vi.mock("../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({
		licenseStatus: { canUsePremiumFeatures: true },
	}),
}));
vi.mock("@mui/x-date-pickers/DatePicker", () => ({
	DatePicker: ({ label, onChange }: { label: string; onChange: unknown }) => {
		page.calendars.set(label, onChange);
		return null;
	},
}));

const parts = {
	...import.meta.glob<Record<string, unknown>>("./useManualForecast.ts", {
		eager: true,
	}),
	...import.meta.glob<Record<string, unknown>>("./ManualForecaster.tsx", {
		eager: true,
	}),
};
const useForecast = parts["./useManualForecast.ts"]?.useManualForecast as (
	unit: Unit,
	hasForecastFilter: boolean,
) => object;
const Form = parts["./ManualForecaster.tsx"]?.default as ComponentType<
	Record<string, unknown>
>;

const TYPING_STOPS = 300;
const POINTING = 1000;
const features = [
	{ id: 1, name: "Checkout", remainingWork: 5 },
	{ id: 2, name: "Invoices", remainingWork: 8 },
	{ id: 3, name: "Archive", remainingWork: 0 },
];

const Page = ({
	number,
	hasForecastFilter,
}: {
	readonly number: number;
	readonly hasForecastFilter: boolean;
}) =>
	createElement(Form, {
		...useForecast({ level: 1, number, updatedAt: 1 }, hasForecastFilter),
		hasForecastFilter,
		forecastInputCandidates: { currentWipCount: 3, backlogCount: 9, features },
	});

/** What was asked for, by the names the server gives the choices, whatever the web app calls its variables. */
const choicesIn = (document: unknown, variables: object): Choices => {
	const choices: Record<string, unknown> = {
		remainingItems: null,
		targetDate: null,
	};
	visit(parse(String(document)), {
		Field: ({ name, arguments: given = [] }) => {
			if (!["unit", "manualForecast"].includes(name.value)) return;
			for (const { name: choice, value } of given) {
				choices[choice.value] =
					valueFromASTUntyped(value, { ...variables }) ?? null;
			}
		},
	});
	return choices;
};

let asked: Question[] = [];

const pageOf = (number: number, hasForecastFilter: boolean) =>
	createElement(
		ErrorSnackbarContext.Provider,
		{ value: { showError: page.showError } },
		createElement(Page, { number, hasForecastFilter }),
	);

const open = (hasForecastFilter = false) => {
	expect(
		useForecast,
		"WHAT: the forecasting module has no useManualForecast. WHY: the rules of waiting, late answers and kept results need one place. HOW: export the hook from manual/useManualForecast.ts.",
	).toBeDefined();
	expect(
		Form,
		"WHAT: the forecasting module has no form for the manual forecast. WHY: a reader types and reads there. HOW: move ManualForecaster to manual/ManualForecaster.tsx.",
	).toBeDefined();
	const { rerender } = render(pageOf(7, hasForecastFilter));
	return { goToUnit: (number: number) => rerender(pageOf(number, false)) };
};

const pass = (milliseconds: number) =>
	act(async () => {
		await vi.advanceTimersByTimeAsync(milliseconds);
	});
const type = (items: string) =>
	fireEvent.change(screen.getByRole("spinbutton"), {
		target: { value: items },
	});
const pick = (day: dayjs.Dayjs | null) =>
	act(() => (page.calendars.get("Target Date") as PickDay)(day));
const switchTo = (mode: "Manual" | "Features") =>
	fireEvent.click(screen.getByRole("button", { name: mode }));
const chooseFeature = (name: string) => {
	fireEvent.mouseDown(screen.getByRole("combobox"));
	fireEvent.click(screen.getByRole("option", { name }));
};
const typeAndWait = async (items: string) => {
	type(items);
	await pass(TYPING_STOPS);
};
const pickAndWait = async (day: dayjs.Dayjs | null) => {
	pick(day);
	await pass(TYPING_STOPS);
};

const forecast = (changes: object = {}) => ({
	unit: {
		manualForecast: {
			dates: [
				{
					percentile: 85,
					expectedDate: "2026-10-24",
					beyondHorizon: false,
					horizonYears: null,
					filterApplied: false,
					excludedSummary: null,
				},
			],
			itemCounts: [],
			likelihood: null,
			filterApplied: false,
			excludedSummary: null,
			hasSufficientData: true,
			...changes,
		},
	},
});
const withTarget = (changes: object = {}) =>
	forecast({
		itemCounts: [{ percentile: 85, count: 4 }],
		likelihood: 18.1,
		...changes,
	});

const settle = (step: () => void) =>
	act(async () => {
		step();
		await vi.advanceTimersByTimeAsync(0);
	});
const answer = (question: number, value: unknown = forecast()) =>
	settle(() => asked[question].answer(value));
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

const headings = () => screen.queryAllByText(/^When will/);
const halfPastMidnight = (month: number, day: number) =>
	dayjs(new Date(2026, month - 1, day, 0, 30));

beforeEach(() => {
	vi.useFakeTimers({ now: new Date(2026, 9, 2, 0, 30) });
	asked = [];
	page.calendars.clear();
	page.report.mockReset();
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

describe("The manual forecast asks", () => {
	it("nothing before the reader has typed or picked something", async () => {
		open();
		await pass(10 * TYPING_STOPS);

		expect(asked).toHaveLength(0);
	});

	it("once the typing has stopped, and only for the newest number", async () => {
		open();
		type("1");
		await pass(TYPING_STOPS - 1);
		type("12");
		await pass(TYPING_STOPS - 1);
		expect(asked).toHaveLength(0);

		await pass(1);
		expect(asked.map(({ choices }) => choices)).toEqual([
			expect.objectContaining({
				level: 1,
				number: 7,
				remainingItems: 12,
				targetDate: null,
			}),
		]);
	});

	it("the server again for a number that was asked before", async () => {
		open();
		await typeAndWait("5");
		await typeAndWait("12");
		await typeAndWait("5");

		expect(asked.map(({ choices }) => choices.remainingItems)).toEqual([
			5, 12, 5,
		]);
	});

	it.each([
		["a day picked just after midnight", "2026-10-16", [2026, 9, 16]],
		["a year that is still being typed", "0002-01-05", [2, 0, 5]],
	] as const)(
		"for %s as that day of the calendar",
		async (_picked, sent, [year, month, day]) => {
			const picked = new Date(2026, 0, 1, 0, 30);
			picked.setFullYear(year, month, day);
			open();
			await pickAndWait(dayjs(picked));

			expect(asked.map(({ choices }) => choices.targetDate)).toEqual([sent]);
		},
	);

	it("without a target while the day is only half typed", async () => {
		open();
		type("12");
		await pickAndWait(dayjs(new Date(Number.NaN)));

		expect(asked.map(({ choices }) => choices)).toEqual([
			expect.objectContaining({ remainingItems: 12, targetDate: null }),
		]);
		expect(page.showError).not.toHaveBeenCalled();
	});

	it("for the work left in all the chosen Features together", async () => {
		open();
		switchTo("Features");
		chooseFeature("Checkout");
		chooseFeature("Invoices");
		await pass(TYPING_STOPS);

		expect(asked.map(({ choices }) => choices.remainingItems)).toEqual([13]);
	});

	it("nothing for Features that have no work left", async () => {
		open();
		pick(halfPastMidnight(10, 16));
		switchTo("Features");
		chooseFeature("Archive");
		await pass(TYPING_STOPS);

		expect(asked).toHaveLength(0);
	});

	it("with the unit's filter until the reader switches it off, and again without it", async () => {
		open(true);
		await typeAndWait("12");
		fireEvent.click(screen.getByLabelText(/^Use filtered/));
		await pass(TYPING_STOPS);

		expect(asked.map(({ choices }) => choices.filter === "OFF")).toEqual([
			false,
			true,
		]);
	});
});

describe("The manual forecast shows", () => {
	it("the answered days and counts under the number and the day they were asked for", async () => {
		open();
		type("12");
		await pickAndWait(halfPastMidnight(10, 16));
		await answer(0, withTarget());

		expect(headings().map(({ textContent }) => textContent)).toEqual([
			"When will 12 Work Items be done?",
		]);
		expect(screen.getByText("10/24/2026")).toBeInTheDocument();
		expect(
			screen.getByText(
				"How Many Work Items will you get done till 10/16/2026?",
			),
		).toBeInTheDocument();
		expect(screen.getByText("4 Work Items")).toBeInTheDocument();
		expect(
			screen.getByText("Likelihood to close 12 Items by 10/16/2026:"),
		).toBeInTheDocument();
		expect(screen.getByText("18.10%")).toBeInTheDocument();
	});

	it("each day and each count with the chance it was answered with", async () => {
		const [likely] = forecast().unit.manualForecast.dates;
		open();
		type("12");
		await pickAndWait(halfPastMidnight(10, 16));
		await answer(
			0,
			withTarget({
				dates: [
					{ ...likely, percentile: 50, expectedDate: "2026-10-20" },
					likely,
				],
				itemCounts: [
					{ percentile: 50, count: 7 },
					{ percentile: 85, count: 4 },
				],
			}),
		);

		expect(await chanceOf("10/20/2026")).toBe("Risky (50% Chance)");
		expect(await chanceOf("10/24/2026")).toBe("Confident (85% Chance)");
		expect(await chanceOf("7 Work Items")).toBe("Risky (50% Chance)");
		expect(await chanceOf("4 Work Items")).toBe("Confident (85% Chance)");
	});

	it("no likelihood when there is too little data to trust one", async () => {
		open();
		type("12");
		await pickAndWait(halfPastMidnight(10, 16));
		await answer(0, withTarget({ hasSufficientData: false }));

		expect(screen.getByText("When will 12 Work Items be done?")).toBeVisible();
		expect(screen.getByText(/^Not enough data/)).toBeInTheDocument();
		expect(screen.queryByText("18.10%")).not.toBeInTheDocument();
	});

	it("that a day lies further away than the forecast looks", async () => {
		open();
		await typeAndWait("12");
		const [day] = forecast().unit.manualForecast.dates;
		await answer(
			0,
			forecast({ dates: [{ ...day, beyondHorizon: true, horizonYears: 10 }] }),
		);

		expect(screen.getByText("More than 10 years")).toBeInTheDocument();
		expect(screen.queryByText("10/24/2026")).not.toBeInTheDocument();
	});

	it("only the answer to the newest number when an older one comes last", async () => {
		open();
		await typeAndWait("5");
		await typeAndWait("12");
		await answer(1);
		await answer(0);

		expect(headings().map(({ textContent }) => textContent)).toEqual([
			"When will 12 Work Items be done?",
		]);
	});

	it.each([
		["the number is cleared", ""],
		["the number is zero", "0"],
	])("nothing more once %s, and asks nothing", async (_input, items) => {
		open();
		await typeAndWait("12");
		await answer(0);
		expect(headings()).toHaveLength(1);

		await typeAndWait(items);
		expect(headings()).toHaveLength(0);
		expect(asked).toHaveLength(1);
	});

	it("nothing more as soon as the reader switches between a number and Features", async () => {
		open();
		await typeAndWait("12");
		await answer(0);
		switchTo("Features");
		expect(headings()).toHaveLength(0);

		chooseFeature("Checkout");
		await pass(TYPING_STOPS);
		await answer(1);
		expect(headings()).toHaveLength(1);

		switchTo("Manual");
		expect(headings()).toHaveLength(0);
	});

	it("nothing when the answer comes after the number was cleared", async () => {
		open();
		await typeAndWait("12");
		await typeAndWait("");
		await answer(0);

		expect(headings()).toHaveLength(0);
	});

	it("nothing of the unit the reader has left", async () => {
		const { goToUnit } = open();
		await typeAndWait("12");
		goToUnit(8);
		await answer(0);

		expect(headings()).toHaveLength(0);
	});
});

describe("A manual forecast that fails", () => {
	it.each([
		[
			"the reason",
			new Error("The server cannot be reached."),
			"The server cannot be reached.",
		],
		[
			"to try again when there is no reason",
			"gone",
			"Failed to run manual forecast. Please try again.",
		],
	])(
		"says %s and leaves the last result under its own number and day",
		async (_message, reason, message) => {
			open();
			type("5");
			await pickAndWait(halfPastMidnight(10, 16));
			await answer(0, withTarget());
			type("12");
			await pickAndWait(halfPastMidnight(11, 20));
			await fail(1, reason);

			expect(page.showError.mock.calls.map(([text]) => text)).toEqual([
				message,
			]);
			expect(
				screen.getByText("When will 5 Work Items be done?"),
			).toBeInTheDocument();
			expect(
				screen.getByText(
					"How Many Work Items will you get done till 10/16/2026?",
				),
			).toBeInTheDocument();
			expect(
				screen.getByText("Likelihood to close 5 Items by 10/16/2026:"),
			).toBeInTheDocument();
		},
	);

	it("says nothing when a newer number has been asked for since", async () => {
		open();
		await typeAndWait("5");
		await typeAndWait("12");
		await fail(0, new Error("Too late."));

		expect(page.showError).not.toHaveBeenCalled();
	});
});

describe("The use of the manual forecast", () => {
	it("is noted when an answer has come, not when it is asked for or fails", async () => {
		open();
		await typeAndWait("5");
		await fail(0, new Error("The server cannot be reached."));
		await typeAndWait("12");
		expect(page.report).not.toHaveBeenCalled();

		await answer(1);
		expect(page.report.mock.calls).toEqual([
			[{ name: UsageDataEventName.TeamManualForecastRun }],
		]);
	});
});
