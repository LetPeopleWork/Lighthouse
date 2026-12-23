import { screen, within } from "@testing-library/react";
import { expect, it, vi } from "vitest";
import { AuthMode } from "../../../models/Auth/AuthModels";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import {
	createMockApiKeyService,
	createMockApiServiceContext,
} from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import ApiKeysSettings from "./ApiKeysSettings";

const aListedKey = (id: number, name: string, keyStart: string | null) => ({
	id,
	name,
	description: "Monthly",
	createdAt: "2026-01-01T00:00:00Z",
	lastUsedAt: null,
	scopes: [],
	keyStart,
});

const renderTheListOf = (keys: ReturnType<typeof aListedKey>[]) =>
	renderWithQueryClient(
		<ApiServiceContext.Provider
			value={createMockApiServiceContext({
				apiKeyService: {
					...createMockApiKeyService(),
					getApiKeys: vi.fn().mockResolvedValue(keys),
				},
				authService: {
					getRuntimeAuthStatus: vi
						.fn()
						.mockResolvedValue({ mode: AuthMode.Enabled }),
					getSession: vi.fn(),
					getCurrentUserProfile: vi.fn(),
					getLoginUrl: vi.fn(),
					logout: vi.fn(),
				},
			})}
		>
			<ApiKeysSettings />
		</ApiServiceContext.Provider>,
	);

const textsOf = (cells: HTMLElement[]) => cells.map((cell) => cell.textContent);

it("shows how a new key starts in a Key column after Name, and only a dash for an old key", async () => {
	renderTheListOf([
		aListedKey(1, "CI", "lh_ab12cd34"),
		aListedKey(2, "Old report", null),
	]);

	const newKey = await screen.findByTestId("api-key-row-1");
	const oldKey = screen.getByTestId("api-key-row-2");

	expect(textsOf(screen.getAllByRole("columnheader")).slice(0, 3)).toEqual([
		"Name",
		"Key",
		"Description",
	]);
	expect(textsOf(within(newKey).getAllByRole("cell")).slice(0, 3)).toEqual([
		"CI",
		"lh_ab12cd34…",
		"Monthly",
	]);
	expect(textsOf(within(oldKey).getAllByRole("cell")).slice(0, 3)).toEqual([
		"Old report",
		"–",
		"Monthly",
	]);
});
