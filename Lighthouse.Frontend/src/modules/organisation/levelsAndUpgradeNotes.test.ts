import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import {
	act,
	fireEvent,
	render,
	renderHook,
	screen,
	waitFor,
	within,
} from "@testing-library/react";
import { AxiosError, type InternalAxiosRequestConfig } from "axios";
import { createElement, type FunctionComponent, type ReactNode } from "react";
import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { pageFreshQueryKey } from "../../hooks/pageFreshQueryKey";
import { useLevels } from "../../hooks/useLevels";
import LevelsBox from "../../pages/Settings/Organization/LevelsBox";
import UpgradeNotesBox from "../../pages/Settings/Organization/UpgradeNotesBox";
import { useTopLevelChanges } from "../../pages/Settings/Organization/useTopLevelChanges";
import {
	ApiServiceContext,
	getApiServices,
} from "../../services/Api/ApiServiceContext";
import { TerminologyProvider } from "../../services/TerminologyContext";

// Stands in for the server at the last step before the network, so the question and the reading of the answer are the real ones.
const server = await vi.hoisted(async () => {
	const { default: realAxios } = await import("axios");
	const answer = vi.fn();
	realAxios.defaults.adapter = answer;
	return answer;
});

vi.mock("../../services/UsageData/usageDataReporter", async (original) => ({
	...(await original()),
	useUsageDataReporter: () => vi.fn(),
}));

interface Sent {
	query: string;
	variables: Record<string, unknown>;
}

const squads = {
	level: 1,
	ordinal: 1,
	unitSingular: "Squad",
	unitPlural: "Squads",
	itemSingular: "Story",
	itemPlural: "Stories",
	unitCount: 3,
};

const tribes = {
	level: 2,
	ordinal: 2,
	unitSingular: "Tribe",
	unitPlural: "Tribes",
	itemSingular: "Epic",
	itemPlural: "Epics",
	unitCount: 0,
};

const programs = {
	unitSingular: "Program",
	unitPlural: "Programs",
	itemSingular: "Change",
	itemPlural: "Changes",
};

const mappedOn: Record<number, string[]> = { 1: ["Jira prod"], 2: [] };

const upgradeNotes = {
	needsItemTypes: [
		{ level: 2, unitId: 12, unitName: "Platform", connectionName: "Jira" },
	],
	typesOnBothLevels: [{ connectionId: 3, connectionName: "Jira", type: "Bug" }],
	movedItems: [
		{
			referenceId: "FTR-1",
			itemName: "Pay by card",
			lostByName: "Loser",
			holderName: "Holder",
			leftDeliveries: ["July"],
		},
	],
};

const asked: Sent[] = [];
const restAsked: string[] = [];
let readsFail = false;
let refusal: { reason: string; message: string } | null = null;
let held = [squads, tribes];
let dismissed = false;
let isSystemAdmin = true;

const accept = (change: string, variables: Record<string, unknown>) => {
	const { level, ...names } = variables;
	if (change === "renameLevel") {
		held = held.map((one) =>
			one.level === level ? { ...one, ...names } : one,
		);
	}
	if (change === "addLevel") {
		held = [
			...held,
			{ ...programs, ...names, level: 3, ordinal: 3, unitCount: 0 },
		];
	}
	if (change === "removeLevel") {
		held = held.filter((one) => one.level !== level);
	}
	if (change === "dismissUpgradeNote") {
		dismissed = true;
	}
};

const answerTo = ({ query, variables }: Sent) => {
	const change =
		/\b(addLevel|renameLevel|removeLevel|dismissUpgradeNote)\b/.exec(
			query,
		)?.[1];
	if (change) {
		if (!refusal) {
			accept(change, variables);
		}
		return { data: { [change]: { refusal } } };
	}
	if (/\bterminology\b/.test(query)) {
		return { data: { terminology: [] } };
	}
	const levels = /\blevels\b/.test(query);
	const notes = /\bupgradeNotes\b/.test(query);
	if (readsFail || !(levels || notes)) {
		return { errors: [{ message: "Unexpected Execution Error" }] };
	}
	return {
		data: {
			...(levels && {
				levels: held.map((one) => ({
					...(/\bunitPlural\b/.test(query) ? one : { level: one.level }),
					...(/\bmappedOn\b/.test(query) && {
						mappedOn: mappedOn[one.level] ?? [],
					}),
				})),
			}),
			...(notes && {
				upgradeNotes: {
					...upgradeNotes,
					typesOnBothLevels: dismissed ? [] : upgradeNotes.typesOnBothLevels,
				},
			}),
		},
	};
};

const restAnswerTo = (url: string): unknown => {
	if (url === "/license") {
		return { hasLicense: true, isValid: true, canUsePremiumFeatures: true };
	}
	if (url === "/authorization/my-summary") {
		return {
			isRbacEnabled: true,
			isSystemAdmin,
			canCreateTeam: true,
			canCreatePortfolio: true,
		};
	}
	return undefined;
};

beforeEach(() => {
	asked.length = 0;
	restAsked.length = 0;
	readsFail = false;
	refusal = null;
	held = [squads, tribes];
	dismissed = false;
	isSystemAdmin = true;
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
		const known = restAnswerTo(config.url ?? "");
		if (known) {
			return Promise.resolve({ ...answer, data: JSON.stringify(known) });
		}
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

const timesTheLevelsWereRead = () =>
	asked.filter(
		({ query }) =>
			!/\bmutation\b/.test(query) &&
			/\blevels\b/.test(query) &&
			/\bunitPlural\b/.test(query),
	).length;

const askedOverRest = () =>
	restAsked.filter(
		(url) => url.startsWith("/levels") && !url.includes("/units"),
	);

const theApp = () => {
	const queryClient = new QueryClient({
		defaultOptions: { queries: { retry: false } },
	});
	const services = getApiServices();
	const wrapper = ({ children }: { children?: ReactNode }) =>
		createElement(
			QueryClientProvider,
			{ client: queryClient },
			createElement(
				ApiServiceContext.Provider,
				{ value: services },
				createElement(
					TerminologyProvider,
					null,
					createElement(MemoryRouter, null, children),
				),
			),
		);
	return { queryClient, wrapper };
};

const show = (box: FunctionComponent) =>
	render(createElement(box), { wrapper: theApp().wrapper });

const click = (within_: ReturnType<typeof within>, name: string | RegExp) =>
	fireEvent.click(within_.getByRole("button", { name }));

describe("the levels every page names", () => {
	it("are read over GraphQL and kept as before", async () => {
		const { queryClient, wrapper } = theApp();

		const { result } = renderHook(() => useLevels(), { wrapper });

		await waitFor(() =>
			expect(result.current.answer).toEqual([squads, tribes]),
		);
		expect(result.current.hasLevelAbove).toBe(true);
		const kept = queryClient
			.getQueryCache()
			.find({ queryKey: pageFreshQueryKey(["levels"]) });
		expect(kept?.observers[0]?.options.staleTime).toBe(
			Number.POSITIVE_INFINITY,
		);
		expect(kept?.options.gcTime ?? 5 * 60 * 1000).toBe(5 * 60 * 1000);
		expect(askedOverRest()).toEqual([]);
	});

	it("are said not to be readable, and are shown once they can be read", async () => {
		readsFail = true;
		show(LevelsBox);

		await screen.findByText("Could not load the levels.");
		expect(timesTheLevelsWereRead()).toBe(1);
		readsFail = false;
		fireEvent.click(screen.getByText("Try again"));

		await screen.findByText("Squad · Squads");
	});

	it("say which connections map them", async () => {
		show(LevelsBox);

		const table = within(await screen.findByRole("table", { name: "Levels" }));

		await table.findByText("Jira prod");
		expect(table.getByText("not set up yet")).toBeInTheDocument();
		expect(sentFor("mappedOn").length).toBeGreaterThan(0);
		expect(askedOverRest()).toEqual([]);
	});
});

const theRowOf = async (units: string) =>
	within((await screen.findByText(units)).closest("tr") as HTMLElement);

const theOpenDialog = async () => within(await screen.findByRole("dialog"));

describe("renaming a level", () => {
	it.each([
		["closes and reads the levels again when accepted", null],
		[
			"says it could not be saved when refused",
			{ reason: "NOT_PREMIUM", message: "Premium is needed." },
		],
	])("%s", async (_, answered) => {
		refusal = answered;
		show(LevelsBox);
		const row = await theRowOf("Tribe · Tribes");
		await waitFor(() =>
			expect(row.getByRole("button", { name: "Edit" })).toBeEnabled(),
		);
		click(row, "Edit");
		const dialog = await theOpenDialog();
		fireEvent.change(dialog.getByLabelText("Name (plural)"), {
			target: { value: "Clans" },
		});

		click(dialog, "Save");

		if (answered) {
			await dialog.findByText("Could not save. Try again.");
			expect(screen.getByText("Tribe · Tribes")).toBeInTheDocument();
		} else {
			await screen.findByText("Tribe · Clans");
			await waitFor(() => expect(screen.queryByRole("dialog")).toBeNull());
		}
		expect(sentFor("renameLevel")).toEqual([
			{
				level: 2,
				unitSingular: "Tribe",
				unitPlural: "Clans",
				itemSingular: "Epic",
				itemPlural: "Epics",
			},
		]);
	});
});

describe("adding a level", () => {
	it.each([
		["shows it when accepted", null],
		[
			"shows the server's sentence when refused",
			{ reason: "NOT_PREMIUM", message: "More than two levels need Premium." },
		],
	])("%s, and reads the levels again", async (_, answered) => {
		refusal = answered;
		show(LevelsBox);
		fireEvent.click(await screen.findByText("+ Add a level above Tribes"));
		const dialog = await theOpenDialog();
		for (const [label, value] of [
			["Name (singular)", programs.unitSingular],
			["Name (plural)", programs.unitPlural],
			["Item name (singular)", programs.itemSingular],
			["Item name (plural)", programs.itemPlural],
		]) {
			fireEvent.change(dialog.getByLabelText(label), { target: { value } });
		}
		const readBefore = timesTheLevelsWereRead();

		click(dialog, "Add");

		if (answered) {
			await dialog.findByText(answered.message);
		} else {
			await screen.findByText("Program · Programs");
		}
		await waitFor(() =>
			expect(timesTheLevelsWereRead()).toBeGreaterThan(readBefore),
		);
		expect(sentFor("addLevel")).toEqual([programs]);
	});
});

describe("removing a level", () => {
	it.each([
		["takes it off the table", null, true],
		[
			"reads the levels again when it still holds units",
			{ reason: "LEVEL_HOLDS_UNITS", message: "Delete the units first." },
			true,
		],
		[
			"leaves the levels as read on any other refusal",
			{ reason: "NOT_FOUND", message: "There is no such level." },
			false,
		],
	])("%s", async (_, answered, readAgain) => {
		refusal = answered;
		show(LevelsBox);
		const row = await theRowOf("Tribe · Tribes");
		await waitFor(() =>
			expect(row.getByRole("button", { name: "Remove" })).toBeEnabled(),
		);
		click(row, "Remove");
		const dialog = await theOpenDialog();
		const readBefore = timesTheLevelsWereRead();

		click(dialog, "Remove");

		if (answered) {
			await dialog.findByText("Could not save. Try again.");
		} else {
			await waitFor(() =>
				expect(screen.queryByText("Tribe · Tribes")).toBeNull(),
			);
		}
		await waitFor(() =>
			expect(timesTheLevelsWereRead() > readBefore).toBe(readAgain),
		);
		expect(sentFor("removeLevel")).toEqual([{ level: 2 }]);
	});

	it("takes the level above the leaf units when no row was chosen", async () => {
		const { result } = renderHook(() => useTopLevelChanges(true, () => {}), {
			wrapper: theApp().wrapper,
		});

		await act(() => result.current.removeTheLevel());

		expect(sentFor("removeLevel")).toEqual([{ level: 2 }]);
	});
});

describe("the notes after an upgrade", () => {
	it("are asked for a System Admin only", async () => {
		isSystemAdmin = false;
		const viewer = show(UpgradeNotesBox);
		await waitFor(() =>
			expect(restAsked).toContain("/authorization/my-summary"),
		);
		await act(() => new Promise((done) => setTimeout(done, 0)));
		expect(sentFor("upgradeNotes")).toEqual([]);
		viewer.unmount();

		isSystemAdmin = true;
		show(UpgradeNotesBox);

		await screen.findByText(/Platform \(Jira\) reads no/);
		expect(screen.getByRole("link", { name: "Open settings" })).toHaveAttribute(
			"href",
			"/levels/2/units/12/settings",
		);
		expect(screen.getByText(/On Jira, Bug is a/)).toBeInTheDocument();
		expect(
			screen.getByText(/FTR-1 Pay by card now belongs to Holder only/),
		).toHaveTextContent("July");
		expect(askedOverRest()).toEqual([]);
	});

	it("are said not to be readable, and are shown once they can be read", async () => {
		readsFail = true;
		show(UpgradeNotesBox);

		await screen.findByText("Could not load the upgrade notes.");
		expect(sentFor("upgradeNotes")).toHaveLength(1);
		readsFail = false;
		fireEvent.click(screen.getByText("Try again"));

		await screen.findByText(/On Jira, Bug is a/);
	});

	it.each([
		["leaves when accepted", null],
		[
			"stays when refused",
			{ reason: "NOT_FOUND", message: "There is no such note." },
		],
	])("a dismissed type line %s", async (_, answered) => {
		refusal = answered;
		show(UpgradeNotesBox);
		await screen.findByText(/On Jira, Bug is a/);

		fireEvent.click(screen.getByText("Dismiss"));

		if (answered) {
			await screen.findByText("Could not save. Try again.");
			expect(screen.getByText(/On Jira, Bug is a/)).toBeInTheDocument();
		} else {
			await waitFor(() => expect(sentFor("upgradeNotes")).toHaveLength(2));
			expect(screen.queryByText(/On Jira, Bug is a/)).toBeNull();
		}
		expect(sentFor("dismissUpgradeNote")).toEqual([
			{ connectionId: 3, type: "Bug" },
		]);
	});
});
