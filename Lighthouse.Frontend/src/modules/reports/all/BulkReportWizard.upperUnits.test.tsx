import { screen, waitFor, within } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import {
	APOLLO_PORTFOLIO,
	anOwnerToCreateOn,
	createCount,
	created,
	creationOptionsFor,
	everyReport,
	GRAVITY,
	NEUROLINK_CITY,
	nextUntil,
	OCEAN_EXPLORER,
	PORTFOLIOS_GROUP,
	pickOwner,
	pressCreateReports,
	renderTheReportsPage,
	selectAllOf,
	TEAMS_GROUP,
	THEN_PRESETS,
	toTheOwnerStep,
	ZENITH,
} from "../../../tests/BulkReportsTestKit";
import { aReportsApi, thenNeedsAtLeast } from "../../../tests/ReportsTestKit";

/**
 * Units above the Teams join the selection: one run may create the same comparison for Teams and those units. The
 * window is chosen the same way whatever mix is picked: Then of 30, 90 or 180 days or a custom number of days of
 * at least 14, and Now always as long as Then.
 */

const teamsAndUpperUnits = creationOptionsFor(
	anOwnerToCreateOn(ZENITH),
	anOwnerToCreateOn(GRAVITY),
	anOwnerToCreateOn(OCEAN_EXPLORER),
	anOwnerToCreateOn(NEUROLINK_CITY),
	anOwnerToCreateOn(APOLLO_PORTFOLIO),
);

const creatingWith = (createReportsInBulk = vi.fn().mockResolvedValue([])) =>
	aReportsApi({
		getAllReports: vi.fn().mockResolvedValue(everyReport()),
		getCreationOptions: vi.fn().mockResolvedValue(teamsAndUpperUnits),
		createReportsInBulk,
	});

describe("Teams and units above them in one run", () => {
	it(`a coach creates one comparison, its numbers chosen once, for two Teams and Ocean Explorer in one go`, async () => {
		const createReportsInBulk = vi
			.fn()
			.mockResolvedValue([
				created(GRAVITY, 1),
				created(ZENITH, 2),
				created(OCEAN_EXPLORER, 3),
			]);
		const { user } = renderTheReportsPage({
			reportsApi: creatingWith(createReportsInBulk),
		});

		await toTheOwnerStep(user);
		await user.click(screen.getByRole("button", { name: "Back" }));
		await user.click(
			within(screen.getByRole("group", { name: "WIP" })).getByRole("checkbox", {
				name: "Max",
			}),
		);
		await user.click(screen.getByRole("button", { name: "Next" }));
		await pickOwner(user, ZENITH);
		await pickOwner(user, GRAVITY);
		await pickOwner(user, OCEAN_EXPLORER);
		await user.click(screen.getByRole("button", { name: createCount(3) }));

		await waitFor(() =>
			expect(createReportsInBulk).toHaveBeenCalledWith(
				expect.objectContaining({
					owners: [
						{ ownerLevel: 2, ownerId: OCEAN_EXPLORER.id },
						{ ownerLevel: 1, ownerId: GRAVITY.id },
						{ ownerLevel: 1, ownerId: ZENITH.id },
					],
					sections: expect.arrayContaining([
						{ id: "wip", metricSettings: { numbers: ["median"] } },
					]),
				}),
			),
		);
	});

	it(`Portfolios are listed above Teams, alphabetically, with their own Select all`, async () => {
		const { user } = renderTheReportsPage({ reportsApi: creatingWith() });

		await toTheOwnerStep(user);

		const groups = screen
			.getAllByRole("group")
			.map((group) => group.getAttribute("aria-label"));
		expect(groups).toEqual([PORTFOLIOS_GROUP, TEAMS_GROUP]);
		const portfolios = screen.getByRole("group", { name: PORTFOLIOS_GROUP });
		await user.click(
			within(portfolios).getByRole("button", {
				name: selectAllOf(PORTFOLIOS_GROUP),
			}),
		);
		expect(
			within(portfolios)
				.getAllByRole("checkbox", { checked: true })
				.map((box) => box.getAttribute("aria-label")),
		).toEqual([
			APOLLO_PORTFOLIO.name,
			NEUROLINK_CITY.name,
			OCEAN_EXPLORER.name,
		]);
		expect(screen.getByRole("button", { name: createCount(3) })).toBeEnabled();
	});

	it(`only Portfolios may be picked, with no Team at all`, async () => {
		const createReportsInBulk = vi.fn().mockResolvedValue([]);
		const { user } = renderTheReportsPage({
			reportsApi: creatingWith(createReportsInBulk),
		});

		await toTheOwnerStep(user);
		await pickOwner(user, OCEAN_EXPLORER);
		const teams = screen.getByRole("group", { name: TEAMS_GROUP });
		expect(within(teams).queryAllByRole("checkbox", { checked: true })).toEqual(
			[],
		);
		await user.click(screen.getByRole("button", { name: createCount(1) }));

		await waitFor(() =>
			expect(createReportsInBulk).toHaveBeenCalledWith(
				expect.objectContaining({
					owners: [{ ownerLevel: 2, ownerId: OCEAN_EXPLORER.id }],
				}),
			),
		);
	});

	it(`the Teams group lists only Teams and the Portfolios group only Portfolios`, async () => {
		const { user } = renderTheReportsPage({ reportsApi: creatingWith() });

		await toTheOwnerStep(user);

		const namesIn = (group: string) =>
			within(screen.getByRole("group", { name: group }))
				.getAllByRole("checkbox")
				.map((box) => box.getAttribute("aria-label"));
		expect(namesIn(TEAMS_GROUP)).toEqual([GRAVITY.name, ZENITH.name]);
		expect(namesIn(PORTFOLIOS_GROUP)).toEqual([
			APOLLO_PORTFOLIO.name,
			NEUROLINK_CITY.name,
			OCEAN_EXPLORER.name,
		]);
	});

	it(`a group with nothing to pick is not shown at all`, async () => {
		const onlyTeams = renderTheReportsPage({
			reportsApi: aReportsApi({
				getAllReports: vi.fn().mockResolvedValue(everyReport()),
				getCreationOptions: vi
					.fn()
					.mockResolvedValue(creationOptionsFor(anOwnerToCreateOn(ZENITH))),
			}),
		});
		await toTheOwnerStep(onlyTeams.user);
		expect(screen.getByRole("group", { name: TEAMS_GROUP })).toBeVisible();
		expect(screen.queryByRole("group", { name: PORTFOLIOS_GROUP })).toBeNull();
		onlyTeams.unmount();

		const onlyPortfolios = renderTheReportsPage({
			reportsApi: aReportsApi({
				getAllReports: vi.fn().mockResolvedValue(everyReport()),
				getCreationOptions: vi
					.fn()
					.mockResolvedValue(
						creationOptionsFor(anOwnerToCreateOn(OCEAN_EXPLORER)),
					),
			}),
		});
		await toTheOwnerStep(onlyPortfolios.user);
		expect(screen.getByRole("group", { name: PORTFOLIOS_GROUP })).toBeVisible();
		expect(screen.queryByRole("group", { name: TEAMS_GROUP })).toBeNull();
	});

	it(`a Portfolio the reader is not Admin of is not listed and Select all leaves it out`, async () => {
		const createReportsInBulk = vi.fn().mockResolvedValue([]);
		const { user } = renderTheReportsPage({
			reportsApi: creatingWith(createReportsInBulk),
			permissions: {
				adminOf: [ZENITH, GRAVITY, OCEAN_EXPLORER, NEUROLINK_CITY],
			},
		});

		await toTheOwnerStep(user);
		expect(
			screen.queryByRole("checkbox", { name: APOLLO_PORTFOLIO.name }),
		).not.toBeInTheDocument();
		const portfolios = screen.getByRole("group", { name: PORTFOLIOS_GROUP });
		await user.click(
			within(portfolios).getByRole("button", {
				name: selectAllOf(PORTFOLIOS_GROUP),
			}),
		);
		await user.click(screen.getByRole("button", { name: createCount(2) }));

		await waitFor(() =>
			expect(createReportsInBulk).toHaveBeenCalledWith(
				expect.objectContaining({
					owners: [
						{ ownerLevel: 2, ownerId: NEUROLINK_CITY.id },
						{ ownerLevel: 2, ownerId: OCEAN_EXPLORER.id },
					],
				}),
			),
		);
	});
});

describe("Choosing the window for several owners", () => {
	const toTheThenStep = async (
		user: ReturnType<typeof renderTheReportsPage>["user"],
	) => {
		await pressCreateReports(user);
		await user.click(await screen.findByRole("button", { name: "Next" }));
	};

	it(`Then offers 30, 90 and 180 days or a custom length, and Next leads to Sections with no "Same as Then" choice`, async () => {
		const { user } = renderTheReportsPage({ reportsApi: creatingWith() });

		await toTheThenStep(user);

		await screen.findByRole("button", { name: THEN_PRESETS[0] });
		expect(
			THEN_PRESETS.filter(
				(preset) => screen.queryByRole("button", { name: preset }) === null,
			),
		).toEqual([]);
		await user.click(screen.getByRole("button", { name: "90 days" }));
		await user.click(screen.getByRole("button", { name: "Next" }));
		expect(
			await screen.findByRole("textbox", { name: "Name" }),
		).toBeInTheDocument();
		expect(screen.queryByRole("radio", { name: "Same as Then" })).toBeNull();
		expect(screen.queryByRole("radio", { name: "Custom" })).toBeNull();
	});

	const pressed = (name: string) =>
		screen.getByRole("button", { name }).getAttribute("aria-pressed");
	const wordsBesideTheField = () =>
		Array.from(document.querySelectorAll(".MuiTypography-body2")).map(
			(node) => node.textContent,
		);

	it(`Custom is pressed exactly while the length is not a preset, and pressing it empties the field`, async () => {
		const { user } = renderTheReportsPage({ reportsApi: creatingWith() });

		await toTheThenStep(user);
		await user.click(await screen.findByRole("button", { name: "30 days" }));
		expect(pressed("Custom")).toBe("false");
		expect(pressed("30 days")).toBe("true");

		await user.click(screen.getByRole("button", { name: "Custom" }));
		expect(pressed("Custom")).toBe("true");
		expect(pressed("30 days")).toBe("false");
		expect(screen.getByRole("spinbutton", { name: /^Then/ })).toHaveValue(null);

		await user.type(screen.getByRole("spinbutton", { name: /^Then/ }), "45");
		expect(pressed("Custom")).toBe("true");
		expect(wordsBesideTheField()).toEqual(["days"]);
	});

	it(`a custom Then shorter than 14 days is refused before any owner is asked`, async () => {
		const { user } = renderTheReportsPage({ reportsApi: creatingWith() });

		await toTheThenStep(user);
		await user.click(await screen.findByRole("button", { name: "Custom" }));
		await user.type(screen.getByRole("spinbutton", { name: /^Then/ }), "13");

		expect(
			await screen.findByText(thenNeedsAtLeast(14), { exact: true }),
		).toBeInTheDocument();
		expect(screen.getByRole("button", { name: "Next" })).toBeDisabled();
	});

	it(`a custom Then of exactly 14 days is accepted`, async () => {
		const { user } = renderTheReportsPage({ reportsApi: creatingWith() });

		await toTheThenStep(user);
		await user.click(await screen.findByRole("button", { name: "Custom" }));
		await user.type(screen.getByRole("spinbutton", { name: /^Then/ }), "14");

		expect(screen.queryByText(thenNeedsAtLeast(14))).not.toBeInTheDocument();
		expect(screen.getByRole("button", { name: "Next" })).toBeEnabled();
	});

	const createdForZenith = async (
		user: ReturnType<typeof renderTheReportsPage>["user"],
	) => {
		await nextUntil(
			user,
			() => screen.queryByRole("checkbox", { name: ZENITH.name }) !== null,
		);
		await pickOwner(user, ZENITH);
		await user.click(screen.getByRole("button", { name: createCount(1) }));
	};

	it(`a 30-day Then travels with no Now length`, async () => {
		const createReportsInBulk = vi.fn().mockResolvedValue([]);
		const { user } = renderTheReportsPage({
			reportsApi: creatingWith(createReportsInBulk),
		});

		await toTheThenStep(user);
		await user.click(await screen.findByRole("button", { name: "30 days" }));
		await createdForZenith(user);

		await waitFor(() =>
			expect(createReportsInBulk).toHaveBeenCalledWith(
				expect.objectContaining({
					thenAndNow: expect.objectContaining({ thenLengthDays: 30 }),
				}),
			),
		);
		expect(createReportsInBulk.mock.calls[0][0].thenAndNow).not.toHaveProperty(
			"nowLengthDays",
		);
	});
});
