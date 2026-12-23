import { screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import type { IApiKeyScope } from "../../../models/ApiKey/ApiKey";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { createMockApiServiceContext } from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import ScopeChip from "./ScopeChip";

// Every level has a unit with the same number, so a read of the wrong level shows the wrong name.
const UNITS: Record<number, { id: number; name: string }[]> = {
	1: [{ id: 5, name: "Platform" }],
	2: [{ id: 5, name: "Roadmap" }],
	3: [{ id: 5, name: "Apollo" }],
};

interface Case {
	readonly scopeOf: string;
	readonly scope: IApiKeyScope;
	readonly label: string;
	readonly levelsAsked: number[];
}

const renderTheChip = (scope: IApiKeyScope) => {
	const listUnits = vi.fn((level: number) => Promise.resolve(UNITS[level]));
	const context = createMockApiServiceContext({});
	context.unitService = {
		...context.unitService,
		listUnits: listUnits as unknown as typeof context.unitService.listUnits,
	};
	renderWithQueryClient(
		<ApiServiceContext.Provider value={context}>
			<ScopeChip scope={scope} />
		</ApiServiceContext.Provider>,
	);
	return listUnits;
};

describe("The chip of an API key scope", () => {
	it.each<Case>([
		{
			scopeOf: "the whole system",
			scope: { role: "SystemAdmin", scopeType: "System", scopeId: null },
			label: "System Admin · System",
			levelsAsked: [],
		},
		{
			scopeOf: "a Team",
			scope: { role: "Viewer", scopeType: "Team", level: 1, scopeId: 5 },
			label: "Viewer · Platform",
			levelsAsked: [1],
		},
		{
			scopeOf: "a unit two levels above the Teams",
			scope: {
				role: "UnitAdmin",
				scopeType: "Portfolio",
				level: 3,
				scopeId: 5,
			},
			label: "Admin · Apollo",
			levelsAsked: [3],
		},
		{
			scopeOf: "a Portfolio sent without its level",
			scope: { role: "PortfolioAdmin", scopeType: "Portfolio", scopeId: 5 },
			label: "Portfolio Admin · Roadmap",
			levelsAsked: [2],
		},
	])(
		"names $scopeOf and reads only the units it needs",
		async ({ scope, label, levelsAsked }) => {
			// A read starts while the chip mounts, so an unwanted one is already recorded when render returns.
			const listUnits = renderTheChip(scope);

			expect(await screen.findByText(label)).toBeInTheDocument();
			expect(listUnits.mock.calls).toEqual(levelsAsked.map((level) => [level]));
		},
	);
});
