import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import type { ILevel } from "../../../models/Levels/Level";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { TerminologyProvider } from "../../../services/TerminologyContext";
import {
	createMockApiServiceContext,
	createMockLevelService,
	createMockTerminologyService,
	createMockUnitService,
} from "../../../tests/MockApiServiceProvider";
import UnitSizeNote from "./UnitSizeNote";

const aLevel = (
	level: number,
	unitSingular: string,
	unitPlural: string,
	itemSingular: string,
	itemPlural: string,
): ILevel => ({
	level,
	ordinal: level,
	unitSingular,
	unitPlural,
	itemSingular,
	itemPlural,
	unitCount: 1,
});

// The organization calls its level-3 units Strategies and their items Initiatives.
const RENAMED_LEVELS: ILevel[] = [
	aLevel(1, "Team", "Teams", "Work Item", "Work Items"),
	aLevel(2, "Portfolio", "Portfolios", "Feature", "Features"),
	aLevel(3, "Strategy", "Strategies", "Initiative", "Initiatives"),
];

const STRATEGY_LEVEL = 3;

const DIGITAL = 12;

describe("The unit size note of a unit above the level right above the Teams", () => {
	it("names the unit and its items in the words of the unit's own level", async () => {
		const levelService = createMockLevelService();
		levelService.getLevels = vi.fn().mockResolvedValue(RENAMED_LEVELS);
		const unitService = {
			...createMockUnitService(),
			getUnitSize: vi.fn().mockResolvedValue({
				featureCount: 140,
				threshold: 100,
				isOverThreshold: true,
			}),
		};

		render(
			<QueryClientProvider
				client={
					new QueryClient({ defaultOptions: { queries: { retry: false } } })
				}
			>
				<ApiServiceContext.Provider
					value={createMockApiServiceContext({
						levelService,
						unitService,
						terminologyService: createMockTerminologyService(),
					})}
				>
					<TerminologyProvider>
						<UnitSizeNote level={STRATEGY_LEVEL} unitId={DIGITAL} />
					</TerminologyProvider>
				</ApiServiceContext.Provider>
			</QueryClientProvider>,
		);

		expect(
			await screen.findByText(/This Strategy holds 140 Initiatives/),
		).toBeInTheDocument();
		expect(screen.queryByText(/Portfolio|Features/)).not.toBeInTheDocument();
	});
});
