import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { renderHook, waitFor } from "@testing-library/react";
import type { ReactNode } from "react";
import { describe, expect, it, vi } from "vitest";
import type { ILevel } from "../models/Levels/Level";
import {
	LEVEL_ABOVE_THE_LEAF_UNITS,
	TEAM_LEVEL,
} from "../models/Mapping/UnitLevel";
import {
	ApiServiceContext,
	type IApiServiceContext,
} from "../services/Api/ApiServiceContext";
import { TerminologyProvider } from "../services/TerminologyContext";
import {
	createMockApiServiceContext,
	createMockTerminologyService,
} from "../tests/MockApiServiceProvider";
import { useLevelWords } from "./useLevelWords";

const configuredTerms = [
	["team", "Team", "Squad"],
	["teams", "Teams", "Squads"],
	["portfolio", "Portfolio", "Tribe"],
	["portfolios", "Portfolios", "Tribes"],
].map(([key, defaultValue, value], index) => ({
	id: index + 1,
	key,
	defaultValue,
	description: key,
	value,
}));

const divisions: ILevel = {
	level: 3,
	ordinal: 3,
	unitSingular: "Division",
	unitPlural: "Divisions",
	itemSingular: "Work Item",
	itemPlural: "Work Items",
	unitCount: 1,
};

const wordsWith = (levels: () => Promise<ILevel[]>) => {
	const terminologyService = createMockTerminologyService();
	terminologyService.getAllTerminology = vi
		.fn()
		.mockResolvedValue(configuredTerms);
	const context: IApiServiceContext = createMockApiServiceContext({
		terminologyService,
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
	return renderHook(() => useLevelWords(), { wrapper });
};

describe("the words of a level", () => {
	it("are the ones the organisation named for that level", async () => {
		const { result } = wordsWith(() => Promise.resolve([divisions]));

		await waitFor(() =>
			expect(result.current(divisions.level)).toEqual({
				unitSingular: "Division",
				unitPlural: "Divisions",
			}),
		);
	});

	it("stand in as the Team terms for the level of the Teams while the levels cannot be read", async () => {
		const { result } = wordsWith(() => Promise.reject(new Error("away")));

		await waitFor(() =>
			expect(result.current(TEAM_LEVEL)).toEqual({
				unitSingular: "Squad",
				unitPlural: "Squads",
			}),
		);
	});

	it("stand in as the Portfolio terms for any other level while the levels cannot be read", async () => {
		const { result } = wordsWith(() => Promise.reject(new Error("away")));

		await waitFor(() =>
			expect(result.current(LEVEL_ABOVE_THE_LEAF_UNITS)).toEqual({
				unitSingular: "Tribe",
				unitPlural: "Tribes",
			}),
		);
	});
});
