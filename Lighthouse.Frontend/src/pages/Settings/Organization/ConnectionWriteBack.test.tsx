import {
	focusManager,
	onlineManager,
	type QueryClient,
	useQueryClient,
} from "@tanstack/react-query";
import {
	act,
	fireEvent,
	screen,
	waitFor,
	within,
} from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import axios, { AxiosError, type AxiosInstance } from "axios";
import { MemoryRouter } from "react-router";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import ModifyConnectionSettings from "../../../components/Common/Connection/ModifyConnectionSettings";
import type {
	IConnectionMapping,
	IMappedLevel,
} from "../../../models/Mapping/ConnectionMapping";
import { WorkTrackingSystemConnection } from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { WorkTrackingSystemService } from "../../../services/Api/WorkTrackingSystemService";
import { renderWithTerms } from "../../../tests/FieldTipsTestKit";
import {
	createMockApiServiceContext,
	createMockConnectionMappingService,
	createMockUpdateSubscriptionService,
} from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import ConnectionMappingTab from "./ConnectionMappingTab";

const licence = vi.hoisted(() => ({ premium: true }));
vi.mock("../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({
		licenseStatus: { canUsePremiumFeatures: licence.premium },
	}),
}));

const openOAuthPopupMock = vi.hoisted(() =>
	vi.fn(() => Promise.resolve({ status: "success" })),
);
vi.mock("../../../hooks/useOAuthPopup", () => ({
	useOAuthPopup: () => ({ openOAuthPopup: openOAuthPopupMock }),
}));

const AdditionalFieldsUrl =
	"/worktrackingsystemconnections/1/additional-fields";
const WriteBackUrl = "/worktrackingsystemconnections/1/write-back-mappings";
const ChangedMeanwhile = /Someone changed this meanwhile/;
const CouldNotLoadTheMappings = "Could not load the write-back mappings";
const NotOnThisPlan =
	/Write-back mappings are not available on your current plan/;
const NeedsMoreRights = /^Write-back needs more rights\./;

type Scope = "Team" | "Portfolio";

type Mapping = {
	id: number;
	valueSource: string;
	appliesTo: Scope;
	additionalFieldDefinitionId: number;
	targetValueType: string;
	dateFormat: string | null;
};

type Entry = Omit<Mapping, "appliesTo">;

type Save = { mappings: Entry[]; concurrencyToken: string };

const fields = [
	{ id: 11, displayName: "Story Points", reference: "customfield_10016" },
	{ id: 12, displayName: "Caused by", reference: "customfield_10500" },
	{ id: 13, displayName: "Target date", reference: "duedate" },
	{
		id: 14,
		displayName: "Flagged",
		reference: "customfield_10021",
		isPredefined: true,
	},
];

const mappingOf = (
	id: number,
	appliesTo: Scope,
	additionalFieldDefinitionId: number,
): Mapping => ({
	id,
	appliesTo,
	additionalFieldDefinitionId,
	valueSource: "WorkItemAgeCycleTime",
	targetValueType: "Date",
	dateFormat: null,
});

const ageOfTeams = mappingOf(21, "Team", 11);
const dateOfPortfolios: Mapping = {
	...mappingOf(22, "Portfolio", 13),
	valueSource: "ForecastPercentile85",
	targetValueType: "FormattedText",
	dateFormat: "yyyy-MM-dd",
};

const noDefaults = {
	parentSources: null,
	estimation: null,
	dependencyField: null,
	sizeEstimateField: null,
	featureOwnerField: null,
};

const level = (
	place: number,
	type: string,
	writeBackScope?: Scope,
): IMappedLevel & { writeBackScope?: Scope } => ({
	level: place,
	unitCount: 0,
	types: [{ name: type, onBothLevels: false }],
	defaults: noDefaults,
	...(writeBackScope && { writeBackScope }),
});

const theMapping: IConnectionMapping = {
	connectionId: 1,
	usesItemTypes: true,
	version: "v-1",
	levels: [
		level(1, "Story", "Team"),
		level(2, "Epic", "Portfolio"),
		level(3, "Initiative"),
	],
};

const refused = (status: number, data: unknown = "") =>
	new AxiosError("refused", undefined, undefined, undefined, {
		status,
		data,
		statusText: "",
		headers: {},
		config: {} as never,
	});

/** The server behind one connection: its mappings, its one version, and what it refuses. */
const aServer = (mappings: Mapping[] = [ageOfTeams, dateOfPortfolios]) => {
	const stored = { mappings, fields, version: 1 };
	const token = () => `token-${stored.version}`;
	const answerOfTheMappings = () =>
		Promise.resolve({
			data: { mappings: stored.mappings, concurrencyToken: token() },
		});
	const readMappings = vi.fn(answerOfTheMappings);
	const readFields = vi.fn(() =>
		Promise.resolve({
			data: { fields: stored.fields, concurrencyToken: token() },
		}),
	);
	const saveMappings = vi.fn((scope: Scope, save: Save) => {
		if (save.concurrencyToken !== token()) {
			return Promise.reject(refused(409));
		}
		stored.mappings = [
			...stored.mappings.filter((mapping) => mapping.appliesTo !== scope),
			...save.mappings.map((entry, index) => ({
				...entry,
				id: entry.id > 0 ? entry.id : 90 + index,
				appliesTo: scope,
			})),
		];
		stored.version += 1;
		return answerOfTheMappings();
	});
	const someoneElseSaves = (added?: Mapping) => {
		stored.mappings = added ? [...stored.mappings, added] : stored.mappings;
		stored.version += 1;
	};
	return {
		stored,
		token,
		readMappings,
		readFields,
		saveMappings,
		someoneElseSaves,
	};
};

type Server = ReturnType<typeof aServer>;

const openTheTab = ({
	server = aServer(),
	needsWriteConsent = false,
	tracker = "Jira",
} = {}) => {
	const connection = (id: number, name: string) => ({
		id,
		name,
		workTrackingSystem: tracker,
		// The list of connections carries each one's own mappings.
		writeBackMappingDefinitions: id === 1 ? server.stored.mappings : [],
		authenticationMethodKey: "jira.oauth",
		options: [],
		additionalFieldDefinitions: server.stored.fields,
		usedBy: { teams: 0, portfolios: 0 },
		needsWriteConsent,
	});
	const readConnections = vi.fn(() =>
		Promise.resolve({
			data: [connection(1, "Jira prod"), connection(2, "Jira test")],
		}),
	);
	vi.spyOn(axios, "create").mockReturnValue({
		get: vi.fn((url: string) => {
			if (url === WriteBackUrl) {
				return server.readMappings();
			}
			return url === AdditionalFieldsUrl
				? server.readFields()
				: readConnections();
		}),
		put: vi.fn((url: string, body: never) => {
			if (url.startsWith(`${WriteBackUrl}/`)) {
				const scope = url.slice(WriteBackUrl.length + 1).toLowerCase();
				return server.saveMappings(
					scope === "team" ? "Team" : "Portfolio",
					body,
				);
			}
			if (url === AdditionalFieldsUrl) {
				server.someoneElseSaves();
				return server.readFields();
			}
			return Promise.reject(new Error(`nothing expects a PUT on ${url}`));
		}),
	} as unknown as AxiosInstance);

	const moveTheVersion = () => {
		server.someoneElseSaves();
		return Promise.resolve();
	};
	const updateSubscriptionService = createMockUpdateSubscriptionService();
	// A background refresh is running the whole time.
	vi.mocked(updateSubscriptionService.getGlobalUpdateStatus).mockResolvedValue({
		hasActiveUpdates: true,
		activeCount: 1,
	});

	let queryClient: QueryClient | undefined;
	const KeepTheQueryClient = () => {
		queryClient = useQueryClient();
		return null;
	};
	renderWithQueryClient(
		<ApiServiceContext.Provider
			value={createMockApiServiceContext({
				workTrackingSystemService: new WorkTrackingSystemService(),
				oauthService: {
					initiateConnect: vi
						.fn()
						.mockResolvedValue({ authorizationUrl: "https://sign.in" }),
					disconnect: vi.fn(),
				},
				updateSubscriptionService,
				connectionMappingService: {
					...createMockConnectionMappingService(),
					getMapping: vi.fn().mockResolvedValue(theMapping),
					saveLevelDefaults: vi.fn(moveTheVersion),
					addType: vi.fn(moveTheVersion),
					getCopyPreview: vi.fn().mockResolvedValue({
						targetVersion: "v-1",
						sourceVersion: "v-2",
						levels: [],
						removed: [],
						stopReading: [],
						leftWithNone: [],
						alreadyTheSame: false,
					}),
					copyMapping: vi.fn(moveTheVersion),
				},
				levelService: {
					getLevels: vi.fn().mockResolvedValue([]),
				},
			})}
		>
			<MemoryRouter>
				<ConnectionMappingTab />
				<KeepTheQueryClient />
			</MemoryRouter>
		</ApiServiceContext.Provider>,
	);
	const readEverythingAgain = () =>
		act(async () => {
			await queryClient?.invalidateQueries();
		});
	return { server, readConnections, readEverythingAgain };
};

const whileWatchingForUnhandledFailures = () => {
	const unhandled: unknown[] = [];
	const remember = (reason: unknown) => {
		unhandled.push(reason);
	};
	process.on("unhandledRejection", remember);
	return {
		unhandled,
		stopWatching: () => process.off("unhandledRejection", remember),
	};
};

/** The outlined box of the level that lists this type. */
const levelBox = async (type: string) =>
	(await screen.findByText(type)).closest(".MuiPaper-root") as HTMLElement;

const addButton = (box: HTMLElement) =>
	within(box).getByRole("button", { name: "Add write-back" });

const rowButton = (box: HTMLElement, field: string, name: "edit" | "delete") =>
	within(within(box).getByText(field).closest("li") as HTMLElement).getByRole(
		"button",
		{ name },
	);

const pick = async (dialog: HTMLElement, select: string, option: string) => {
	fireEvent.mouseDown(within(dialog).getByRole("combobox", { name: select }));
	fireEvent.click(await screen.findByRole("option", { name: option }));
};

const startAdding = async (box: HTMLElement, field: string) => {
	await within(box).findByRole("button", { name: "Add write-back" });
	fireEvent.click(addButton(box));
	const dialog = await screen.findByRole("dialog");
	await pick(dialog, "Target Field", field);
	return dialog;
};

const saveDialog = (dialog: HTMLElement) =>
	fireEvent.click(within(dialog).getByRole("button", { name: "Save" }));

const noDialogIsLeft = () =>
	waitFor(() => expect(screen.queryByRole("dialog")).not.toBeInTheDocument());

const sent = (server: Server, save = 0) => {
	const [scope, body] = server.saveMappings.mock.calls[save] ?? [];
	return {
		scope,
		token: body?.concurrencyToken,
		mappings: body?.mappings
			.map((entry) => ({
				id: entry.id > 0 ? entry.id : "new",
				field: entry.additionalFieldDefinitionId,
			}))
			// Which place a mapping has in the list means nothing.
			.sort((one, other) => one.field - other.field),
	};
};

describe("Write-back on a connection's Connection mapping tab", () => {
	beforeEach(() => {
		licence.premium = true;
	});

	afterEach(() => {
		vi.restoreAllMocks();
	});

	it("shows 'Write-back' after the Defaults of the Team level and of the level above it, each with its own mappings, and on no higher level", async () => {
		openTheTab();
		const teams = await levelBox("Story");
		const above = await levelBox("Epic");
		const higher = await levelBox("Initiative");

		expect(await within(teams).findByText("Story Points")).toBeInTheDocument();
		expect(within(above).getByText("Target date")).toBeInTheDocument();
		expect(within(teams).queryByText("Target date")).not.toBeInTheDocument();
		expect(within(above).queryByText("Story Points")).not.toBeInTheDocument();
		const defaults = within(teams).getByText("Defaults");
		expect(
			defaults.compareDocumentPosition(within(teams).getByText("Write-back")) &
				Node.DOCUMENT_POSITION_FOLLOWING,
		).toBeTruthy();
		expect(within(above).getByText("Write-back")).toBeInTheDocument();
		expect(within(higher).queryByText("Write-back")).not.toBeInTheDocument();
		expect(
			within(higher).queryByRole("button", { name: "Add write-back" }),
		).not.toBeInTheDocument();
	});

	it.each(["Jira", "AzureDevOps"])(
		"offers 'Add write-back' on a %s connection that holds no mapping yet",
		async (tracker) => {
			openTheTab({ server: aServer([]), tracker });
			const teams = await levelBox("Story");

			expect(
				await within(teams).findByRole("button", { name: "Add write-back" }),
			).toBeEnabled();
		},
	);

	it.each(["Csv", "ServiceNow"])(
		"shows no write-back on a %s connection that holds no mapping, and reads none",
		async (tracker) => {
			const { server } = openTheTab({ server: aServer([]), tracker });
			const teams = await levelBox("Story");

			// The defaults are on screen, so the levels are drawn in full.
			expect(within(teams).getByText("Defaults")).toBeInTheDocument();
			expect(screen.queryByText("Write-back")).not.toBeInTheDocument();
			expect(server.readMappings).not.toHaveBeenCalled();
		},
	);

	it("shows the mappings a CSV connection already holds for removal only, and the block goes with the last one", async () => {
		const { server } = openTheTab({
			server: aServer([ageOfTeams]),
			tracker: "Csv",
		});
		const teams = await levelBox("Story");
		await within(teams).findByText("Story Points");

		expect(
			within(await levelBox("Epic")).queryByText("Write-back"),
		).not.toBeInTheDocument();
		expect(
			within(teams).queryByRole("button", { name: "Add write-back" }),
		).not.toBeInTheDocument();
		expect(
			within(teams).queryByRole("button", { name: "edit" }),
		).not.toBeInTheDocument();
		fireEvent.click(rowButton(teams, "Story Points", "delete"));

		await waitFor(() =>
			expect(screen.queryByText("Write-back")).not.toBeInTheDocument(),
		);
		expect(sent(server)).toEqual({
			scope: "Team",
			token: "token-1",
			mappings: [],
		});
	});

	it("lets a mapping be added, edited and deleted while a background refresh runs", async () => {
		openTheTab();
		const teams = await levelBox("Story");

		await within(teams).findByText("Story Points");

		expect(addButton(teams)).toBeEnabled();
		expect(rowButton(teams, "Story Points", "edit")).toBeEnabled();
		expect(rowButton(teams, "Story Points", "delete")).toBeEnabled();
	});

	it("saves a mapping added in 'Add write-back' at once with that level's list only, and the next save on the other level without 'Someone changed this meanwhile'", async () => {
		const { server, readConnections } = openTheTab();
		const teams = await levelBox("Story");
		const above = await levelBox("Epic");

		const dialog = await startAdding(teams, "Caused by");
		expect
			.soft(within(dialog).getByRole("heading"))
			.toHaveTextContent("Add write-back");
		saveDialog(dialog);
		await noDialogIsLeft();

		expect(sent(server)).toEqual({
			scope: "Team",
			token: "token-1",
			mappings: [
				{ id: 21, field: 11 },
				{ id: "new", field: 12 },
			],
		});
		expect(await within(teams).findByText("Caused by")).toBeInTheDocument();
		await waitFor(() => expect(readConnections).toHaveBeenCalledTimes(2));
		expect(server.readFields).toHaveBeenCalledTimes(2);

		await waitFor(() => expect(addButton(above)).toBeEnabled());
		saveDialog(await startAdding(above, "Story Points"));
		await noDialogIsLeft();

		expect(sent(server, 1)).toEqual({
			scope: "Portfolio",
			token: "token-2",
			mappings: [
				{ id: "new", field: 11 },
				{ id: 22, field: 13 },
			],
		});
		expect(screen.queryByText(ChangedMeanwhile)).not.toBeInTheDocument();
	});

	it("offers no field the tracker supplies itself as a target", async () => {
		openTheTab();
		const teams = await levelBox("Story");
		await within(teams).findByText("Story Points");

		fireEvent.click(addButton(teams));
		fireEvent.mouseDown(
			within(await screen.findByRole("dialog")).getByRole("combobox", {
				name: "Target Field",
			}),
		);

		expect(
			await screen.findByRole("option", { name: "Caused by" }),
		).toBeInTheDocument();
		expect(
			screen.queryByRole("option", { name: "Flagged" }),
		).not.toBeInTheDocument();
	});

	it("saves a change made in 'Edit write-back' and then a delete at once, keeping the rest of the level as it was", async () => {
		const { server } = openTheTab({
			server: aServer([ageOfTeams, mappingOf(23, "Team", 12)]),
		});
		const teams = await levelBox("Story");
		await within(teams).findByText("Story Points");

		fireEvent.click(rowButton(teams, "Story Points", "edit"));
		const dialog = await screen.findByRole("dialog");
		expect
			.soft(within(dialog).getByRole("heading"))
			.toHaveTextContent("Edit write-back");
		await pick(dialog, "Target Field", "Target date");
		saveDialog(dialog);
		await noDialogIsLeft();
		await within(teams).findByText("Target date");
		await waitFor(() =>
			expect(rowButton(teams, "Caused by", "delete")).toBeEnabled(),
		);
		fireEvent.click(rowButton(teams, "Caused by", "delete"));

		await waitFor(() => expect(server.saveMappings).toHaveBeenCalledTimes(2));
		expect(sent(server).mappings).toEqual([
			{ id: 23, field: 12 },
			{ id: 21, field: 13 },
		]);
		expect(sent(server, 1).mappings).toEqual([{ id: 21, field: 13 }]);
		await waitFor(() =>
			expect(within(teams).queryByText("Caused by")).not.toBeInTheDocument(),
		);
	});

	it("holds both levels' 'Add write-back' while one level is saving", async () => {
		const { server } = openTheTab();
		const teams = await levelBox("Story");
		const above = await levelBox("Epic");
		await within(teams).findByText("Story Points");
		server.saveMappings.mockImplementation(() => new Promise(() => {}));

		fireEvent.click(rowButton(teams, "Story Points", "delete"));

		await waitFor(() => expect(addButton(above)).toBeDisabled());
		expect(addButton(teams)).toBeDisabled();
	});

	it("says 'Someone changed this meanwhile', keeps what was typed and then saves only that change onto the list read again", async () => {
		const { server } = openTheTab();
		const teams = await levelBox("Story");
		await within(teams).findByText("Story Points");
		server.someoneElseSaves(mappingOf(77, "Team", 13));

		const dialog = await startAdding(teams, "Caused by");
		saveDialog(dialog);

		expect(await screen.findByText(ChangedMeanwhile)).toBeInTheDocument();
		const open = screen.getByRole("dialog");
		expect(
			within(open).getByRole("combobox", { name: "Target Field" }),
		).toHaveTextContent("Caused by");
		await waitFor(() => expect(server.readMappings).toHaveBeenCalledTimes(2));
		await waitFor(() =>
			expect(within(open).getByRole("button", { name: "Save" })).toBeEnabled(),
		);
		saveDialog(open);
		await noDialogIsLeft();

		expect(sent(server, 1)).toEqual({
			scope: "Team",
			token: "token-2",
			mappings: [
				{ id: 21, field: 11 },
				{ id: "new", field: 12 },
				{ id: 77, field: 13 },
			],
		});
	});

	it("never sends the newer version with the older list when the list was read again while the dialog was open", async () => {
		const { server, readEverythingAgain } = openTheTab();
		const teams = await levelBox("Story");
		await within(teams).findByText("Story Points");
		const dialog = await startAdding(teams, "Caused by");
		server.someoneElseSaves(mappingOf(77, "Team", 13));
		await readEverythingAgain();
		expect(server.readMappings).toHaveBeenCalledTimes(2);
		await within(teams).findByText("Target date");

		saveDialog(dialog);

		await waitFor(() => expect(server.saveMappings).toHaveBeenCalled());
		expect(server.stored.mappings.map((mapping) => mapping.id)).toContain(77);
	});

	it.each([
		{
			change: "a level default is saved",
			make: async () => {
				fireEvent.click(
					(
						await screen.findAllByRole("button", { name: "Edit Estimation" })
					)[0],
				);
				fireEvent.click(screen.getByRole("button", { name: "Save" }));
				fireEvent.click(
					within(await screen.findByRole("dialog")).getByRole("button", {
						name: "Save",
					}),
				);
			},
		},
		{
			change: "an additional field is deleted",
			make: () => {
				const list = screen.getByRole("region", {
					name: "Additional fields (all levels)",
				});
				fireEvent.click(rowButton(list, "Caused by", "delete"));
				return Promise.resolve();
			},
		},
		{
			change: "a type is added",
			make: async () => {
				fireEvent.click(
					screen.getAllByRole("button", { name: "+ Add type" })[0],
				);
				const dialog = await screen.findByRole("dialog");
				fireEvent.change(within(dialog).getByRole("textbox"), {
					target: { value: "Task" },
				});
				fireEvent.click(within(dialog).getByRole("button", { name: "Add" }));
			},
		},
		{
			change: "a mapping is copied from another connection",
			make: async () => {
				fireEvent.click(
					screen.getByRole("button", { name: "Copy mapping from…" }),
				);
				const copy = await screen.findByRole("button", {
					name: "Copy mapping",
				});
				await waitFor(() => expect(copy).toBeEnabled());
				fireEvent.click(copy);
			},
		},
	])(
		"saves without 'Someone changed this meanwhile' after $change on the same tab",
		async ({ make }) => {
			const { server } = openTheTab();
			const teams = await levelBox("Story");
			await within(teams).findByText("Story Points");

			await make();
			await waitFor(() => expect(server.readMappings).toHaveBeenCalledTimes(2));
			await noDialogIsLeft();
			await waitFor(() =>
				expect(rowButton(teams, "Story Points", "delete")).toBeEnabled(),
			);
			fireEvent.click(rowButton(teams, "Story Points", "delete"));

			await waitFor(() => expect(server.saveMappings).toHaveBeenCalledTimes(1));
			expect(sent(server).token).toBe("token-2");
		},
	);

	it("says 'Write-back mappings are not available on your current plan' when the server refuses a save for the plan, keeping what was typed", async () => {
		const { server } = openTheTab();
		const teams = await levelBox("Story");
		await within(teams).findByText("Story Points");
		server.saveMappings.mockImplementation(() => Promise.reject(refused(403)));

		saveDialog(await startAdding(teams, "Caused by"));

		expect(await screen.findByText(NotOnThisPlan)).toBeInTheDocument();
		expect(
			within(screen.getByRole("dialog")).getByRole("combobox", {
				name: "Target Field",
			}),
		).toHaveTextContent("Caused by");
		expect(server.readMappings).toHaveBeenCalledTimes(1);

		fireEvent.click(
			within(screen.getByRole("dialog")).getByRole("button", {
				name: "Cancel",
			}),
		);
		await noDialogIsLeft();
		expect(screen.queryByText(NotOnThisPlan)).not.toBeInTheDocument();
	});

	it("drops the refusal of a delete with the next save", async () => {
		const { server } = openTheTab();
		const teams = await levelBox("Story");
		await within(teams).findByText("Story Points");
		server.saveMappings.mockImplementationOnce(() =>
			Promise.reject(refused(403)),
		);
		fireEvent.click(rowButton(teams, "Story Points", "delete"));
		expect(await within(teams).findByText(NotOnThisPlan)).toBeInTheDocument();

		await waitFor(() =>
			expect(rowButton(teams, "Story Points", "delete")).toBeEnabled(),
		);
		fireEvent.click(rowButton(teams, "Story Points", "delete"));

		await waitFor(() =>
			expect(within(teams).queryByText("Story Points")).not.toBeInTheDocument(),
		);
		expect(within(teams).queryByText(NotOnThisPlan)).not.toBeInTheDocument();
	});

	it("keeps the list it shows when the connection to the server comes back", async () => {
		const { server } = openTheTab();
		const teams = await levelBox("Story");
		await within(teams).findByText("Story Points");

		await act(async () => {
			focusManager.setFocused(false);
			focusManager.setFocused(true);
			onlineManager.setOnline(false);
			onlineManager.setOnline(true);
			await Promise.resolve();
		});
		focusManager.setFocused(undefined);

		expect(server.readMappings).toHaveBeenCalledTimes(1);
	});

	it("shows only a spinner in the block while the fields are still on their way", async () => {
		const server = aServer();
		server.readFields.mockImplementation(() => new Promise(() => {}));
		openTheTab({ server });
		const teams = await levelBox("Story");
		await waitFor(() => expect(server.readMappings).toHaveBeenCalled());
		await act(() => Promise.resolve());

		expect(within(teams).getByRole("progressbar")).toBeInTheDocument();
		expect(
			within(teams).queryByRole("button", { name: "Add write-back" }),
		).not.toBeInTheDocument();
	});

	it("without Premium offers no usable add or edit, says why with 'This feature requires a premium license.', and still deletes", async () => {
		licence.premium = false;
		const { server } = openTheTab();
		const teams = await levelBox("Story");
		await within(teams).findByText("Story Points");

		expect(addButton(teams)).toBeDisabled();
		expect(rowButton(teams, "Story Points", "edit")).toBeDisabled();
		await userEvent.hover(addButton(teams).parentElement as HTMLElement);
		expect(await screen.findByRole("tooltip")).toHaveTextContent(
			"This feature requires a premium license.",
		);
		fireEvent.click(rowButton(teams, "Story Points", "delete"));

		await waitFor(() =>
			expect(within(teams).queryByText("Story Points")).not.toBeInTheDocument(),
		);
		expect(sent(server).mappings).toEqual([]);
	});

	it("shows 'Write-back needs more rights.' under a level that holds mappings when the sign-in may only read", async () => {
		openTheTab({ server: aServer([ageOfTeams]), needsWriteConsent: true });
		const teams = await levelBox("Story");
		const above = await levelBox("Epic");

		expect(await within(teams).findByText(NeedsMoreRights)).toBeInTheDocument();
		await within(above).findByRole("button", { name: "Add write-back" });
		expect(within(above).queryByText(NeedsMoreRights)).not.toBeInTheDocument();
	});

	it("no longer shows 'Write-back needs more rights.' as current when the connection cannot be read again after signing in", async () => {
		const watch = whileWatchingForUnhandledFailures();
		try {
			const { readConnections } = openTheTab({
				server: aServer([ageOfTeams]),
				needsWriteConsent: true,
			});
			const teams = await levelBox("Story");
			await within(teams).findByText(NeedsMoreRights);
			readConnections.mockRejectedValue(refused(500));

			fireEvent.click(
				within(teams).getByRole("button", { name: "Sign in again" }),
			);

			expect(
				await screen.findByText("Could not load the mapping."),
			).toBeInTheDocument();
			expect(screen.queryByText(NeedsMoreRights)).not.toBeInTheDocument();
			expect(readConnections).toHaveBeenCalledTimes(2);
			expect(watch.unhandled).toEqual([]);
		} finally {
			watch.stopWatching();
		}
	});

	it("shows only a spinner in the block while the mappings are on their way, never 'No write-back configured.'", async () => {
		const server = aServer();
		server.readMappings.mockImplementation(() => new Promise(() => {}));
		openTheTab({ server });
		const teams = await levelBox("Story");

		expect(await within(teams).findByRole("progressbar")).toBeInTheDocument();
		expect(
			within(teams).queryByText("No write-back configured."),
		).not.toBeInTheDocument();
		expect(
			within(teams).queryByRole("button", { name: "Add write-back" }),
		).not.toBeInTheDocument();
	});

	it("says 'Could not load the write-back mappings' with 'Try again', never an empty list, and reads again", async () => {
		const server = aServer();
		server.readMappings.mockRejectedValueOnce(refused(500));
		openTheTab({ server });
		const teams = await levelBox("Story");

		expect(
			await within(teams).findByText(CouldNotLoadTheMappings),
		).toBeInTheDocument();
		expect(
			within(teams).queryByText("No write-back configured."),
		).not.toBeInTheDocument();
		fireEvent.click(within(teams).getByRole("button", { name: "Try again" }));

		expect(await within(teams).findByText("Story Points")).toBeInTheDocument();
		expect(server.readFields).toHaveBeenCalledTimes(2);
	});

	it("says 'Could not load the write-back mappings' and drops the old list when reading them again fails", async () => {
		const { server, readEverythingAgain } = openTheTab();
		const teams = await levelBox("Story");
		await within(teams).findByText("Story Points");
		server.readMappings.mockRejectedValue(refused(500));

		await readEverythingAgain();

		expect(
			await within(teams).findByText(CouldNotLoadTheMappings),
		).toBeInTheDocument();
		expect(within(teams).queryByText("Story Points")).not.toBeInTheDocument();
	});
});

const urlOption = {
	key: "url",
	displayName: "Organization URL",
	isSecret: false,
	isOptional: false,
};

const aConnectionThatWritesBack = () =>
	Object.assign(
		new WorkTrackingSystemConnection({
			id: 7,
			name: "Fabrikam ADO",
			workTrackingSystem: "AzureDevOps",
			authenticationMethodKey: "ado.oauth",
			availableAuthenticationMethods: [
				{
					key: "ado.oauth",
					displayName: "Azure DevOps (OAuth)",
					options: [urlOption],
				},
			],
			options: [{ ...urlOption, value: "https://dev.azure.com/fabrikam" }],
			additionalFieldDefinitions: [fields[0]],
			writeBackMappingDefinitions: [
				{
					id: 21,
					valueSource: 0,
					appliesTo: 0,
					additionalFieldDefinitionId: 11,
					targetValueType: 0,
					dateFormat: null,
				},
			],
			usedBy: { teams: 0, portfolios: 0 },
			defaults: {},
			supportedDefaults: [],
		}),
		{ needsWriteConsent: true },
	);

describe("Write-back and the connection page", () => {
	afterEach(() => {
		vi.restoreAllMocks();
	});

	it("shows no write-back on the connection page and saves the connection without a mapping list", async () => {
		const put = vi.fn((_url: string, _body: object) =>
			Promise.resolve({ data: aConnectionThatWritesBack() }),
		);
		vi.spyOn(axios, "create").mockReturnValue({
			put,
		} as unknown as AxiosInstance);
		const service = new WorkTrackingSystemService();
		await renderWithTerms(
			<MemoryRouter>
				<ModifyConnectionSettings
					title="Update Connection"
					getSupportedSystems={vi.fn().mockResolvedValue([])}
					getConnectionSettings={vi
						.fn()
						.mockResolvedValue(aConnectionThatWritesBack())}
					saveConnectionSettings={(connection) =>
						service.updateWorkTrackingSystemConnection(connection)
					}
					validateConnectionSettings={vi
						.fn()
						.mockResolvedValue({ isValid: true })}
				/>
			</MemoryRouter>,
			{},
			{},
		);
		await screen.findByDisplayValue("Fabrikam ADO");

		expect(screen.queryByText("Sync with Source")).not.toBeInTheDocument();
		expect(screen.queryByText(NeedsMoreRights)).not.toBeInTheDocument();
		await userEvent.click(screen.getByRole("button", { name: "Save" }));

		await waitFor(() => expect(put).toHaveBeenCalledTimes(1));
		expect(put.mock.calls[0]?.[1]).not.toHaveProperty(
			"writeBackMappingDefinitions",
		);
	});
});
