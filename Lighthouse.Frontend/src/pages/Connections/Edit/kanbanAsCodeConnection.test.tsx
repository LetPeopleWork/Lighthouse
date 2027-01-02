import { screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import type { InternalAxiosRequestConfig } from "axios";
import { MemoryRouter, Route, Routes } from "react-router";
import { beforeEach, expect, it, vi } from "vitest";
import GeneralSettingsComponent from "../../../components/Common/BaseSettings/GeneralSettingsComponent";
import { TEAM_LEVEL } from "../../../models/Mapping/UnitLevel";
import { unitConnectionsOf } from "../../../modules/connections";
import { ConnectionsApi } from "../../../modules/connections/ConnectionsApi";
import { renderWithTerms } from "../../../tests/FieldTipsTestKit";
import { createMockTeamSettings } from "../../../tests/TestDataProvider";
import EditConnectionPage from "./EditConnection";

// Stands in for the server at the last step before the network, so the tracker reaches the screens by the name the server gives it.
const server = await vi.hoisted(async () => {
	const { default: realAxios } = await import("axios");
	const answer = vi.fn();
	realAxios.defaults.adapter = answer;
	return answer;
});

vi.mock("../../../hooks/useRbacGate", () => ({
	useRbacGate: () => ({ allowed: true, isLoading: false }),
}));
vi.mock("../../../hooks/useRbac", () => ({
	useRbac: () => ({ isLoading: false, isSystemAdmin: true }),
}));

const address = {
	key: "address",
	displayName: "Repository URL",
	isSecret: false,
	isOptional: false,
	isAddress: true,
};
const branch = {
	key: "branch",
	displayName: "Branch (optional)",
	isSecret: false,
	isOptional: true,
	isAddress: false,
};
const token = {
	key: "token",
	displayName: "Access token",
	isSecret: true,
	isOptional: false,
	isAddress: false,
};

const folder = {
	key: "Folder",
	displayName: "Folder",
	isSecret: false,
	isOptional: false,
	isAddress: true,
};

const theTracker = {
	tracker: "KANBAN_AS_CODE",
	name: "Kanban as Code (Folder or git)",
	highestPlace: null,
	signInMethods: [
		{
			key: "open",
			displayName: "HTTPS, no sign-in",
			isPremium: false,
			options: [address, branch],
		},
		{
			key: "token",
			displayName: "HTTPS with access token",
			isPremium: false,
			options: [address, branch, token],
		},
		{
			key: "kanbanascode.folder",
			displayName: "Folder",
			isPremium: false,
			options: [folder],
		},
	],
	options: [],
};

const theChoice = {
	id: 7,
	name: "Lighthouse backlog",
	tracker: "KANBAN_AS_CODE",
	highestPlace: null,
	additionalFields: [],
	defaults: {
		parentSourcesForLeafUnits: null,
		parentSourcesForNonLeafUnits: null,
		dependencyFieldForNonLeafUnits: null,
		sizeEstimateFieldForNonLeafUnits: null,
		featureOwnerFieldForNonLeafUnits: null,
		estimationForLeafUnits: null,
		estimationForNonLeafUnits: null,
	},
	supportedDefaults: [],
};

const theConnectionToAFolder = {
	id: 7,
	name: "Lighthouse backlog",
	tracker: "KANBAN_AS_CODE",
	version: "1",
	signIn: {
		method: "kanbanascode.folder",
		grantedRights: null,
		needsReconnect: false,
		needsConsent: false,
		methods: theTracker.signInMethods,
	},
	options: [
		{
			key: "Folder",
			value: "/storage/repos/backlog",
			isOptional: false,
			secretState: null,
		},
	],
};

const theAnswers: Record<string, unknown> = {
	Trackers: { trackers: [theTracker] },
	ConnectionChoices: { connectionChoices: [theChoice] },
	Connection: { connection: theConnectionToAFolder },
};

beforeEach(() => {
	server.mockImplementation((config: InternalAxiosRequestConfig) =>
		Promise.resolve({
			data: JSON.stringify({
				data: theAnswers[JSON.parse(config.data ?? "{}").operationName] ?? {},
			}),
			status: 200,
			statusText: "",
			headers: { "content-type": "application/json" },
			config,
		}),
	);
});

const fieldsShown = () =>
	screen.getAllByLabelText(/./, { selector: "input" }).map((field) => {
		const { labels } = field as HTMLInputElement;
		return labels?.[0]?.textContent;
	});

it("asks for access, address and branch, and for a token only when the repository needs one", async () => {
	const user = userEvent.setup();
	await renderWithTerms(
		<MemoryRouter initialEntries={["/connections/new"]}>
			<Routes>
				<Route path="/connections/new" element={<EditConnectionPage />} />
			</Routes>
		</MemoryRouter>,
		{},
		{ connectionsApi: new ConnectionsApi() },
	);
	await user.click(
		await screen.findByRole("button", {
			name: "Kanban as Code (Folder or git)",
		}),
	);

	const access = screen.getByRole("combobox", { name: "Access" });
	expect(access).toHaveTextContent("HTTPS, no sign-in");
	expect(fieldsShown()).toEqual(["Repository URL", "Branch (optional)"]);

	await user.click(access);
	await user.click(
		screen.getByRole("option", { name: "HTTPS with access token" }),
	);

	expect(fieldsShown()).toEqual([
		"Repository URL",
		"Branch (optional)",
		"Access token",
	]);
	expect(screen.getByLabelText("Access token")).toHaveAttribute(
		"type",
		"password",
	);
});

it("shows the folder of a stored connection in two fields, and saves another one as one full path", async () => {
	const user = userEvent.setup();
	const connectionsApi = new ConnectionsApi();
	vi.spyOn(connectionsApi, "getAllowedCardFolders").mockResolvedValue([
		"/storage/repos",
	]);
	vi.spyOn(connectionsApi, "checkConnection").mockResolvedValue({
		isValid: true,
	});
	const save = vi
		.spyOn(connectionsApi, "saveConnection")
		.mockResolvedValue({ id: 7, concurrencyToken: "2" });
	await renderWithTerms(
		<MemoryRouter initialEntries={["/connections/7"]}>
			<Routes>
				<Route path="/connections/:id" element={<EditConnectionPage />} />
				<Route path="*" element={null} />
			</Routes>
		</MemoryRouter>,
		{},
		{ connectionsApi },
	);

	const inside = await screen.findByRole("textbox", {
		name: /^Folder inside it/,
	});
	await waitFor(() => expect(inside).toHaveValue("backlog"));
	expect(
		screen.getByRole("combobox", { name: "Allowed folder" }),
	).toHaveTextContent("/storage/repos");

	await user.clear(inside);
	await user.type(inside, "cards");
	await user.click(screen.getByRole("button", { name: "Save" }));

	await waitFor(() => expect(save).toHaveBeenCalledOnce());
	expect(save.mock.lastCall?.[0].options).toEqual([
		expect.objectContaining({ key: "Folder", value: "/storage/repos/cards" }),
	]);
});

it("lets a unit select a workflow and calls it that in the picker", async () => {
	const user = userEvent.setup();
	const connectionsApi = new ConnectionsApi();
	vi.spyOn(connectionsApi, "getBoards").mockResolvedValue([
		{ id: "features/workflow.md", name: "features/workflow.md (LH1)" },
	]);
	const [connection] = unitConnectionsOf(
		(await connectionsApi.getConnectionChoices()) as Parameters<
			typeof unitConnectionsOf
		>[0],
	);
	await renderWithTerms(
		<GeneralSettingsComponent
			level={TEAM_LEVEL}
			settings={createMockTeamSettings()}
			onSettingsChange={vi.fn()}
			workTrackingSystems={[connection]}
			selectedWorkTrackingSystem={connection}
		/>,
		{},
		{ connectionsApi },
	);

	await user.click(screen.getByRole("button", { name: "Select Workflow" }));

	const picker = await screen.findByRole("dialog", { name: "Select Workflow" });
	await waitFor(() =>
		expect(
			within(picker).getByRole("combobox", { name: "Workflow" }),
		).toBeEnabled(),
	);
});
