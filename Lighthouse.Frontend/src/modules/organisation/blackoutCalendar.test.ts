import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { AxiosError, type InternalAxiosRequestConfig } from "axios";
import { createElement } from "react";
import { beforeEach, expect, it, vi } from "vitest";
import BlackoutSettings from "../../pages/Settings/System/BlackoutSettings";
import {
	ApiServiceContext,
	getApiServices,
} from "../../services/Api/ApiServiceContext";
import { january, leafUnit } from "../../tests/flowMetricsHarness";
import { KeptReads } from "../flow-metrics";

// Stands in for the server at the last step before the network, so the question and the reading of the answer are the real ones.
const server = await vi.hoisted(async () => {
	const { default: realAxios } = await import("axios");
	const answer = vi.fn();
	realAxios.defaults.adapter = answer;
	return answer;
});

interface Sent {
	query: string;
	variables: Record<string, unknown>;
}

const christmas = {
	id: 11,
	start: "2026-12-24",
	end: "2026-12-26",
	description: "Christmas",
};

const planning = {
	id: 21,
	weekdays: ["MONDAY", "SUNDAY"],
	intervalWeeks: 2,
	start: "2026-02-02",
	end: null,
	description: "Planning",
	summary: "Every Monday, Sunday, every 2 weeks",
};

const asked: Sent[] = [];
const restAsked: string[] = [];
let readsFail = false;
let refusal: { reason: string; message: string } | null = null;
let changed = false;

const answerTo = ({ query }: Sent) => {
	const change =
		/\b((?:create|edit|delete)(?:BlackoutPeriod|RecurringBlackoutRule))\b/.exec(
			query,
		)?.[1];
	if (change) {
		changed = refusal === null;
		return { data: { [change]: { refusal } } };
	}
	const periods = /\bblackoutPeriods\b/.test(query);
	if (/\bblackoutDays\(/.test(query))
		return { data: { blackoutDays: [christmas.start] } };
	const rules = /\brecurringBlackoutRules\b/.test(query);
	if (readsFail || !(periods || rules)) {
		return { errors: [{ message: "Unexpected Execution Error" }] };
	}
	// After an accepted change the server holds other entries, so a screen that does not ask again is seen.
	return {
		data: {
			...(periods && {
				blackoutPeriods: [
					changed ? { ...christmas, description: "Read again" } : christmas,
				],
			}),
			...(rules && {
				recurringBlackoutRules: [
					changed ? { ...planning, summary: "Read again" } : planning,
				],
			}),
		},
	};
};

beforeEach(() => {
	asked.length = 0;
	restAsked.length = 0;
	readsFail = false;
	refusal = null;
	changed = false;
	vi.spyOn(console, "error").mockImplementation(() => {});
	server.mockImplementation((config: InternalAxiosRequestConfig) => {
		const answer = {
			status: 200,
			statusText: "",
			headers: { "content-type": "application/json" },
			config,
		};
		if (config.url === "/graphql") {
			const sent: Sent = JSON.parse(config.data);
			asked.push(sent);
			return Promise.resolve({
				...answer,
				data: JSON.stringify(answerTo(sent)),
			});
		}
		restAsked.push(config.url ?? "");
		return Promise.reject(
			new AxiosError("Not found", "ERR_BAD_REQUEST", config, null, {
				...answer,
				status: 404,
				data: "",
			}),
		);
	});
});

const sentFor = (field: string) =>
	asked
		.filter(({ query }) => new RegExp(`\\b${field}\\b`).test(query))
		.map(({ variables }) => variables);

const theSettings = () =>
	render(
		createElement(
			ApiServiceContext.Provider,
			{ value: getApiServices() },
			createElement(BlackoutSettings, { isPremium: true }),
		),
	);

const click = async (testId: string) =>
	fireEvent.click(await screen.findByTestId(testId));

const type = (testId: string, value: string) => {
	const input = screen.getByTestId(testId).querySelector("input");
	if (!input) {
		throw new Error(`There is no field ${testId}.`);
	}
	fireEvent.change(input, { target: { value } });
};

it("lists the days and rules the server holds, on the calendar day it names", async () => {
	theSettings();

	await screen.findByText("2026-12-24 → 2026-12-26");
	expect(screen.getByText("Christmas")).toBeTruthy();
	expect(screen.getByText(planning.summary)).toBeTruthy();
	expect(restAsked).toEqual([]);
});

it("says the calendar could not be loaded when the server does not answer it", async () => {
	readsFail = true;

	theSettings();

	await screen.findByText("Failed to load blackout periods or recurring rules");
	expect(sentFor("blackoutPeriods")).toHaveLength(1);
});

const changes = [
	{
		change: "a new period",
		field: "createBlackoutPeriod",
		make: async () => {
			await click("add-blackout-period-button");
			type("blackout-start-date", "2026-10-05");
			type("blackout-end-date", "2026-10-09");
			type("blackout-description", "Offsite");
			await click("save-blackout-period");
		},
		sent: { start: "2026-10-05", end: "2026-10-09", description: "Offsite" },
		refused: "Failed to save blackout period.",
		followed: "Read again",
	},
	{
		change: "an edited period",
		field: "editBlackoutPeriod",
		make: async () => {
			await click("edit-blackout-11");
			type("blackout-end-date", "2026-12-31");
			await click("save-blackout-period");
		},
		sent: {
			id: 11,
			start: "2026-12-24",
			end: "2026-12-31",
			description: "Christmas",
		},
		refused: "Failed to save blackout period.",
		followed: "Read again",
	},
	{
		change: "a deleted period",
		field: "deleteBlackoutPeriod",
		make: async () => {
			await click("delete-blackout-11");
			await click("confirm-delete-blackout");
		},
		sent: { id: 11 },
		refused: "Failed to delete blackout period.",
		followed: "Read again",
	},
	{
		change: "a new rule",
		field: "createRecurringBlackoutRule",
		make: async () => {
			await click("add-recurring-blackout-rule-button");
			fireEvent.click(screen.getByLabelText("Friday"));
			type("recurring-start-date", "2026-11-06");
			type("recurring-end-date", "2026-11-27");
			await click("save-recurring-blackout-rule");
		},
		sent: {
			weekdays: ["FRIDAY"],
			intervalWeeks: 1,
			start: "2026-11-06",
			end: "2026-11-27",
			description: "",
		},
		refused: "The server's own words.",
		followed: "Read again",
	},
	{
		change: "an edited rule",
		field: "editRecurringBlackoutRule",
		make: async () => {
			await click("edit-recurring-blackout-21");
			fireEvent.click(screen.getByLabelText("Monday"));
			fireEvent.click(screen.getByLabelText("Wednesday"));
			await click("save-recurring-blackout-rule");
		},
		sent: {
			id: 21,
			weekdays: ["SUNDAY", "WEDNESDAY"],
			intervalWeeks: 2,
			start: "2026-02-02",
			end: null,
			description: "Planning",
		},
		refused: "The server's own words.",
		followed: "Read again",
	},
	{
		change: "a deleted rule",
		field: "deleteRecurringBlackoutRule",
		make: async () => {
			await click("delete-recurring-blackout-21");
			await click("confirm-delete-recurring-blackout");
		},
		sent: { id: 21 },
		refused: "The server's own words.",
		followed: "Read again",
	},
];

it.each(changes)(
	"sends $change and lists what the server then holds",
	async ({ field, make, sent, followed }) => {
		theSettings();

		await make();

		await screen.findByText(followed);
		expect(sentFor(field)).toEqual([sent]);
		expect(restAsked).toEqual([]);
	},
);

it.each(changes)(
	"says $change was not made when the server refuses it",
	async ({ field, make, refused }) => {
		refusal = { reason: "NOT_ACCEPTED", message: "The server's own words." };
		theSettings();

		await make();

		await screen.findByText(refused);
		expect(sentFor(field)).toHaveLength(1);
		expect(screen.queryByText("Read again")).toBeNull();
	},
);

it("gives the charts of a unit the blackout days of the server", async () => {
	const queryClient = new QueryClient({
		defaultOptions: { queries: { retry: false } },
	});

	render(
		createElement(
			QueryClientProvider,
			{ client: queryClient },
			createElement(
				ApiServiceContext.Provider,
				{ value: getApiServices() },
				createElement(KeptReads, {
					unit: leafUnit,
					range: january,
					categories: ["flow-metrics"],
					// biome-ignore lint/correctness/noChildrenProp: the type requires it, and nothing is drawn here
					children: null,
				}),
			),
		),
	);

	const held = () =>
		queryClient
			.getQueryCache()
			.findAll({ queryKey: ["flowMetrics", "blackoutDays"] })
			.map(({ state }) => state.data);
	await waitFor(() => expect(held()).toEqual([[christmas.start]]));
	expect(restAsked).not.toContain("/blackout-periods");
});
