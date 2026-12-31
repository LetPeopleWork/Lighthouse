import { fireEvent, screen, waitFor, within } from "@testing-library/react";
import type React from "react";
import { MemoryRouter } from "react-router";
import { describe, expect, it, vi } from "vitest";
import type { IMappedLevel } from "../../../models/Mapping/ConnectionMapping";
import type { IMappingCopyPreview } from "../../../models/Mapping/MappingCopyPreview";
import {
	type IWorkTrackingSystemConnection,
	WorkTrackingSystemConnection,
} from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import type { IConnectionMappingService } from "../../../services/Api/ConnectionMappingService";
import { TerminologyProvider } from "../../../services/TerminologyContext";
import {
	createMockApiServiceContext,
	createMockConnectionMappingService,
	createMockTerminologyService,
} from "../../../tests/MockApiServiceProvider";
import { createMockConnectionList } from "../../../tests/mockConnectionList";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import ConnectionMappingTab from "./ConnectionMappingTab";
import CopyMappingDialog from "./CopyMappingDialog";

// ---------------------------------------------------------------------------------------------
// The instance the System Admin looks at: Teams are Squads, Portfolios are Programs
// ---------------------------------------------------------------------------------------------

const TARGET = 5;
const SOURCE = 1;
const OTHER_SOURCE = 2;
const PLATFORM_TEAM = 11;
const OPS_TEAM = 12;

const aJira = (id: number, name: string, host: string) =>
	Object.assign(
		new WorkTrackingSystemConnection({
			id,
			name,
			workTrackingSystem: "Jira",
			options: [
				{
					key: "url",
					value: `https://${host}/`,
					isSecret: false,
					isOptional: false,
				},
			],
		}),
		{ usedBy: { teams: 0, portfolios: 0 }, writeBackMappingDefinitions: [] },
	);

const theTarget = () =>
	aJira(TARGET, "Jira writeback", "lpw-writeback.atlassian.net");

const theSources = () => [
	aJira(SOURCE, "Jira production", "letpeoplework.atlassian.net"),
	aJira(OTHER_SOURCE, "Jira staging", "another.atlassian.net"),
];

const theWords = () => [
	{
		level: 1,
		ordinal: 1,
		unitSingular: "Squad",
		unitPlural: "Squads",
		itemSingular: "Work Item",
		itemPlural: "Work Items",
		unitCount: 3,
	},
	{
		level: 2,
		ordinal: 2,
		unitSingular: "Program",
		unitPlural: "Programs",
		itemSingular: "Feature",
		itemPlural: "Features",
		unitCount: 0,
	},
];

const level = (
	key: number,
	types: string[],
	onBothLevels: string[] = [],
): IMappedLevel => ({
	level: key,
	unitCount: 2,
	types: types.map((name) => ({
		name,
		onBothLevels: onBothLevels.includes(name),
	})),
});

/** Copying onto the target would give it the source's lists, take Spike off the Squad level and leave Ops Team with none. */
const thePreview = (
	overrides: Partial<IMappingCopyPreview> = {},
): IMappingCopyPreview => ({
	targetConnectionId: TARGET,
	sourceConnectionId: SOURCE,
	targetVersion: "target-v3",
	sourceVersion: "source-v8",
	levels: [
		level(1, ["Story", "Bug", "Task"]),
		level(2, ["Epic", "Initiative"]),
	],
	removed: [{ level: 1, type: "Spike" }],
	stopReading: [
		{
			level: 1,
			id: PLATFORM_TEAM,
			name: "Platform Team",
			types: ["Spike"],
		},
		{ level: 1, id: OPS_TEAM, name: "Ops Team", types: ["Spike"] },
	],
	leftWithNone: [{ level: 1, id: OPS_TEAM, name: "Ops Team" }],
	alreadyTheSame: false,
	...overrides,
});

const COULD_NOT_COPY = "Could not copy. Try again.";
const ALREADY_THE_SAME = "The mapping is already the same.";

// ---------------------------------------------------------------------------------------------
// Steps
// ---------------------------------------------------------------------------------------------

const withTheApi = (
	connectionMappingService: IConnectionMappingService,
	ui: React.ReactElement,
	connections: IWorkTrackingSystemConnection[] = [],
	getLevels = () => Promise.resolve(theWords()),
) => {
	const terminologyService = createMockTerminologyService();
	terminologyService.getAllTerminology = vi.fn().mockResolvedValue([]);
	const connectionList = createMockConnectionList();
	connectionList.getConnections = vi.fn().mockResolvedValue(connections);
	renderWithQueryClient(
		<ApiServiceContext.Provider
			value={createMockApiServiceContext({
				connectionsApi: connectionList,
				connectionMappingService,
				terminologyService,
				levelService: { getLevels: vi.fn(getLevels) },
			})}
		>
			<TerminologyProvider>
				<MemoryRouter>{ui}</MemoryRouter>
			</TerminologyProvider>
		</ApiServiceContext.Provider>,
	);
};

/** The admin opens the dialog on the target connection; the mapping service answers as the scenario says. */
const openTheDialog = (
	service: Partial<IConnectionMappingService>,
	getLevels?: () => Promise<ReturnType<typeof theWords>>,
) => {
	const connectionMappingService = {
		...createMockConnectionMappingService(),
		...service,
	};
	const onClose = vi.fn();
	const onCopied = vi.fn();
	withTheApi(
		connectionMappingService,
		<CopyMappingDialog
			open
			target={theTarget()}
			sources={theSources()}
			onClose={onClose}
			onCopied={onCopied}
		/>,
		[],
		getLevels,
	);
	return { connectionMappingService, onClose, onCopied };
};

const theCopyButton = () =>
	screen.getByRole("button", { name: "Copy mapping" });

/** A line of the dialog by what it reads, whichever elements it is split over. */
const theLine = (text: string) =>
	screen.getAllByText((_, element) => {
		const whole = (each: Element | null) =>
			each?.textContent?.replace(/\s+/g, " ").trim() === text;
		return whole(element) && !Array.from(element?.children ?? []).some(whole);
	});

const thePreviewIsShown = async () =>
	expect(await screen.findByText(/Platform Team/)).toBeVisible();

// ---------------------------------------------------------------------------------------------
// Scenarios
// ---------------------------------------------------------------------------------------------

describe("Copy mapping to a connection", () => {
	it("shows the result per level, the removed types, the Squads that stop reading and the one left with no type, before Copy mapping", async () => {
		const getCopyPreview = vi.fn().mockResolvedValue(thePreview());
		openTheDialog({ getCopyPreview });

		expect(
			await screen.findByRole("heading", {
				name: "Copy mapping to Jira writeback",
			}),
		).toBeVisible();
		await thePreviewIsShown();
		expect(
			getCopyPreview,
			"the preview is asked for the target and the first same-kind connection",
		).toHaveBeenCalledWith(TARGET, SOURCE);
		expect(
			theLine("Squad level: Story, Bug, Task"),
			"the Squad level reads the source's list",
		).toHaveLength(1);
		expect(theLine("Program level: Epic, Initiative")).toHaveLength(1);
		expect(theLine("Removed: Spike (Squad level)")).toHaveLength(1);
		expect(theLine("Platform Team stops reading Spike.")).toHaveLength(1);
		expect(
			theLine(
				"Ops Team reads no Work Item types and is not refreshed until one is ticked.",
			),
		).toHaveLength(1);
		expect(
			screen.queryByText(ALREADY_THE_SAME),
			"a copy that changes something does not say it is the same",
		).toBeNull();
		expect(theCopyButton()).toBeEnabled();
		for (const line of [
			"Squad level: Story, Bug, Task",
			"Program level: Epic, Initiative",
			"Removed: Spike (Squad level)",
			"Platform Team stops reading Spike.",
		]) {
			expect(
				theLine(line)[0].compareDocumentPosition(theCopyButton()) &
					Node.DOCUMENT_POSITION_FOLLOWING,
				`${line} comes before the Copy mapping button`,
			).toBeTruthy();
		}
	});

	it("copies with the versions it was shown and every Squad the preview named, then tells the tab it is done", async () => {
		const copyMapping = vi.fn().mockResolvedValue(undefined);
		const { onCopied } = openTheDialog({
			getCopyPreview: vi.fn().mockResolvedValue(thePreview()),
			copyMapping,
		});
		await thePreviewIsShown();

		fireEvent.click(theCopyButton());

		await waitFor(() => expect(onCopied).toHaveBeenCalledTimes(1));
		expect(copyMapping).toHaveBeenCalledWith(
			TARGET,
			SOURCE,
			"target-v3",
			"source-v8",
			[
				{ level: 1, id: PLATFORM_TEAM },
				{ level: 1, id: OPS_TEAM },
			],
		);
	});

	it("shows the preview of the connection picked in From, not the first one", async () => {
		const getCopyPreview = vi.fn((_target: number, source: number) =>
			Promise.resolve(
				source === SOURCE
					? thePreview()
					: thePreview({
							sourceConnectionId: OTHER_SOURCE,
							levels: [level(1, ["Defect"]), level(2, [])],
							removed: [],
							stopReading: [],
							leftWithNone: [],
						}),
			),
		);
		openTheDialog({ getCopyPreview });
		await thePreviewIsShown();

		fireEvent.mouseDown(screen.getByRole("combobox", { name: /From/ }));
		fireEvent.click(
			await screen.findByRole("option", { name: "Jira staging" }),
		);

		await waitFor(() =>
			expect(getCopyPreview).toHaveBeenCalledWith(TARGET, OTHER_SOURCE),
		);
		expect(await screen.findAllByText(/Defect/)).not.toHaveLength(0);
		expect(
			screen.queryByText(/Platform Team/),
			"the first source's preview is gone",
		).toBeNull();
	});

	it("warns about a type the copy puts on both levels, in the words of the levels", async () => {
		openTheDialog({
			getCopyPreview: vi.fn().mockResolvedValue(
				thePreview({
					levels: [
						level(1, ["Story", "Bug"], ["Story"]),
						level(2, ["Epic", "Story"], ["Story"]),
					],
				}),
			),
		});

		await thePreviewIsShown();
		expect(
			theLine(
				"Story is on two levels. Lighthouse is not meant to be used this way: it often means a type is missing in your tracker. Each Squad's and Program's query decides which Story items it reads.",
			),
			"one line for the type, not one per level",
		).toHaveLength(1);
	});

	it("shows the preview and allows the copy while the level names are still on their way", async () => {
		openTheDialog(
			{ getCopyPreview: vi.fn().mockResolvedValue(thePreview()) },
			() => new Promise(() => {}),
		);

		await thePreviewIsShown();
		expect(screen.queryByRole("progressbar")).toBeNull();
		expect(theCopyButton()).toBeEnabled();
	});

	it("says the mapping is already the same and does not allow the copy", async () => {
		const copyMapping = vi.fn();
		openTheDialog({
			getCopyPreview: vi.fn().mockResolvedValue(
				thePreview({
					removed: [],
					stopReading: [],
					leftWithNone: [],
					alreadyTheSame: true,
				}),
			),
			copyMapping,
		});

		expect(await screen.findByText(ALREADY_THE_SAME)).toBeVisible();
		expect(theCopyButton()).toBeDisabled();
		fireEvent.click(theCopyButton());
		expect(copyMapping).not.toHaveBeenCalled();
	});

	it("shows a lone spinner while the preview loads, with no result, no error and no way to copy yet", () => {
		openTheDialog({
			getCopyPreview: vi.fn(() => new Promise<IMappingCopyPreview>(() => {})),
		});

		const dialog = screen.getByRole("dialog");
		expect(within(dialog).getByRole("progressbar")).toBeVisible();
		expect(within(dialog).queryByText(/Removed:/)).toBeNull();
		expect(within(dialog).queryByText(/level:/)).toBeNull();
		expect(within(dialog).queryByText(ALREADY_THE_SAME)).toBeNull();
		expect(within(dialog).queryByText(COULD_NOT_COPY)).toBeNull();
		expect(theCopyButton()).toBeDisabled();
	});

	it("says it could not copy when the preview fails, keeps the dialog open and copies nothing", async () => {
		const copyMapping = vi.fn();
		const { onClose, onCopied } = openTheDialog({
			getCopyPreview: vi.fn().mockRejectedValue(new Error("down")),
			copyMapping,
		});

		expect(await screen.findByText(COULD_NOT_COPY)).toBeVisible();
		fireEvent.click(theCopyButton());
		expect(
			screen.getByRole("heading", {
				name: "Copy mapping to Jira writeback",
			}),
		).toBeVisible();
		expect(copyMapping).not.toHaveBeenCalled();
		expect(onClose).not.toHaveBeenCalled();
		expect(onCopied).not.toHaveBeenCalled();
	});

	it("says it could not copy when the copy fails, keeps the dialog open with the preview and lets the admin try again", async () => {
		const copyMapping = vi
			.fn()
			.mockRejectedValueOnce(new Error("changed meanwhile"))
			.mockResolvedValue(undefined);
		const { onClose, onCopied } = openTheDialog({
			getCopyPreview: vi.fn().mockResolvedValue(thePreview()),
			copyMapping,
		});
		await thePreviewIsShown();

		fireEvent.click(theCopyButton());

		expect(await screen.findByText(COULD_NOT_COPY)).toBeVisible();
		expect(
			onClose,
			"a failed copy keeps the dialog open",
		).not.toHaveBeenCalled();
		expect(
			onCopied,
			"a failed copy tells the tab nothing",
		).not.toHaveBeenCalled();
		expect(screen.getByText(/Platform Team/)).toBeVisible();
		await waitFor(() => expect(theCopyButton()).toBeEnabled());
		fireEvent.click(theCopyButton());
		await waitFor(() => expect(onCopied).toHaveBeenCalledTimes(1));
		expect(copyMapping).toHaveBeenCalledTimes(2);
	});

	it("answers a copy refused as changed meanwhile by reading a fresh preview, and sends the versions of that preview on the next try", async () => {
		const getCopyPreview = vi
			.fn()
			.mockResolvedValueOnce(thePreview())
			.mockResolvedValue(
				thePreview({ targetVersion: "target-v4", sourceVersion: "source-v9" }),
			);
		const copyMapping = vi
			.fn()
			.mockRejectedValueOnce(new Error("mapping changed meanwhile"))
			.mockResolvedValue(undefined);
		const { onCopied } = openTheDialog({ getCopyPreview, copyMapping });
		await thePreviewIsShown();

		fireEvent.click(theCopyButton());
		expect(await screen.findByText(COULD_NOT_COPY)).toBeVisible();
		let tried = false;
		await waitFor(() => {
			if (!tried && !(theCopyButton() as HTMLButtonElement).disabled) {
				tried = true;
				fireEvent.click(theCopyButton());
			}
			expect(copyMapping).toHaveBeenCalledTimes(2);
		});

		expect(
			getCopyPreview,
			"the preview is read again after the refused copy",
		).toHaveBeenCalledTimes(2);
		expect(
			copyMapping.mock.calls[1].slice(2, 4),
			"the second copy carries the versions of the fresh preview, not the old ones",
		).toEqual(["target-v4", "source-v9"]);
		await waitFor(() => expect(onCopied).toHaveBeenCalledTimes(1));
	});
});

// ---------------------------------------------------------------------------------------------
// The button on the connection's sub-tab
// ---------------------------------------------------------------------------------------------

const aConnection = (
	id: number,
	name: string,
	workTrackingSystem: "Jira" | "AzureDevOps" | "Linear",
	host?: string,
) =>
	Object.assign(
		new WorkTrackingSystemConnection({
			id,
			name,
			workTrackingSystem,
			options: host
				? [
						{
							key: "url",
							value: `https://${host}/`,
							isSecret: false,
							isOptional: false,
						},
					]
				: [],
		}),
		{ usedBy: { teams: 0, portfolios: 0 }, writeBackMappingDefinitions: [] },
	);

const typesByConnection = (id: number) =>
	id === 3 ? ["Defect"] : ["Story", "Spike"];

const mappingOf = (id: number) =>
	Promise.resolve({
		connectionId: id,
		usesItemTypes: id !== 4 && id !== 5,
		version: `v-${id}`,
		levels: [level(1, typesByConnection(id)), level(2, ["Epic"])],
	});

describe("Organization, Connection mapping, Copy mapping from…", () => {
	it("offers the button above the level rows of a Jira connection that has a Jira source, and on no Azure DevOps connection without one and no Linear connection", async () => {
		const connections = [
			aConnection(1, "Jira One", "Jira", "letpeoplework.atlassian.net"),
			aConnection(2, "Jira Two", "Jira", "lpw-writeback.atlassian.net"),
			aConnection(3, "Azure", "AzureDevOps", "dev.azure.com"),
			aConnection(4, "Linear One", "Linear"),
			aConnection(5, "Linear Two", "Linear"),
		];
		const getCopyPreview = vi.fn().mockResolvedValue(thePreview());
		const connectionMappingService = {
			...createMockConnectionMappingService(),
			getMapping: vi.fn(mappingOf),
			getCopyPreview,
		};
		withTheApi(connectionMappingService, <ConnectionMappingTab />, connections);
		const theButton = () =>
			screen.queryByRole("button", { name: "Copy mapping from…" });

		fireEvent.click(await screen.findByRole("tab", { name: "Azure" }));
		expect(await screen.findByText("Defect")).toBeVisible();
		expect(
			theButton(),
			"the only Azure DevOps connection has no source of its kind",
		).toBeNull();
		fireEvent.click(screen.getByRole("tab", { name: "Linear One" }));
		expect(
			await screen.findByText("Linear does not use types; nothing to map."),
		).toBeVisible();
		expect(
			theButton(),
			"Linear never has it, though another Linear connection exists",
		).toBeNull();

		fireEvent.click(screen.getByRole("tab", { name: "Jira One" }));
		expect(await screen.findByText("Spike")).toBeVisible();
		const button = screen.getByRole("button", { name: "Copy mapping from…" });
		expect(
			button.compareDocumentPosition(screen.getByText("Squad level")) &
				Node.DOCUMENT_POSITION_FOLLOWING,
			"the button sits above the level rows",
		).toBeTruthy();
		fireEvent.click(button);
		expect(
			await screen.findByRole("heading", {
				name: "Copy mapping to Jira One",
			}),
		).toBeVisible();
		await waitFor(() => expect(getCopyPreview).toHaveBeenCalledWith(1, 2));

		await thePreviewIsShown();
		const readsBeforeTheCopy =
			connectionMappingService.getMapping.mock.calls.length;
		fireEvent.click(theCopyButton());

		await waitFor(() =>
			expect(screen.queryByRole("dialog")).not.toBeInTheDocument(),
		);
		expect(
			connectionMappingService.getMapping.mock.calls.length,
		).toBeGreaterThan(readsBeforeTheCopy);
	});
});
