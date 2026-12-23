import { fireEvent, screen, waitFor, within } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import type { IApiKeyScope } from "../../../models/ApiKey/ApiKey";
import { AuthMode } from "../../../models/Auth/AuthModels";
import type { ILevel } from "../../../models/Levels/Level";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import {
	createMockApiKeyService,
	createMockApiServiceContext,
} from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import ApiKeysSettings from "./ApiKeysSettings";

type Units = { id: number; name: string }[];
type Context = ReturnType<typeof createMockApiServiceContext>;

const aLevel = (level: number, unitSingular: string): ILevel => ({
	level,
	ordinal: level,
	unitSingular,
	unitPlural: `${unitSingular}s`,
	itemSingular: "Work Item",
	itemPlural: "Work Items",
});

const LEVELS = [
	aLevel(1, "Squad"),
	aLevel(2, "Initiative"),
	aLevel(3, "Program"),
	aLevel(4, "Strategy"),
];

interface SetUp {
	readonly units: Record<number, Units>;
	readonly levelsThatCannotBeLoaded?: number[];
	readonly scopesOfTheKey?: IApiKeyScope[];
}

const renderTheApiKeys = ({
	units,
	levelsThatCannotBeLoaded = [],
	scopesOfTheKey,
}: SetUp) => {
	const apiKeyService = {
		...createMockApiKeyService(),
		getApiKeys: vi.fn().mockResolvedValue(
			scopesOfTheKey
				? [
						{
							id: 1,
							name: "CI Key",
							description: "for ci",
							createdAt: "2026-01-01T00:00:00Z",
							lastUsedAt: null,
							keyStart: "lh_ab12cd34",
							scopes: scopesOfTheKey,
						},
					]
				: [],
		),
		createApiKey: vi.fn().mockResolvedValue({
			id: 2,
			name: "admin-ci",
			description: "",
			createdAt: "2026-01-01T00:00:00Z",
			plainTextKey: "lh_secret",
		}),
	};
	const context = createMockApiServiceContext({
		apiKeyService,
		levelService: { getLevels: vi.fn().mockResolvedValue(LEVELS) },
		authService: {
			getRuntimeAuthStatus: vi
				.fn()
				.mockResolvedValue({ mode: AuthMode.Enabled }),
		} as unknown as Context["authService"],
		rbacService: {
			getAuthorizationSummary: vi.fn().mockResolvedValue({
				isRbacEnabled: true,
				isSystemAdmin: true,
				canCreateTeam: true,
				canCreatePortfolio: true,
				adminTeamIds: [],
				adminPortfolioIds: [],
			}),
		} as unknown as Context["rbacService"],
	});
	context.unitService = {
		...context.unitService,
		listUnits: vi.fn((level: number) =>
			levelsThatCannotBeLoaded.includes(level)
				? Promise.reject(new Error("units are not reachable"))
				: Promise.resolve(units[level] ?? []),
		) as unknown as Context["unitService"]["listUnits"],
	};
	renderWithQueryClient(
		<ApiServiceContext.Provider value={context}>
			<ApiKeysSettings />
		</ApiServiceContext.Provider>,
	);
	return { createApiKey: apiKeyService.createApiKey };
};

const startANewKeyWithOneScope = async (keyName: string) => {
	await waitFor(() => {
		expect(screen.getByTestId("create-api-key-button")).toBeEnabled();
	});
	fireEvent.click(screen.getByTestId("create-api-key-button"));
	fireEvent.change(await screen.findByTestId("api-key-name-input"), {
		target: { value: keyName },
	});
	fireEvent.click(screen.getByTestId("scope-accordion-summary"));
	fireEvent.click(await screen.findByTestId("scope-row-list-add-button"));
};

const POSITION = { "Scope type": 0, Access: 1, Target: 2 };

const dropdown = (field: keyof typeof POSITION) =>
	within(screen.getByTestId("scope-row-0")).getAllByRole("combobox")[
		POSITION[field]
	];

const choose = async (field: keyof typeof POSITION, option: string) => {
	await waitFor(() => {
		expect(dropdown(field)).not.toHaveAttribute("aria-disabled", "true");
	});
	fireEvent.mouseDown(dropdown(field));
	fireEvent.click(await screen.findByRole("option", { name: option }));
};

const controlsIn = (element: HTMLElement) =>
	Array.from(
		element.querySelectorAll(
			"a[href], button, input, select, textarea, summary, [contenteditable], [tabindex], [role='button'], [role='link'], [role='checkbox'], [role='switch'], [role='menuitem']",
		),
		(control) => control.getAttribute("aria-label") ?? control.outerHTML,
	);

const createButton = () => screen.getByTestId("create-api-key-submit-button");

const expectTheTargetToBeEmptyAndDisabled = () => {
	expect(screen.getByTestId("scope-row-0-scope-id")).toHaveValue("");
	expect(dropdown("Target")).toHaveAttribute("aria-disabled", "true");
};

const unitScope = (level: number, scopeId: number): IApiKeyScope => ({
	role: "UnitAdmin",
	scopeType: level === 1 ? "Team" : "Portfolio",
	level,
	scopeId,
});

const chipsOfTheKey = async () =>
	within(await screen.findByTestId("api-key-row-1"));

describe("Creating an API key limited to a scope", () => {
	it("does not preselect Access when System is picked on a new row or instead of a unit, empties and disables Target, enables Create once Access is System administrator, and creates a System administrator key with no Target", async () => {
		const { createApiKey } = renderTheApiKeys({
			units: { 2: [{ id: 5, name: "Roadmap" }] },
		});
		await startANewKeyWithOneScope("admin-ci");

		await choose("Scope type", "System");

		expect(screen.getByTestId("scope-row-0-role")).toHaveValue("");

		await choose("Scope type", "Initiative");
		await choose("Access", "Read access");
		await choose("Target", "Roadmap");

		await choose("Scope type", "System");

		expect(screen.getByTestId("scope-row-0-role")).toHaveValue("");
		expectTheTargetToBeEmptyAndDisabled();
		expect(createButton()).toBeDisabled();

		await choose("Access", "System administrator");

		expectTheTargetToBeEmptyAndDisabled();
		expect(
			createButton(),
			"Create must be enabled for a System scope with its access chosen",
		).toBeEnabled();

		fireEvent.click(createButton());

		await waitFor(() => expect(createApiKey).toHaveBeenCalledTimes(1));
		expect(createApiKey).toHaveBeenCalledWith({
			name: "admin-ci",
			scope: [{ role: "SystemAdmin", scopeType: "System", scopeId: null }],
		});
	});

	it("keeps Create disabled for a scope on a unit while Target or Access is missing, and enables it once both are chosen", async () => {
		renderTheApiKeys({
			units: {
				1: [{ id: 11, name: "Platform" }],
				2: [{ id: 5, name: "Roadmap" }],
			},
		});
		await startANewKeyWithOneScope("roadmap-ci");

		await choose("Scope type", "Initiative");
		await choose("Access", "Read access");

		expect(createButton(), "a unit scope without a target").toBeDisabled();

		// Changing the scope type clears the access, so the target can now be chosen first.
		await choose("Scope type", "Squad");
		await choose("Target", "Platform");

		expect(createButton(), "a unit scope without an access").toBeDisabled();

		await choose("Access", "Read access");

		expect(createButton()).toBeEnabled();
	});
});

describe("The Scopes column of the API key list", () => {
	it("shows Admin · unit name for a Team and for units on the two levels above it, also when units on different levels share a number", async () => {
		renderTheApiKeys({
			units: {
				1: [{ id: 7, name: "Platform" }],
				2: [{ id: 5, name: "Roadmap" }],
				3: [{ id: 7, name: "Growth Strategy" }],
			},
			scopesOfTheKey: [unitScope(1, 7), unitScope(2, 5), unitScope(3, 7)],
		});

		const chips = await chipsOfTheKey();

		expect(
			await chips.findByText("Admin · Growth Strategy"),
		).toBeInTheDocument();
		expect(await chips.findByText("Admin · Platform")).toBeInTheDocument();
		expect(await chips.findByText("Admin · Roadmap")).toBeInTheDocument();
	});

	it("keeps the number of a unit that cannot be loaded or is missing from its list, offers no control but Delete in the key's row, and still names the other units", async () => {
		renderTheApiKeys({
			units: {
				2: [{ id: 5, name: "Roadmap" }],
				4: [{ id: 41, name: "Market Leadership" }],
			},
			levelsThatCannotBeLoaded: [1, 3],
			scopesOfTheKey: [
				unitScope(1, 11),
				unitScope(2, 5),
				unitScope(2, 99),
				unitScope(3, 31),
				unitScope(4, 41),
			],
		});

		const chips = await chipsOfTheKey();

		expect(
			await chips.findByText("Admin · Market Leadership"),
		).toBeInTheDocument();
		expect(await chips.findByText("Admin · Roadmap")).toBeInTheDocument();
		expect(chips.getByText("Admin · Team #11")).toBeInTheDocument();
		expect(chips.getByText("Admin · Portfolio #31")).toBeInTheDocument();
		expect(chips.getByText("Admin · Portfolio #99")).toBeInTheDocument();
		expect(controlsIn(screen.getByTestId("api-key-row-1"))).toEqual([
			"Delete API key CI Key",
		]);
	});
});
