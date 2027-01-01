import {
	fireEvent,
	screen,
	waitFor,
	waitForElementToBeRemoved,
	within,
} from "@testing-library/react";
import { MemoryRouter } from "react-router";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import type { IConnectionMapping } from "../../../models/Mapping/ConnectionMapping";
import { UsageDataUpdates } from "../../../models/UsageData/UsageData";
import type { ConnectionsApi } from "../../../modules/connections/ConnectionsApi";
import { ApiError } from "../../../services/Api/ApiError";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { UsageDataEventName } from "../../../services/Api/UsageDataEventName";
import {
	createMockApiServiceContext,
	createMockConnectionMappingService,
	createMockLevelService,
} from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import ConnectionMappingTab from "./ConnectionMappingTab";

const { reportUsage } = vi.hoisted(() => ({ reportUsage: vi.fn() }));
vi.mock("../../../services/UsageData/usageDataReporter", async (original) => ({
	...(await original()),
	useUsageDataReporter: () => reportUsage,
}));
vi.mock("../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({
		licenseStatus: { canUsePremiumFeatures: true },
	}),
}));

const Heading = "Additional fields (all levels)";
const CouldNotLoadTheFields = "Could not load the additional fields.";
const NoFields = "No additional fields configured.";
const TheQuestion = "Update 4 Teams and 2 Portfolios?";

const aLevel = (level: number, unitSingular: string, unitPlural: string) => ({
	level,
	ordinal: level,
	unitSingular,
	unitPlural,
	itemSingular: "Item",
	itemPlural: "Items",
	unitCount: 1,
});

type Field = {
	id: number;
	displayName: string;
	reference: string;
	isPredefined?: boolean;
};

const storyPoints: Field = {
	id: 11,
	displayName: "Story Points",
	reference: "customfield_10016",
};
const causedBy: Field = {
	id: 12,
	displayName: "Caused by",
	reference: "customfield_10500",
};

const theMapping: IConnectionMapping = {
	connectionId: 1,
	usesItemTypes: true,
	version: "v-1",
	levels: [
		{
			level: 1,
			unitCount: 0,
			types: [{ name: "Story", onBothLevels: false }],
			defaults: {
				parentSources: null,
				estimation: null,
				dependencyField: null,
				sizeEstimateField: null,
				featureOwnerField: null,
			},
		},
	],
};

/** A refusal as the connections port passes it on. */
const refused = (
	status: number,
	data: string | { code?: string; detail?: string },
) => {
	const { code, detail } = typeof data === "string" ? { detail: data } : data;
	return new ApiError(status, detail || "refused", undefined, undefined, code);
};

/** The server behind the connection's routes: what it stores, and what it answers next. */
const aServer = () => {
	const stored = { fields: [storyPoints, causedBy], token: "token-1" };
	const answerOfTheFields = () =>
		Promise.resolve({
			data: { fields: stored.fields, concurrencyToken: stored.token },
		});
	const readFields = vi.fn(answerOfTheFields);
	const saveFields = vi.fn((body: { fields: Field[] }) => {
		stored.fields = body.fields.map((field) =>
			field.id < 0 ? { ...field, id: 99 } : field,
		);
		stored.token = `${stored.token}-saved`;
		return answerOfTheFields();
	});
	return { stored, readFields, saveFields };
};

const openTheTab = ({
	server = aServer(),
	usedBy = {
		levels: [
			{ level: 1, unitCount: 4 },
			{ level: 2, unitCount: 2 },
		],
	},
	getMapping = vi.fn().mockResolvedValue(theMapping),
} = {}) => {
	const connection = () => ({
		id: 1,
		name: "Jira prod",
		workTrackingSystem: "Jira",
		options: [],
		additionalFieldDefinitions: server.stored.fields,
		usedBy,
	});
	const connectionsApi = {
		getConnections: vi.fn(async () => [connection()]),
		getAdditionalFields: vi.fn(async () => (await server.readFields()).data),
		saveAdditionalFields: vi.fn(
			async (_id: number, save: { fields: Field[] }) =>
				(await server.saveFields(save)).data,
		),
	} as unknown as ConnectionsApi;

	renderWithQueryClient(
		<ApiServiceContext.Provider
			value={createMockApiServiceContext({
				connectionsApi,
				connectionMappingService: {
					...createMockConnectionMappingService(),
					getMapping,
					saveLevelDefaults: vi.fn().mockResolvedValue(undefined),
				},
				levelService: {
					...createMockLevelService(),
					getLevels: vi.fn(async () => [
						aLevel(1, "Team", "Teams"),
						aLevel(2, "Portfolio", "Portfolios"),
					]),
				},
			})}
		>
			<MemoryRouter>
				<ConnectionMappingTab />
			</MemoryRouter>
		</ApiServiceContext.Provider>,
	);
	return server;
};

const theFieldsAreShown = () => screen.findByText("Caused by");

const theDialog = (name: string) => screen.findByRole("dialog", { name });

const fillIn = (dialog: HTMLElement, label: RegExp, value: string): boolean => {
	return fireEvent.change(within(dialog).getByLabelText(label), {
		target: { value },
	});
};

const addFixVersions = async () => {
	fireEvent.click(screen.getByRole("button", { name: "Add Field" }));
	const dialog = await theDialog("Add Field");
	fillIn(dialog, /Display Name/, "Fix Versions");
	fillIn(dialog, /Field Reference/, "fixVersions");
	fireEvent.click(within(dialog).getByRole("button", { name: "Save" }));
};

const rowButton = (field: string, name: "edit" | "delete") =>
	within(screen.getByText(field).closest("li") as HTMLElement).getByRole(
		"button",
		{ name },
	);

const answer = async (choice: "Save and update" | "Save only" | "Cancel") => {
	const question = await theDialog(TheQuestion);
	fireEvent.click(within(question).getByRole("button", { name: choice }));
};

const noDialogIsLeft = () =>
	waitFor(() => expect(screen.queryByRole("dialog")).not.toBeInTheDocument());

const theTypedValuesAreStillThere = () => {
	const dialog = screen.getByRole("dialog", { name: "Add Field" });
	expect(within(dialog).getByLabelText(/Display Name/)).toHaveValue(
		"Fix Versions",
	);
	expect(within(dialog).getByLabelText(/Field Reference/)).toHaveValue(
		"fixVersions",
	);
};

const sent = (server: ReturnType<typeof aServer>, save = 0) =>
	server.saveFields.mock.calls[save]?.[0] as unknown as {
		fields: Field[];
		concurrencyToken: string;
		startUpdates: boolean;
	};

const names = (fields: Field[]) => fields.map((field) => field.displayName);

const fieldsEvents = () =>
	reportUsage.mock.calls
		.map(([event]) => event as { name: string })
		.filter(
			(event) =>
				event.name === UsageDataEventName.WorkTrackingSystemFieldsChanged,
		);

describe("Additional fields on a connection's Connection mapping tab", () => {
	beforeEach(() => {
		reportUsage.mockReset();
	});

	afterEach(() => {
		vi.restoreAllMocks();
	});

	it("shows 'Additional fields (all levels)' above the levels, listing each field", async () => {
		openTheTab();

		await theFieldsAreShown();
		const level = await screen.findByText("Team level");

		expect(screen.getByText("Story Points")).toBeInTheDocument();
		expect(
			screen.getByText(Heading).compareDocumentPosition(level) &
				Node.DOCUMENT_POSITION_FOLLOWING,
		).toBeTruthy();
		const savesAboveTheLevels = screen
			.queryAllByRole("button", { name: /save/i })
			.filter(
				(button) =>
					button.compareDocumentPosition(level) &
					Node.DOCUMENT_POSITION_FOLLOWING,
			);
		expect(savesAboveTheLevels).toEqual([]);
	});

	it("saves an added field at once on 'Save and update', with the whole list and the version it was read at", async () => {
		const server = openTheTab();
		await theFieldsAreShown();

		await addFixVersions();
		expect(server.saveFields).not.toHaveBeenCalled();
		await answer("Save and update");

		await noDialogIsLeft();
		expect(names(sent(server).fields)).toEqual([
			"Story Points",
			"Caused by",
			"Fix Versions",
		]);
		expect(sent(server).concurrencyToken).toBe("token-1");
		expect(sent(server).startUpdates).toBe(true);
		expect(await screen.findByText("Fix Versions")).toBeInTheDocument();
		expect(fieldsEvents()).toEqual([
			{
				name: UsageDataEventName.WorkTrackingSystemFieldsChanged,
				updates: UsageDataUpdates.Now,
			},
		]);
	});

	it("saves an edited field without updating on 'Save only'", async () => {
		const server = openTheTab();
		await theFieldsAreShown();

		fireEvent.click(rowButton("Story Points", "edit"));
		const dialog = await theDialog("Edit Field");
		fillIn(dialog, /Display Name/, "Estimate");
		fireEvent.click(within(dialog).getByRole("button", { name: "Save" }));
		await answer("Save only");

		await noDialogIsLeft();
		expect(names(sent(server).fields)).toEqual(["Estimate", "Caused by"]);
		expect(sent(server).startUpdates).toBe(false);
		expect(fieldsEvents()).toEqual([
			{
				name: UsageDataEventName.WorkTrackingSystemFieldsChanged,
				updates: UsageDataUpdates.Later,
			},
		]);
	});

	it("saves a deleted field at once, after the question", async () => {
		const server = openTheTab();
		await theFieldsAreShown();

		fireEvent.click(rowButton("Caused by", "delete"));
		await answer("Save only");

		await waitFor(() =>
			expect(screen.queryByText("Caused by")).not.toBeInTheDocument(),
		);
		expect(names(sent(server).fields)).toEqual(["Story Points"]);
	});

	it("saves nothing on 'Cancel' and keeps what was typed", async () => {
		const server = openTheTab();
		await theFieldsAreShown();

		await addFixVersions();
		const question = await theDialog(TheQuestion);
		fireEvent.click(within(question).getByRole("button", { name: "Cancel" }));
		await waitForElementToBeRemoved(question);

		theTypedValuesAreStillThere();
		expect(server.saveFields).not.toHaveBeenCalled();
	});

	it("saves at once with no question and no usage event when nobody uses the connection", async () => {
		const server = openTheTab({ usedBy: { levels: [] } });
		await theFieldsAreShown();

		await addFixVersions();

		await noDialogIsLeft();
		expect(server.saveFields).toHaveBeenCalledTimes(1);
		expect(fieldsEvents()).toEqual([]);
	});

	it("says 'Someone changed this meanwhile', keeps what was typed and saves it onto the list read again", async () => {
		const server = openTheTab();
		await theFieldsAreShown();
		server.saveFields.mockImplementationOnce(() => {
			server.stored.fields = [
				...server.stored.fields,
				{ id: 13, displayName: "Severity", reference: "severity" },
			];
			server.stored.token = "token-2";
			return Promise.reject(refused(409, {}));
		});

		await addFixVersions();
		await answer("Save only");

		expect(
			await screen.findByText(/Someone changed this meanwhile/),
		).toBeInTheDocument();
		expect(await screen.findByText("Severity")).toBeInTheDocument();
		theTypedValuesAreStillThere();
		expect(fieldsEvents()).toEqual([]);

		fireEvent.click(
			within(screen.getByRole("dialog", { name: "Add Field" })).getByRole(
				"button",
				{ name: "Save" },
			),
		);
		await answer("Save only");

		await noDialogIsLeft();
		expect(names(sent(server, 1).fields)).toEqual([
			"Story Points",
			"Caused by",
			"Severity",
			"Fix Versions",
		]);
		expect(sent(server, 1).concurrencyToken).toBe("token-2");
	});

	it.each([
		{
			refusal: "the tracker does not accept the fields",
			status: 400,
			data: {
				code: "additional-fields-not-accepted",
				detail: "Jira knows no field 'fixVersions'.",
			},
			says: "Jira knows no field 'fixVersions'.",
		},
		{ refusal: "the plan allows no more", status: 403, data: "", says: null },
	])("keeps what was typed when $refusal", async ({ status, data, says }) => {
		const server = openTheTab();
		await theFieldsAreShown();
		server.saveFields.mockRejectedValueOnce(refused(status, data));

		await addFixVersions();
		await answer("Save and update");

		await waitFor(() =>
			expect(
				screen.queryByRole("dialog", { name: TheQuestion }),
			).not.toBeInTheDocument(),
		);
		if (says !== null) {
			expect(screen.getByText(says)).toBeInTheDocument();
		}
		theTypedValuesAreStillThere();
		expect(fieldsEvents()).toEqual([]);
	});

	it("shows where a field is still used when it cannot be deleted, and keeps it listed", async () => {
		const sentence =
			'"Caused by" cannot be removed. It is the Teams\' Estimation default. Nothing was saved.';
		const server = openTheTab();
		await theFieldsAreShown();
		server.saveFields.mockRejectedValueOnce(
			refused(400, { code: "FIELD_IN_USE", detail: sentence }),
		);

		fireEvent.click(rowButton("Caused by", "delete"));
		await answer("Save only");

		expect(await screen.findByText(sentence)).toBeInTheDocument();
		expect(screen.getByText("Caused by")).toBeInTheDocument();
		expect(
			screen.queryByText(/Someone changed this meanwhile/),
		).not.toBeInTheDocument();
	});

	it("shows only a spinner while the fields are on their way, never 'No additional fields configured.'", async () => {
		const server = aServer();
		server.readFields.mockReturnValue(new Promise<never>(() => {}));
		openTheTab({ server });

		await screen.findByText("Team level");

		expect(screen.getByRole("progressbar")).toBeInTheDocument();
		expect(screen.queryByText(NoFields)).not.toBeInTheDocument();
		expect(screen.queryByText("Caused by")).not.toBeInTheDocument();
		expect(
			screen.queryByRole("button", { name: "Add Field" }),
		).not.toBeInTheDocument();
	});

	it("says 'Could not load the additional fields.' with 'Try again', never an empty list, and reads again", async () => {
		const server = aServer();
		server.readFields.mockRejectedValueOnce(refused(500, ""));
		openTheTab({ server });

		expect(await screen.findByText(CouldNotLoadTheFields)).toBeInTheDocument();
		expect(screen.queryByText(NoFields)).not.toBeInTheDocument();
		fireEvent.click(screen.getByRole("button", { name: "Try again" }));

		expect(await theFieldsAreShown()).toBeInTheDocument();
		expect(screen.queryByText(CouldNotLoadTheFields)).not.toBeInTheDocument();
	});

	it("says 'Could not load the additional fields.' and drops the old list when reading them again fails", async () => {
		const server = openTheTab();
		await theFieldsAreShown();
		server.readFields.mockRejectedValue(refused(500, ""));

		fireEvent.click(rowButton("Caused by", "delete"));
		await answer("Save only");

		expect(await screen.findByText(CouldNotLoadTheFields)).toBeInTheDocument();
		expect(screen.queryByText("Story Points")).not.toBeInTheDocument();
	});

	it.each([
		{
			mapping: "a tracker that uses no types",
			getMapping: () =>
				Promise.resolve({ ...theMapping, usesItemTypes: false, levels: [] }),
		},
		{
			mapping: "a mapping that could not be loaded",
			getMapping: () => Promise.reject(new Error("down")),
		},
	])("shows the fields beside $mapping", async ({ getMapping }) => {
		openTheTab({ getMapping: vi.fn(getMapping) });

		expect(await theFieldsAreShown()).toBeInTheDocument();
		expect(screen.getByText(Heading)).toBeInTheDocument();
	});

	it("offers a field just added to the level defaults without opening the tab again", async () => {
		openTheTab({ usedBy: { levels: [] } });
		await theFieldsAreShown();

		await addFixVersions();
		await noDialogIsLeft();
		fireEvent.click(
			await screen.findByRole("button", { name: "Edit Estimation" }),
		);
		await fireEvent.mouseDown(
			screen.getByRole("combobox", { name: "Estimation Field" }),
		);

		expect(
			await screen.findByRole("option", { name: "Fix Versions" }),
		).toBeInTheDocument();
	});

	it("reads the fields again after a level default is saved, holding 'Add Field' until they are back", async () => {
		const server = openTheTab({ usedBy: { levels: [] } });
		await theFieldsAreShown();
		let arrive = () => {};
		server.readFields.mockImplementationOnce(
			() =>
				new Promise((resolve) => {
					arrive = () =>
						resolve({
							data: {
								fields: server.stored.fields,
								concurrencyToken: "token-after-the-level-save",
							},
						});
				}),
		);

		fireEvent.click(
			await screen.findByRole("button", { name: "Edit Estimation" }),
		);
		fireEvent.click(screen.getByRole("button", { name: "Save" }));
		fireEvent.click(
			within(await theDialog("Change the Estimation default?")).getByRole(
				"button",
				{ name: "Save" },
			),
		);

		await waitFor(() => expect(server.readFields).toHaveBeenCalledTimes(2));
		expect(screen.getByRole("button", { name: "Add Field" })).toBeDisabled();

		arrive();
		await waitFor(() =>
			expect(screen.getByRole("button", { name: "Add Field" })).toBeEnabled(),
		);
		await addFixVersions();
		await noDialogIsLeft();
		expect(sent(server).concurrencyToken).toBe("token-after-the-level-save");
	});
});
