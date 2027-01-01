import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { renderHook, waitFor } from "@testing-library/react";
import type { ReactNode } from "react";
import { describe, expect, it, vi } from "vitest";
import type { ILevel } from "../models/Levels/Level";
import { TEAM_LEVEL } from "../models/Mapping/UnitLevel";
import {
	ApiServiceContext,
	type IApiServiceContext,
} from "../services/Api/ApiServiceContext";
import { TerminologyProvider } from "../services/TerminologyContext";
import {
	createMockApiServiceContext,
	createMockOrganisationApi,
} from "../tests/MockApiServiceProvider";
import { useLevelItemWords } from "./useLevelItemWords";

const configuredTerms = [
	["feature", "Feature", "Bet"],
	["features", "Features", "Bets"],
].map(([key, defaultValue, value], index) => ({
	id: index + 1,
	key,
	defaultValue,
	description: key,
	value,
}));

const aLevel = (
	level: number,
	itemSingular: string,
	itemPlural: string,
): ILevel => ({
	level,
	ordinal: level,
	unitSingular: `Unit ${level}`,
	unitPlural: `Units ${level}`,
	itemSingular,
	itemPlural,
	unitCount: 1,
});

const teams = aLevel(TEAM_LEVEL, "Task", "Tasks");
const initiatives = aLevel(2, "Epic", "Epics");
const programs = aLevel(3, "Change", "Changes");

const itemWordsWith = (levels: () => Promise<ILevel[]>) => {
	const terminologyService = createMockOrganisationApi();
	terminologyService.getTerminology = vi
		.fn()
		.mockResolvedValue(configuredTerms);
	const context: IApiServiceContext = createMockApiServiceContext({
		organisationApi: terminologyService,
		levelService: { getLevels: vi.fn().mockImplementation(levels) },
	});
	const queryClient = new QueryClient({
		defaultOptions: { queries: { retry: false } },
	});
	const wrapper = ({ children }: { children: ReactNode }) => (
		<QueryClientProvider client={queryClient}>
			<ApiServiceContext.Provider value={context}>
				<TerminologyProvider>{children}</TerminologyProvider>
			</ApiServiceContext.Provider>
		</QueryClientProvider>
	);
	return renderHook(() => useLevelItemWords(), { wrapper });
};

describe("the item words of a level", () => {
	it("stand in as the Feature terms, sized by Work Items, before the levels are read", async () => {
		const { result } = itemWordsWith(() => new Promise<ILevel[]>(() => {}));

		await waitFor(() =>
			expect(result.current(programs.level)).toEqual({
				itemSingular: "Bet",
				itemPlural: "Bets",
				childItemPlural: "Work Items",
				hasDefaultSize: false,
				sizedBy: null,
			}),
		);
	});

	it("name the Teams' items as Work Items, not Features, before the levels are read", async () => {
		const { result } = itemWordsWith(() => new Promise<ILevel[]>(() => {}));

		await waitFor(() =>
			expect(result.current(TEAM_LEVEL)).toEqual({
				itemSingular: "Work Item",
				itemPlural: "Work Items",
				childItemPlural: "Work Items",
				hasDefaultSize: false,
				sizedBy: null,
			}),
		);
	});

	it("are sized by Work Items right above the Teams and by the items one level below further up", async () => {
		const { result } = itemWordsWith(() =>
			Promise.resolve([teams, initiatives, programs]),
		);

		await waitFor(() =>
			expect(result.current(programs.level)).toEqual({
				itemSingular: "Change",
				itemPlural: "Changes",
				childItemPlural: "Epics",
				hasDefaultSize: false,
				sizedBy: { singular: "Epic", plural: "Epics" },
			}),
		);
		expect(result.current(initiatives.level)).toEqual({
			itemSingular: "Epic",
			itemPlural: "Epics",
			childItemPlural: "Tasks",
			hasDefaultSize: true,
			sizedBy: null,
		});
	});

	it("are sized by the nearest level below whatever order the levels come in, and by nothing at the Teams", async () => {
		const portfolios = aLevel(4, "Bet", "Bets");
		const { result } = itemWordsWith(() =>
			Promise.resolve([programs, portfolios, teams, initiatives]),
		);

		await waitFor(() =>
			expect(result.current(portfolios.level).sizedBy).toEqual({
				singular: "Change",
				plural: "Changes",
			}),
		);
		expect(result.current(TEAM_LEVEL)).toEqual({
			itemSingular: "Task",
			itemPlural: "Tasks",
			childItemPlural: "Work Items",
			hasDefaultSize: false,
			sizedBy: null,
		});
	});

	it("tell the level with a default size by its place, not by its id", async () => {
		const placed = [
			teams,
			{ ...aLevel(5, "Epic", "Epics"), ordinal: 2 },
			{ ...aLevel(2, "Goal", "Goals"), ordinal: 3 },
			{ ...aLevel(3, "Theme", "Themes"), ordinal: 4 },
		];
		const { result } = itemWordsWith(() => Promise.resolve(placed));

		await waitFor(() =>
			expect(result.current(5)).toMatchObject({
				childItemPlural: "Tasks",
				hasDefaultSize: true,
				sizedBy: null,
			}),
		);
		expect(result.current(2)).toMatchObject({
			childItemPlural: "Epics",
			hasDefaultSize: false,
		});
		expect(result.current(3)).toMatchObject({
			childItemPlural: "Goals",
			hasDefaultSize: false,
		});
	});
});
