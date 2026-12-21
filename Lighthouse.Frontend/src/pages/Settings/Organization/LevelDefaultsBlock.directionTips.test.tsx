import { screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import type { IMappedLevel } from "../../../models/Mapping/ConnectionMapping";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import {
	DEPENDENCY_FIELD_DOCS,
	expectLearnMoreToOpen,
	openTheTip,
	theAboutButtonOf,
	theAboutButtonsIn,
} from "../../../tests/FieldTipsTestKit";
import { createMockApiServiceContext } from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import { LevelDefaultsBlock } from "./LevelDefaultsBlock";

/** The level right above the Teams holds every setting; only Parent sources and Dependency read one end of a link. */
const thePortfolioLevel: IMappedLevel = {
	level: 2,
	unitCount: 1,
	types: [],
	defaults: {
		parentSources: null,
		estimation: null,
		dependencyField: null,
		sizeEstimateField: null,
		featureOwnerField: null,
	},
	defaultsVersion: "v",
};

describe("the level defaults say which way round a linked field reads", () => {
	it("offers a tip beside Parent sources and Dependency only, and the Dependency tip leads to its docs", async () => {
		renderWithQueryClient(
			<ApiServiceContext.Provider
				value={createMockApiServiceContext({
					connectionMappingService: { saveLevelDefaults: vi.fn() },
				})}
			>
				<LevelDefaultsBlock
					connectionId={7}
					level={thePortfolioLevel}
					version="v"
					fields={[]}
					words={{ unitSingular: "Portfolio", unitPlural: "Portfolios" }}
					tracker="Jira"
				/>
			</ApiServiceContext.Provider>,
		);

		expect(theAboutButtonsIn(document.body)).toEqual([
			"About Parent sources",
			"About Dependency",
		]);
		const tip = await openTheTip(
			userEvent.setup(),
			theAboutButtonOf("Dependency"),
		);
		expect(tip).toHaveTextContent(/is blocked by/);
		expectLearnMoreToOpen(tip, DEPENDENCY_FIELD_DOCS);
		expect(screen.getByText("Level defaults")).toBeInTheDocument();
	});
});
