import { fireEvent, screen, waitFor, within } from "@testing-library/react";
import type React from "react";
import { describe, expect, it, vi } from "vitest";
import { AuthMode } from "../../../models/Auth/AuthModels";
import type { ILevel } from "../../../models/Levels/Level";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { createMockApiServiceContext } from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import ApiKeysSettings from "./ApiKeysSettings";

const TWO_LEVELS: ILevel[] = [
	{
		level: 1,
		ordinal: 1,
		unitSingular: "Squad",
		unitPlural: "Squads",
		itemSingular: "Work Item",
		itemPlural: "Work Items",
	},
	{
		level: 2,
		ordinal: 2,
		unitSingular: "Initiative",
		unitPlural: "Initiatives",
		itemSingular: "Feature",
		itemPlural: "Features",
	},
];

interface ScopeOptionsSetUp {
	readonly levels: Promise<ILevel[]>;
	readonly units: (level: number) => Promise<{ id: number; name: string }[]>;
}

const renderTheApiKeys = ({ levels, units }: ScopeOptionsSetUp) => {
	const context = createMockApiServiceContext({
		levelService: { getLevels: vi.fn(() => levels) },
		authService: {
			getRuntimeAuthStatus: vi
				.fn()
				.mockResolvedValue({ mode: AuthMode.Enabled }),
			getSession: vi.fn(),
			getCurrentUserProfile: vi.fn(),
			getLoginUrl: vi.fn(),
			logout: vi.fn(),
		} as unknown as ReturnType<
			typeof createMockApiServiceContext
		>["authService"],
	});
	const listUnits = vi.fn(units);
	context.unitService = {
		...context.unitService,
		listUnits: listUnits as unknown as typeof context.unitService.listUnits,
	};
	const Wrapper: React.FC<{ children: React.ReactNode }> = ({ children }) => (
		<ApiServiceContext.Provider value={context}>
			{children}
		</ApiServiceContext.Provider>
	);
	renderWithQueryClient(
		<Wrapper>
			<ApiKeysSettings />
		</Wrapper>,
	);
	return { listUnits, getLevels: context.levelService.getLevels };
};

const openTheDialog = async () => {
	await waitFor(() => {
		expect(screen.getByTestId("create-api-key-button")).toBeEnabled();
	});
	fireEvent.click(screen.getByTestId("create-api-key-button"));
	await screen.findByTestId("scope-accordion-summary");
};

const offeredScopeTypes = async (): Promise<(string | null)[]> => {
	await screen.findByTestId("scope-row-list");
	fireEvent.click(screen.getByTestId("scope-row-list-add-button"));
	const row = within(screen.getByTestId("scope-row-0"));
	fireEvent.mouseDown(row.getAllByRole("combobox")[0]);
	const options = await screen.findAllByRole("option");
	return options.map((option) => option.textContent);
};

const unitsOfLevel = (level: number) =>
	Promise.resolve([{ id: level * 10, name: `Unit on level ${level}` }]);

describe("The units the API key scope picker offers", () => {
	it("are not asked for until the scope section is opened", async () => {
		const { listUnits, getLevels } = renderTheApiKeys({
			levels: Promise.resolve(TWO_LEVELS),
			units: unitsOfLevel,
		});
		await openTheDialog();
		await waitFor(() => expect(getLevels).toHaveBeenCalled());

		expect(listUnits).not.toHaveBeenCalled();

		fireEvent.click(screen.getByTestId("scope-accordion-summary"));
		await screen.findByTestId("scope-row-list");
		expect(listUnits.mock.calls.map(([level]) => level)).toEqual([1, 2]);
	});

	it("show a loading look while the levels are on their way, then every level", async () => {
		let deliverTheLevels: (levels: ILevel[]) => void = () => undefined;
		renderTheApiKeys({
			levels: new Promise((resolve) => {
				deliverTheLevels = resolve;
			}),
			units: unitsOfLevel,
		});
		await openTheDialog();

		fireEvent.click(screen.getByTestId("scope-accordion-summary"));
		expect(screen.getByTestId("scope-data-loading")).toBeInTheDocument();

		deliverTheLevels(TWO_LEVELS);
		expect(await offeredScopeTypes()).toEqual([
			"System",
			"Squad",
			"Initiative",
		]);
	});

	it("leave only System to choose when the units cannot be loaded", async () => {
		renderTheApiKeys({
			levels: Promise.resolve(TWO_LEVELS),
			units: () => Promise.reject(new Error("units are not reachable")),
		});
		await openTheDialog();

		fireEvent.click(screen.getByTestId("scope-accordion-summary"));

		expect(await offeredScopeTypes()).toEqual(["System"]);
	});
});
