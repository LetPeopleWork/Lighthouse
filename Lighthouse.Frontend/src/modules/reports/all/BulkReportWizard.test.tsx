import {
	act,
	fireEvent,
	screen,
	waitFor,
	within,
} from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import {
	LEVEL_ABOVE_THE_LEAF_UNITS,
	TEAM_LEVEL,
} from "../../../models/Mapping/UnitLevel";
import {
	anOwnerToCreateOn,
	aReportOn,
	CANCEL,
	CREATE_REPORTS,
	CREATED,
	createCount,
	created,
	createdHeadline,
	creating,
	creationOptionsFor,
	DONE,
	EMPTY,
	everyReport,
	GO_TO_REPORTS,
	GRAVITY,
	LIGHTSPEED_TEAM,
	manyOwners,
	NOT_ADMIN_OF_ANY,
	NOT_CONFIRMED_CREATED,
	neverAnswered,
	notCreated,
	notCreatedBecause,
	OCEAN_EXPLORER,
	OPEN,
	OPTIONS_COULD_NOT_LOAD,
	OWNERS_AT_MOST_50,
	type Owner,
	PORTFOLIOS_GROUP,
	PREMIUM_LICENSE_TOOLTIP,
	PULSAR,
	pickOwner,
	pressCreateReports,
	QUARTER,
	RETRY,
	renderTheReportsPage,
	rowOf,
	selectAllOf,
	TEAMS_GROUP,
	theReportsTable,
	toTheOwnerStep,
	whereTheReaderIs,
	ZENITH,
} from "../../../tests/BulkReportsTestKit";
import { aReportsApi } from "../../../tests/ReportsTestKit";
import type { IReportCreationOutcome } from "../models/ReportsAcrossOwners";
import type { IReportsApi } from "../ReportsApi";

/**
 * Create reports, on the Reports page: one report, with one name, one set of metrics and one window, created for
 * several Teams in one go. The wizard opens only once what a report needs has arrived. The server answers each
 * Team on its own, created or not with the reason, and the result names every one of them. Creating is Premium.
 */

/** The single wizard's first step, which the bulk wizard reuses unchanged. */
const THE_TYPE_STEP =
	/^Set today's flow against a window that stays as it was\./;

const forZenithGravityAndPulsar = creationOptionsFor(
	anOwnerToCreateOn(ZENITH),
	anOwnerToCreateOn(GRAVITY),
	anOwnerToCreateOn(PULSAR),
);

const aReportsApiCreating = (
	createReportsInBulk: IReportsApi["createReportsInBulk"],
	getAllReports: IReportsApi["getAllReports"] = vi
		.fn()
		.mockResolvedValue(everyReport()),
) =>
	aReportsApi({
		getAllReports,
		getCreationOptions: vi.fn().mockResolvedValue(forZenithGravityAndPulsar),
		createReportsInBulk,
	});

const theResult = () => screen.findByRole("dialog");

/** Rendering 51 owner rows is slow under a loaded run. */
const RENDER_HEAVY = 20000;

const offering = (...owners: Owner[]) =>
	aReportsApi({
		getAllReports: vi.fn().mockResolvedValue(everyReport()),
		getCreationOptions: vi
			.fn()
			.mockResolvedValue(
				creationOptionsFor(...owners.map((owner) => anOwnerToCreateOn(owner))),
			),
	});

describe("Create reports for several Teams", () => {
	it(`a coach creates the same comparison for Zenith and Gravity and finds both listed`, async () => {
		const zenithsQuarter = aReportOn(ZENITH, QUARTER, { id: 501 });
		const gravitysQuarter = aReportOn(GRAVITY, QUARTER, { id: 502 });
		const getAllReports = vi
			.fn()
			.mockResolvedValueOnce(everyReport())
			.mockResolvedValue(everyReport(zenithsQuarter, gravitysQuarter));
		const createReportsInBulk = vi
			.fn()
			.mockResolvedValue([created(ZENITH, 501), created(GRAVITY, 502)]);
		const { user } = renderTheReportsPage({
			reportsApi: aReportsApiCreating(createReportsInBulk, getAllReports),
			permissions: { adminOf: [ZENITH, GRAVITY, PULSAR] },
		});

		await toTheOwnerStep(user);
		await pickOwner(user, ZENITH);
		await pickOwner(user, GRAVITY);
		await user.click(screen.getByRole("button", { name: createCount(2) }));

		const result = await theResult();
		expect(
			await within(result).findByText(createdHeadline(2, 0), { exact: true }),
		).toBeInTheDocument();
		await user.click(within(result).getByRole("button", { name: DONE }));
		await theReportsTable();
		expect(rowOf(QUARTER, ZENITH)).toBeInTheDocument();
		expect(rowOf(QUARTER, GRAVITY)).toBeInTheDocument();
	});

	it(`a Team refused is named with its reason while the others are created and can be opened`, async () => {
		const createReportsInBulk = vi
			.fn()
			.mockResolvedValue([
				created(ZENITH, 601),
				created(GRAVITY, 602),
				{ ...notCreated(PULSAR, "not-admin"), ownerName: undefined },
			]);
		const { user } = renderTheReportsPage({
			reportsApi: aReportsApiCreating(createReportsInBulk),
			permissions: { adminOf: [ZENITH, GRAVITY, PULSAR] },
		});

		await toTheOwnerStep(user);
		await pickOwner(user, ZENITH);
		await pickOwner(user, GRAVITY);
		await pickOwner(user, PULSAR);
		await user.click(screen.getByRole("button", { name: createCount(3) }));

		const result = await theResult();
		expect(
			await within(result).findByText(createdHeadline(2, 1), { exact: true }),
		).toBeInTheDocument();
		expect(
			within(result).getByText(notCreatedBecause.notAdmin(PULSAR), {
				exact: true,
			}),
		).toBeInTheDocument();
		// The answer names no one for Pulsar, so the line takes the name it was picked under.
		expect(
			within(result).getByText(PULSAR.name, { exact: true }),
		).toBeInTheDocument();
		expect(within(result).getAllByText(CREATED, { exact: true })).toHaveLength(
			2,
		);

		const open = within(result).getAllByRole("link", { name: OPEN })[0];
		expect(open).toHaveAttribute(
			"href",
			`/levels/1/units/${ZENITH.id}/reports/601`,
		);
		expect(open).toHaveAttribute("target", "_blank");
		expect(open).toHaveAttribute("rel", "noopener noreferrer");
		expect(within(open).getByTestId("OpenInNewIcon")).toBeInTheDocument();

		await user.click(open);

		expect(screen.getByRole("dialog")).toBeInTheDocument();
		expect(whereTheReaderIs()).toBe("/reports");
	});

	it("in the desktop app, which opens no second window, Open moves to the report in place and the result closes", async () => {
		const desktop = globalThis as { __TAURI_INTERNALS__?: unknown };
		desktop.__TAURI_INTERNALS__ = {};
		try {
			const { user } = renderTheReportsPage({
				reportsApi: aReportsApiCreating(
					vi.fn().mockResolvedValue([created(ZENITH, 601)]),
				),
			});
			await toTheOwnerStep(user);
			await pickOwner(user, ZENITH);
			await user.click(screen.getByRole("button", { name: createCount(1) }));

			const result = await theResult();
			const open = await within(result).findByRole("link", { name: OPEN });
			expect(open).not.toHaveAttribute("target");
			await user.click(open);

			expect(whereTheReaderIs()).toBe(
				`/levels/1/units/${ZENITH.id}/reports/601`,
			);
			expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
		} finally {
			delete desktop.__TAURI_INTERNALS__;
		}
	});

	it(`when no answer arrives it says it cannot confirm what was created and leads back to Reports`, async () => {
		const { user } = renderTheReportsPage({
			reportsApi: aReportsApiCreating(
				vi.fn().mockRejectedValue(new Error("the network dropped")),
			),
		});

		await toTheOwnerStep(user);
		await pickOwner(user, ZENITH);
		await user.click(screen.getByRole("button", { name: createCount(1) }));

		const result = await theResult();
		expect(
			await within(result).findByText(NOT_CONFIRMED_CREATED, { exact: true }),
		).toBeInTheDocument();
		expect(within(result).queryByText(/^Not created/)).not.toBeInTheDocument();
		await user.click(
			within(result).getByRole("button", { name: GO_TO_REPORTS }),
		);
		expect(whereTheReaderIs()).toBe("/reports");
		expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
	});

	it(`creating the same report twice creates it twice, with no warning`, async () => {
		const createReportsInBulk = vi
			.fn()
			.mockResolvedValueOnce([created(ZENITH, 701)])
			.mockResolvedValueOnce([created(ZENITH, 702)]);
		const { user } = renderTheReportsPage({
			reportsApi: aReportsApiCreating(createReportsInBulk),
		});

		const createForZenith = async () => {
			await toTheOwnerStep(user);
			await pickOwner(user, ZENITH);
			expect(screen.queryByRole("alert")).not.toBeInTheDocument();
			await user.click(screen.getByRole("button", { name: createCount(1) }));
			await user.click(
				await within(await theResult()).findByRole("button", { name: DONE }),
			);
		};
		await createForZenith();
		await createForZenith();

		expect(createReportsInBulk).toHaveBeenCalledTimes(2);
	});

	it(`with no report anywhere yet, the empty page also offers Create reports, on Community too`, async () => {
		renderTheReportsPage({ licence: "community" });

		expect(await screen.findByText(EMPTY, { exact: true })).toBeInTheDocument();
		expect(
			screen.getByRole("button", { name: CREATE_REPORTS }),
		).toBeInTheDocument();
	});
});

describe("At most 50 Teams and Portfolios in one run", () => {
	const selectingAllIn = (
		user: ReturnType<typeof renderTheReportsPage>["user"],
		group: string,
	) =>
		user.click(
			within(screen.getByRole("group", { name: group })).getByRole("button", {
				name: selectAllOf(group),
			}),
		);

	it(
		`30 Teams and 21 Portfolios make 51: Create is disabled and says at most 50`,
		async () => {
			const owners = [
				...manyOwners(TEAM_LEVEL, 30),
				...manyOwners(LEVEL_ABOVE_THE_LEAF_UNITS, 21),
			];
			const { user } = renderTheReportsPage({
				reportsApi: offering(...owners),
				permissions: { adminOf: owners },
			});

			await toTheOwnerStep(user);
			await selectingAllIn(user, TEAMS_GROUP);
			await selectingAllIn(user, PORTFOLIOS_GROUP);

			expect(
				screen.getByRole("button", { name: createCount(51) }),
			).toBeDisabled();
			expect(screen.getByRole("alert")).toHaveTextContent(OWNERS_AT_MOST_50);
			expect(
				screen.getByRole("button", { name: createCount(51) }),
			).toHaveAccessibleDescription(OWNERS_AT_MOST_50);
		},
		RENDER_HEAVY,
	);
});

describe("The wizard waits for what a report needs", () => {
	it(`while it loads, Create reports spins and is disabled, and no wizard opens`, async () => {
		const { user } = renderTheReportsPage({
			reportsApi: aReportsApi({
				getAllReports: vi.fn().mockResolvedValue(everyReport()),
				getCreationOptions: vi.fn(() => neverAnswered()),
			}),
		});
		const button = await screen.findByRole("button", { name: CREATE_REPORTS });
		await waitFor(() => expect(button).toBeEnabled());

		await user.click(button);

		expect(button).toBeDisabled();
		expect(within(button).getByRole("progressbar")).toBeInTheDocument();
		expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
	});

	it(`once it has arrived the wizard opens at its first step, filled`, async () => {
		const { user } = renderTheReportsPage({
			reportsApi: aReportsApiCreating(vi.fn()),
		});

		await pressCreateReports(user);

		const wizard = await screen.findByRole("dialog");
		expect(within(wizard).getByText(THE_TYPE_STEP)).toBeInTheDocument();
		expect(
			within(wizard).getByRole("radio", { name: /^Then & Now/ }),
		).toBeInTheDocument();
	});

	it(`when it cannot be loaded the wizard says so, shows no step, and offers Cancel and Retry`, async () => {
		const { user } = renderTheReportsPage({
			reportsApi: aReportsApi({
				getAllReports: vi.fn().mockResolvedValue(everyReport()),
				getCreationOptions: vi
					.fn()
					.mockRejectedValue(new Error("the network dropped")),
			}),
		});

		await pressCreateReports(user);

		const wizard = await screen.findByRole("dialog");
		expect(
			await within(wizard).findByText(OPTIONS_COULD_NOT_LOAD, { exact: true }),
		).toBeInTheDocument();
		expect(within(wizard).queryByText(THE_TYPE_STEP)).not.toBeInTheDocument();
		expect(
			within(wizard)
				.getAllByRole("button")
				.map((button) => button.textContent),
		).toEqual([CANCEL, RETRY]);
	});

	it(`Retry asks again and opens the first step once it arrives`, async () => {
		const getCreationOptions = vi
			.fn()
			.mockRejectedValueOnce(new Error("the network dropped"))
			.mockResolvedValue(forZenithGravityAndPulsar);
		const { user } = renderTheReportsPage({
			reportsApi: aReportsApi({
				getAllReports: vi.fn().mockResolvedValue(everyReport()),
				getCreationOptions,
			}),
		});

		await pressCreateReports(user);
		await user.click(
			within(await screen.findByRole("dialog")).getByRole("button", {
				name: RETRY,
			}),
		);

		expect(
			await within(screen.getByRole("dialog")).findByText(THE_TYPE_STEP),
		).toBeInTheDocument();
		expect(getCreationOptions).toHaveBeenCalledTimes(2);
	});

	it(`Cancel closes it and creates nothing`, async () => {
		const createReportsInBulk = vi.fn();
		const { user } = renderTheReportsPage({
			reportsApi: aReportsApi({
				getAllReports: vi.fn().mockResolvedValue(everyReport()),
				getCreationOptions: vi
					.fn()
					.mockRejectedValue(new Error("the network dropped")),
				createReportsInBulk,
			}),
		});

		await pressCreateReports(user);
		await user.click(
			within(await screen.findByRole("dialog")).getByRole("button", {
				name: CANCEL,
			}),
		);

		await waitFor(() =>
			expect(screen.queryByRole("dialog")).not.toBeInTheDocument(),
		);
		expect(createReportsInBulk).not.toHaveBeenCalled();
	});
});

describe("When Create reports can be pressed", () => {
	it(`on Community it is shown but disabled, with the Premium licence tooltip`, async () => {
		const { user } = renderTheReportsPage({ licence: "community" });

		const button = await screen.findByRole("button", { name: CREATE_REPORTS });
		await waitFor(() => expect(button).toBeDisabled());
		await user.hover(button.parentElement ?? button);
		expect(await screen.findByRole("tooltip")).toHaveTextContent(
			PREMIUM_LICENSE_TOOLTIP,
		);
	});

	it(`for someone who is Admin of no Team or Portfolio it is disabled and says why`, async () => {
		const { user } = renderTheReportsPage({ permissions: { adminOf: [] } });

		const button = await screen.findByRole("button", { name: CREATE_REPORTS });
		await waitFor(() => expect(button).toBeDisabled());
		await user.hover(button.parentElement ?? button);
		expect(await screen.findByRole("tooltip")).toHaveTextContent(
			new RegExp(`^${NOT_ADMIN_OF_ANY.replaceAll(".", "\\.")}$`),
		);
	});

	it(`while permissions are on their way it is disabled`, async () => {
		const { queryClient } = renderTheReportsPage({ permissions: "loading" });
		// Before the Premium licence has answered the button is disabled anyway, so only a check after it proves
		// that the permissions still on their way are what holds it.
		await waitFor(() =>
			expect(queryClient.getQueryState(["licenseStatus"])?.status).toBe(
				"success",
			),
		);
		await act(() => new Promise((resolve) => setTimeout(resolve, 0)));

		expect(screen.getByRole("button", { name: CREATE_REPORTS })).toBeDisabled();
	});

	it(`when permissions cannot be loaded it stays enabled, so the owner step can say what went wrong`, async () => {
		renderTheReportsPage({ permissions: "failing" });

		await waitFor(async () =>
			expect(
				await screen.findByRole("button", { name: CREATE_REPORTS }),
			).toBeEnabled(),
		);
	});

	it(`where roles are not enforced anyone may press it on Premium`, async () => {
		renderTheReportsPage({ permissions: "rolesNotEnforced" });

		await waitFor(async () =>
			expect(
				await screen.findByRole("button", { name: CREATE_REPORTS }),
			).toBeEnabled(),
		);
	});

	it(`an Admin of one Team on Premium may press it`, async () => {
		renderTheReportsPage({ permissions: { adminOf: [LIGHTSPEED_TEAM] } });

		await waitFor(async () =>
			expect(
				await screen.findByRole("button", { name: CREATE_REPORTS }),
			).toBeEnabled(),
		);
	});
});

describe("Moving through the wizard", () => {
	const aWizardFor = (permissions = { adminOf: [ZENITH, GRAVITY, PULSAR] }) =>
		renderTheReportsPage({
			reportsApi: aReportsApiCreating(
				vi.fn().mockResolvedValue([created(ZENITH, 1)]),
			),
			permissions,
		});

	it(`is titled Create reports and names its steps Type, Then, Metrics & name and Owners, with no Now step`, async () => {
		const { user } = aWizardFor();

		await pressCreateReports(user);

		const wizard = await screen.findByRole("dialog", { name: CREATE_REPORTS });
		for (const label of ["Type", "Then", "Metrics & name", "Owners"]) {
			expect(
				within(wizard).getAllByText(label, { exact: true }).length,
			).toBeGreaterThan(0);
		}
		expect(within(wizard).queryByText("Now", { exact: true })).toBeNull();
	});

	it(`Back leads from Then to the Type step, which offers no Back of its own`, async () => {
		const { user } = aWizardFor();
		await pressCreateReports(user);
		expect(await screen.findByText(THE_TYPE_STEP)).toBeInTheDocument();
		expect(
			screen.queryByRole("button", { name: "Back" }),
		).not.toBeInTheDocument();

		await user.click(screen.getByRole("button", { name: "Next" }));
		await screen.findByRole("button", { name: "90 days" });
		await user.click(screen.getByRole("button", { name: "Back" }));

		expect(await screen.findByText(THE_TYPE_STEP)).toBeInTheDocument();
	});

	it(`while the run is under way the result says so and Escape leaves it open; once answered it closes`, async () => {
		let answer: (outcomes: IReportCreationOutcome[]) => void = () => undefined;
		const { user } = renderTheReportsPage({
			reportsApi: aReportsApiCreating(
				vi.fn(
					() =>
						new Promise<IReportCreationOutcome[]>((resolve) => {
							answer = resolve;
						}),
				),
			),
		});
		await toTheOwnerStep(user);
		await pickOwner(user, ZENITH);
		await pickOwner(user, GRAVITY);
		await user.click(screen.getByRole("button", { name: createCount(2) }));
		const result = await theResult();
		expect(
			await within(result).findByText(creating(2), { exact: true }),
		).toBeInTheDocument();
		expect(within(result).getByRole("progressbar")).toBeInTheDocument();
		expect(
			within(result).queryByRole("button", { name: DONE }),
		).not.toBeInTheDocument();

		fireEvent.keyDown(screen.getByRole("dialog"), { key: "Escape" });
		expect(screen.getByRole("dialog")).toBeInTheDocument();

		await act(async () => answer([created(ZENITH, 1)]));
		await screen.findByRole("button", { name: DONE });
		fireEvent.keyDown(screen.getByRole("dialog"), { key: "Escape" });

		await waitFor(() =>
			expect(screen.queryByRole("dialog")).not.toBeInTheDocument(),
		);
	});
});

describe("Who may press Create reports", () => {
	it(`an Admin of one Portfolio alone on Premium may press it`, async () => {
		renderTheReportsPage({ permissions: { adminOf: [OCEAN_EXPLORER] } });

		await waitFor(async () =>
			expect(
				await screen.findByRole("button", { name: CREATE_REPORTS }),
			).toBeEnabled(),
		);
	});

	it(`for an Admin on Premium it carries no tooltip`, async () => {
		vi.useFakeTimers({ shouldAdvanceTime: true });
		try {
			const { user } = renderTheReportsPage();
			const button = await screen.findByRole("button", {
				name: CREATE_REPORTS,
			});
			await waitFor(() => expect(button).toBeEnabled());

			await user.hover(button.parentElement ?? button);
			await act(() => vi.advanceTimersByTimeAsync(300));

			expect(screen.queryByRole("tooltip")).not.toBeInTheDocument();
		} finally {
			vi.useRealTimers();
		}
	});
});
