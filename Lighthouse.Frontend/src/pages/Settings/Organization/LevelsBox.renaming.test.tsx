import { screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import {
	createMockApiServiceContext,
	createMockLicensingService,
	createMockRbacService,
} from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import LevelsBox from "./LevelsBox";

const aSystemAdmin = {
	isRbacEnabled: true,
	isSystemAdmin: true,
	canCreateTeam: true,
	canCreatePortfolio: true,
	adminTeamIds: [],
	adminPortfolioIds: [],
};

const neverAnswered = () => new Promise<never>(() => {});

const openTheLevelsBox = ({
	permissions,
	licence,
}: {
	permissions: () => Promise<unknown>;
	licence: () => Promise<unknown>;
}) => {
	const rbacService = createMockRbacService();
	rbacService.getAuthorizationSummary = vi.fn(permissions) as never;
	const licensingService = createMockLicensingService();
	licensingService.getLicenseStatus = vi.fn(licence) as never;
	renderWithQueryClient(
		<ApiServiceContext.Provider
			value={createMockApiServiceContext({ rbacService, licensingService })}
		>
			<LevelsBox />
		</ApiServiceContext.Provider>,
	);
};

const theTable = () => screen.getByRole("table", { name: "Levels" });

const headerCells = () => within(theTable()).getAllByRole("columnheader");

const cellsOfLevelOne = () => {
	const row = screen.getByText("Team · Teams").closest("tr");
	if (!row) {
		throw new Error("Level 1 is not shown as a row of the Levels box.");
	}
	return within(row).getAllByRole("cell");
};

/**
 * Edit is offered only once the permissions have said System Admin: while they are on their way, or when they could
 * not be loaded, Lighthouse answers with a permissive fallback, which must not offer a rename. The licence, though,
 * is not waited for. The header has a cell for every cell of a row, with Edit and without.
 */
describe("LevelsBox renaming", () => {
	it.each([
		["are on their way", neverAnswered],
		["could not be loaded", () => Promise.reject(new Error("refused"))],
	])("offers no Edit while the permissions %s", async (_, permissions) => {
		openTheLevelsBox({
			permissions,
			licence: () => Promise.resolve({ canUsePremiumFeatures: true }),
		});

		await screen.findByText("Your organization has two levels.");

		expect(screen.queryByRole("button", { name: "Edit" })).toBeNull();
		expect(headerCells()).toHaveLength(cellsOfLevelOne().length);
	});

	it("offers Edit to a System Admin while the licence is still on its way", async () => {
		openTheLevelsBox({
			permissions: () => Promise.resolve(aSystemAdmin),
			licence: neverAnswered,
		});

		await screen.findByText("Your organization has two levels.");
		const edits = await screen.findAllByRole("button", { name: "Edit" });

		expect(edits[0]).toBeEnabled();
		expect(headerCells()).toHaveLength(cellsOfLevelOne().length);
	});

	it("says why Edit is disabled without Premium, in the words Terminology uses", async () => {
		openTheLevelsBox({
			permissions: () => Promise.resolve(aSystemAdmin),
			licence: () => Promise.resolve({ canUsePremiumFeatures: false }),
		});

		await screen.findByText("Your organization has two levels.");
		const edit = (await screen.findAllByRole("button", { name: "Edit" }))[0];
		await vi.waitFor(() => expect(edit).toBeDisabled());
		await userEvent.hover(edit.parentElement ?? edit);

		expect(await screen.findByRole("tooltip")).toHaveTextContent(
			"Please obtain a premium license to customize terminology.",
		);
	});
});
