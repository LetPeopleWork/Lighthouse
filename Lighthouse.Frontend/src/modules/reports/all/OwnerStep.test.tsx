import { screen, waitFor, within } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import type { ILevel } from "../../../models/Levels/Level";
import {
	ANDROMEDA,
	APOLLO_PORTFOLIO,
	anOwnerToCreateOn,
	aReportOn,
	CASSIOPEIA,
	createCount,
	created,
	creationOptionsFor,
	DIVISIONS,
	everyReport,
	GRAVITY,
	iconsBesideTheOwnerIn,
	OCEAN_EXPLORER,
	ONLY_ADMIN_OWNERS,
	OWNERS_COULD_NOT_LOAD,
	OWNERS_LOADING,
	type Owner,
	pickOwner,
	QUARTER,
	RETRY,
	renderTheReportsPage,
	SQUADS,
	type StructureLevels,
	selectAllOf,
	THREE_LEVELS,
	TRIBES,
	theOwnerGroups,
	theReportsTable,
	theUnitsListedUnder,
	toTheOwnerStep,
	ZENITH,
} from "../../../tests/BulkReportsTestKit";
import { aReportService } from "../../../tests/ReportsTestKit";

/**
 * Who gets the reports in Create reports, on a structure of three levels whose units carry their own words: one group
 * per level, the top level first, each under its level's plural word with its own Select all. Until the levels are
 * known the step shows no group at all, so it never names a group with a Team or Portfolio word it would then rename.
 * The report lists name an owner by its level's word, with no icon beside it.
 */

const UNITS_ON_EVERY_LEVEL: readonly Owner[] = [
	ZENITH,
	OCEAN_EXPLORER,
	ANDROMEDA,
	GRAVITY,
	CASSIOPEIA,
	APOLLO_PORTFOLIO,
];

const offeringUnits = (
	owners: readonly Owner[],
	createReportsInBulk = vi.fn().mockResolvedValue([]),
) =>
	aReportService({
		getAllReports: vi.fn().mockResolvedValue(everyReport()),
		getCreationOptions: vi
			.fn()
			.mockResolvedValue(
				creationOptionsFor(...owners.map((owner) => anOwnerToCreateOn(owner))),
			),
		createReportsInBulk,
	});

const anAdminOfUnitsOnEveryLevel = (
	scene: {
		levels?: StructureLevels;
		createReportsInBulk?: Parameters<typeof offeringUnits>[1];
	} = {},
) =>
	renderTheReportsPage({
		reportService: offeringUnits(
			UNITS_ON_EVERY_LEVEL,
			scene.createReportsInBulk,
		),
		permissions: { adminOf: UNITS_ON_EVERY_LEVEL },
		levels: scene.levels ?? THREE_LEVELS,
	});

describe("Who gets the reports, one group per level", () => {
	it(`an Admin of units on three levels picks from one group per level, top level first, each under its level's own word`, async () => {
		const { user } = anAdminOfUnitsOnEveryLevel();

		await toTheOwnerStep(user);

		expect(
			theOwnerGroups(),
			"the owner step must show one group per level, the top level first, each headed by that level's plural word",
		).toEqual([DIVISIONS, TRIBES, SQUADS]);
		expect(theUnitsListedUnder(DIVISIONS)).toEqual([
			ANDROMEDA.name,
			CASSIOPEIA.name,
		]);
		expect(theUnitsListedUnder(TRIBES)).toEqual([
			APOLLO_PORTFOLIO.name,
			OCEAN_EXPLORER.name,
		]);
		expect(theUnitsListedUnder(SQUADS)).toEqual([GRAVITY.name, ZENITH.name]);
		for (const heading of [DIVISIONS, TRIBES, SQUADS]) {
			expect(
				within(screen.getByRole("group", { name: heading })).getByRole(
					"button",
					{ name: selectAllOf(heading) },
				),
			).toBeEnabled();
		}
		expect(
			screen.getByText(ONLY_ADMIN_OWNERS, { exact: true }),
		).toBeInTheDocument();
	});

	it(`Select all of the top level picks only its units, and their reports are created on that level`, async () => {
		const createReportsInBulk = vi
			.fn()
			.mockResolvedValue([created(ANDROMEDA, 1), created(CASSIOPEIA, 2)]);
		const { user } = anAdminOfUnitsOnEveryLevel({ createReportsInBulk });
		await toTheOwnerStep(user);

		await user.click(
			within(screen.getByRole("group", { name: DIVISIONS })).getByRole(
				"button",
				{ name: selectAllOf(DIVISIONS) },
			),
		);
		await user.click(screen.getByRole("button", { name: createCount(2) }));

		await waitFor(() =>
			expect(createReportsInBulk).toHaveBeenCalledWith(
				expect.objectContaining({
					owners: [
						{ ownerLevel: 3, ownerId: ANDROMEDA.id },
						{ ownerLevel: 3, ownerId: CASSIOPEIA.id },
					],
				}),
			),
		);
	});

	it(`a level on which the Admin holds no unit has no group`, async () => {
		const adminOf = [ANDROMEDA, ZENITH];
		const { user } = renderTheReportsPage({
			reportService: offeringUnits([...adminOf, OCEAN_EXPLORER]),
			permissions: { adminOf },
			levels: THREE_LEVELS,
		});

		await toTheOwnerStep(user);

		expect(
			theOwnerGroups(),
			"a level with no unit the reader is Admin of must show no group, not an empty one",
		).toEqual([DIVISIONS, SQUADS]);
	});

	it(`while the levels are on their way the step shows its loading look and no group`, async () => {
		const { user } = anAdminOfUnitsOnEveryLevel({ levels: "loading" });

		await toTheOwnerStep(user);

		expect(
			screen.getByRole("progressbar", { name: OWNERS_LOADING }),
		).toBeInTheDocument();
		expect(
			screen.queryAllByRole("group"),
			"no group may be headed before the levels' words are known",
		).toEqual([]);
		expect(screen.queryAllByRole("checkbox")).toEqual([]);
		expect(screen.getByRole("button", { name: createCount(0) })).toBeDisabled();
	});

	it(`when the levels cannot be loaded the step says so with Retry, and Retry lists the groups`, async () => {
		const getLevels = vi
			.fn<() => Promise<ILevel[]>>()
			.mockRejectedValueOnce(new Error("the network dropped"))
			.mockResolvedValue([...THREE_LEVELS]);
		const { user } = anAdminOfUnitsOnEveryLevel({
			levels: { answeredBy: getLevels },
		});
		await toTheOwnerStep(user);
		expect(
			await screen.findByText(OWNERS_COULD_NOT_LOAD, { exact: true }),
		).toBeInTheDocument();
		expect(screen.queryAllByRole("group")).toEqual([]);

		await user.click(screen.getByRole("button", { name: RETRY }));

		await waitFor(() =>
			expect(
				theOwnerGroups(),
				"Retry must ask for the levels again and then list one group per level",
			).toEqual([DIVISIONS, TRIBES, SQUADS]),
		);
	});
});

describe("Owners in the report lists carry no icon", () => {
	it(`the Reports page names each owner by its level's word, with no icon beside it`, async () => {
		renderTheReportsPage({
			reportService: aReportService({
				getAllReports: vi
					.fn()
					.mockResolvedValue(
						everyReport(
							aReportOn(ANDROMEDA, QUARTER),
							aReportOn(OCEAN_EXPLORER, QUARTER),
							aReportOn(ZENITH, QUARTER),
						),
					),
			}),
			permissions: { adminOf: [ANDROMEDA, OCEAN_EXPLORER, ZENITH] },
			levels: THREE_LEVELS,
		});

		await theReportsTable();

		for (const [owner, word] of [
			[ANDROMEDA, "Division"],
			[OCEAN_EXPLORER, "Tribe"],
			[ZENITH, "Squad"],
		] as const) {
			const link = screen.getByRole("link", {
				name: `${owner.name}, ${word}`,
			});
			const cell = link.closest<HTMLElement>('[role="gridcell"]');
			expect(cell).not.toBeNull();
			expect(
				iconsBesideTheOwnerIn(cell as HTMLElement),
				`${owner.name}, ${word}: the owner cell must show the name alone; the level's word says what the owner is`,
			).toEqual([]);
		}
	});

	it(`the result of a bulk run shows each owner by name, with no icon beside it`, async () => {
		const createReportsInBulk = vi
			.fn()
			.mockResolvedValue([created(ANDROMEDA, 1), created(ZENITH, 2)]);
		const { user } = anAdminOfUnitsOnEveryLevel({ createReportsInBulk });
		await toTheOwnerStep(user);
		await pickOwner(user, ANDROMEDA);
		await pickOwner(user, ZENITH);

		await user.click(screen.getByRole("button", { name: createCount(2) }));

		const result = await screen.findByRole("dialog");
		await within(result).findByText(ANDROMEDA.name, { exact: true });
		for (const owner of [ANDROMEDA, ZENITH]) {
			const line = within(result)
				.getByText(owner.name, { exact: true })
				.closest<HTMLElement>("li");
			expect(line).not.toBeNull();
			expect(
				iconsBesideTheOwnerIn(line as HTMLElement),
				`${owner.name}: a result line must show the owner's name with no icon beside it`,
			).toEqual([]);
		}
	});
});
