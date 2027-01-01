import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import type { InternalAxiosRequestConfig } from "axios";
import { describe, expect, it, vi } from "vitest";
import type { ILevel } from "../../../models/Levels/Level";
import { useConnections } from "../../../modules/connections";
import { ConnectionsApi } from "../../../modules/connections/ConnectionsApi";
import ConnectionAdditionalFields from "../../../pages/Settings/Organization/ConnectionAdditionalFields";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import {
	createMockApiServiceContext,
	createMockLevelService,
} from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import UpdateQuestion, { type WhyUpdate } from "./UpdateQuestion";

// Stands in for the server at the last step before the network.
const server = await vi.hoisted(async () => {
	const { default: realAxios } = await import("axios");
	const answer = vi.fn();
	realAxios.defaults.adapter = answer;
	return answer;
});

vi.mock("../../../services/TerminologyContext", () => ({
	useTerminology: () => ({
		getTerm: (key: string) =>
			({
				team: "Party",
				teams: "Parties",
				portfolio: "Family",
				portfolios: "Families",
			})[key] ?? key,
	}),
}));
vi.mock("../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({
		licenseStatus: { canUsePremiumFeatures: true },
	}),
}));

// Plurals that are not the singular with an "s", so a word put together in the text is caught.
const aLevel = (
	level: number,
	unitSingular: string,
	unitPlural: string,
): ILevel => ({
	level,
	ordinal: level,
	unitSingular,
	unitPlural,
	itemSingular: "Goal",
	itemPlural: "Goals",
	unitCount: 1,
});

const THREE_LEVELS = [
	aLevel(1, "Party", "Parties"),
	aLevel(2, "Family", "Families"),
	aLevel(3, "Strategy", "Strategies"),
];

const servicesWith = (
	getLevels: () => Promise<ILevel[]>,
	overrides: Parameters<typeof createMockApiServiceContext>[0] = {},
) =>
	createMockApiServiceContext({
		...overrides,
		levelService: { ...createMockLevelService(), getLevels },
	});

const theBody = (everyone: string) =>
	`You changed the Additional Fields. Their values only fill in once ${everyone} on this connection has been updated. Save only: they fill in with the next scheduled update instead.`;

type PerLevel = { level: number; unitCount: number }[];

const askAbout = (perLevel: PerLevel, getLevels: () => Promise<ILevel[]>) => {
	const queries = new QueryClient({
		defaultOptions: { queries: { retry: false } },
	});
	render(
		<QueryClientProvider client={queries}>
			<ApiServiceContext.Provider value={servicesWith(getLevels)}>
				<UpdateQuestion
					open
					why={{ because: "fields", perLevel } as WhyUpdate}
					onUpdate={async () => {}}
					onSaveOnly={async () => {}}
					onCancel={() => {}}
				/>
			</ApiServiceContext.Provider>
		</QueryClientProvider>,
	);
	return queries;
};

const theQuestionReads = async (title: string, everyone: string) => {
	await waitFor(() =>
		expect(screen.getByRole("dialog")).toHaveAccessibleName(title),
	);
	expect(screen.getByRole("dialog")).toHaveAccessibleDescription(
		theBody(everyone),
	);
};

describe("The question before an update, after an Additional Field changed", () => {
	it.each([
		{
			used: "on three levels",
			levels: THREE_LEVELS,
			perLevel: [
				{ level: 1, unitCount: 3 },
				{ level: 2, unitCount: 2 },
				{ level: 3, unitCount: 1 },
			],
			title: "Update 3 Parties, 2 Families and 1 Strategy?",
			everyone: "each Party, Family and Strategy",
		},
		{
			used: "with none on the middle level",
			levels: THREE_LEVELS,
			perLevel: [
				{ level: 1, unitCount: 1 },
				{ level: 2, unitCount: 0 },
				{ level: 3, unitCount: 4 },
			],
			title: "Update 1 Party and 4 Strategies?",
			everyone: "each Party and Strategy",
		},
		{
			used: "on the highest level only",
			levels: THREE_LEVELS,
			perLevel: [{ level: 3, unitCount: 2 }],
			title: "Update 2 Strategies?",
			everyone: "each Strategy",
		},
		{
			used: "in an organisation with one level",
			levels: THREE_LEVELS.slice(0, 1),
			perLevel: [{ level: 1, unitCount: 2 }],
			title: "Update 2 Parties?",
			everyone: "each Party",
		},
	])(
		"counts each level apart for a connection used $used",
		async ({ levels, perLevel, title, everyone }) => {
			askAbout(perLevel, async () => levels);

			await theQuestionReads(title, everyone);
		},
	);

	it.each([
		{
			levelsAre: "still loading",
			answer: () => new Promise<never>(() => {}),
			stillAsking: 1,
		},
		{
			levelsAre: "impossible to read",
			answer: () => Promise.reject(new Error("The levels could not be read")),
			stillAsking: 0,
		},
	])(
		"names no unit while the levels are $levelsAre",
		async ({ answer, stillAsking }) => {
			const getLevels = vi.fn(answer);
			const queries = askAbout(
				[
					{ level: 1, unitCount: 3 },
					{ level: 3, unitCount: 1 },
				],
				getLevels,
			);

			// No page waits for a word.
			expect(screen.getByRole("dialog")).toHaveAccessibleName("Update all?");
			// A failed read has to have arrived, or it looks like one still on its way.
			await waitFor(() => {
				expect(getLevels).toHaveBeenCalled();
				expect(queries.isFetching()).toBe(stillAsking);
			});
			await theQuestionReads("Update all?", "everything");
		},
	);

	it("counts what the server says uses the connection on each level", async () => {
		const usedBy = {
			leafUnits: 3,
			upperUnits: 3,
			levels: [
				{ level: 1, unitCount: 3 },
				{ level: 2, unitCount: 2 },
				{ level: 3, unitCount: 1 },
			],
		};
		// As the real server, it answers the counts per level only to a question that asks for them.
		server.mockImplementation((config: InternalAxiosRequestConfig) => {
			const { query } = JSON.parse(config.data as string) as { query: string };
			const asksPerLevel = /usedBy\s*\{[^}]*\blevels\s*\{/.test(query);
			const connection = {
				id: 1,
				name: "Jira prod",
				tracker: "JIRA",
				highestPlace: null,
				defaults: {},
				supportedDefaults: [],
				signIn: {
					method: "jira.cloud",
					needsReconnect: false,
					needsConsent: false,
				},
				usedBy: asksPerLevel ? usedBy : { leafUnits: 3, upperUnits: 3 },
				additionalFields: [],
				writeBackMappings: [],
			};
			return Promise.resolve({
				data: JSON.stringify({ data: { connections: [connection] } }),
				status: 200,
				statusText: "",
				headers: { "content-type": "application/json" },
				config,
			});
		});
		const connectionsApi = {
			getConnections: () => new ConnectionsApi().getConnections(),
			getAdditionalFields: async () => ({
				fields: [{ id: 11, displayName: "Caused by", reference: "cf_1" }],
				concurrencyToken: "token-1",
			}),
		} as unknown as ConnectionsApi;
		const TheStoredConnection = () => {
			const list = useConnections();
			return list.status === "ready" ? (
				<ConnectionAdditionalFields connection={list.connections[0]} />
			) : null;
		};
		renderWithQueryClient(
			<ApiServiceContext.Provider
				value={servicesWith(async () => THREE_LEVELS, { connectionsApi })}
			>
				<TheStoredConnection />
			</ApiServiceContext.Provider>,
		);
		await screen.findByText("Caused by");

		fireEvent.click(screen.getByRole("button", { name: "delete" }));

		await theQuestionReads(
			"Update 3 Parties, 2 Families and 1 Strategy?",
			"each Party, Family and Strategy",
		);
	});
});
