import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { fireEvent, render, screen, within } from "@testing-library/react";
import { AxiosError, type InternalAxiosRequestConfig } from "axios";
import { MemoryRouter } from "react-router";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { TerminologyProvider } from "../../../services/TerminologyContext";
import ConnectionsSettings from "./ConnectionsSettings";

// Stands in for the server at the last step before the network. A stand-in for anything closer to the page once hid that
// a refused delete was taken for a success.
const server = await vi.hoisted(async () => {
	const { default: realAxios } = await import("axios");
	const answer = vi.fn();
	realAxios.defaults.adapter = answer;
	return answer;
});

const STILL_IN_USE =
	"Cannot delete this connection because it is still in use.";

type Reply = { status: number; body: unknown };

const CONNECTIONS_ON_REST = "/worktrackingsystemconnections";

const northwind = {
	id: 2,
	name: "Northwind ADO",
	tracker: "AZURE_DEV_OPS",
	version: "5f0c1e52-6b0e-4d7e-9a53-0a4c7d1f2b11",
	highestPlace: null,
	additionalFields: [],
	writeBackMappings: [],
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
	signIn: {
		method: "ado.pat",
		needsReconnect: false,
		grantedRights: null,
		needsConsent: false,
	},
	options: [],
	usedBy: { levels: [{ level: 1, unitCount: 1 }] },
};

let listReplies: Reply;
let listed: (typeof northwind)[];
let isInUse: boolean;
let deleteReplies: Promise<Reply>;
let asked: string[];

/** The old address holds the same connections and refuses the same delete, so a page that still asks it is caught by what it shows. */
const oldReplyOf = (method: string | undefined): Reply => {
	if (method === "delete") {
		return isInUse
			? { status: 409, body: STILL_IN_USE }
			: { status: 204, body: "" };
	}
	return {
		status: listReplies.status,
		body: listed.map((connection) => ({
			...connection,
			workTrackingSystem: "AzureDevOps",
			authenticationMethodKey: "ado.pat",
		})),
	};
};

const replyOf = ({ method, url = "", data }: InternalAxiosRequestConfig) => {
	if (url.startsWith(CONNECTIONS_ON_REST)) {
		asked.push(`${method} ${url}`);
		return oldReplyOf(method);
	}
	if (!url.endsWith("/graphql")) return { status: 200, body: [] };

	const { query, variables } = JSON.parse(data);
	if (/\bquery Terminology\b/.test(query)) {
		return { status: 200, body: { data: { terminology: [] } } };
	}
	if (/\bdeleteConnection\b/.test(query)) {
		asked.push(`delete connection ${JSON.stringify(variables)}`);
		return deleteReplies;
	}
	if (/\bquery Trackers\b/.test(query)) {
		return { status: 200, body: { data: { trackers: [] } } };
	}
	if (/\bquery AllowedCardFolders\b/.test(query)) {
		return { status: 200, body: { data: { allowedCardFolders: [] } } };
	}
	asked.push("list");
	return listReplies;
};

const theServerLists = (connections: (typeof northwind)[]) => {
	listed = connections;
	listReplies = { status: 200, body: { data: { connections } } };
};

const deletedOr = (refusal: unknown): Reply => ({
	status: 200,
	body: { data: { deleteConnection: { refusal } } },
});

const renderSettings = () =>
	render(
		<QueryClientProvider
			client={
				new QueryClient({ defaultOptions: { queries: { retry: false } } })
			}
		>
			<TerminologyProvider>
				<MemoryRouter>
					<ConnectionsSettings />
				</MemoryRouter>
			</TerminologyProvider>
		</QueryClientProvider>,
	);

const deleteNorthwind = async () => {
	fireEvent.click(await screen.findByTestId("delete-connection-button"));
	const dialog = await screen.findByRole("dialog", { name: "Confirm Delete" });
	const deleteButton = within(dialog).getByRole("button", { name: "Delete" });
	fireEvent.click(deleteButton);
	return { dialog, deleteButton };
};

beforeEach(() => {
	asked = [];
	isInUse = false;
	theServerLists([northwind]);
	server.mockReset();
	server.mockImplementation(async (config: InternalAxiosRequestConfig) => {
		const { status, body } = await replyOf(config);
		const response = {
			data: typeof body === "string" ? body : JSON.stringify(body),
			status,
			statusText: "",
			headers: { "content-type": "application/json" },
			config,
		};
		if (status < 400) return response;
		throw new AxiosError("refused", undefined, config, null, response);
	});
});

describe("Deleting a connection in Settings, up to the server", () => {
	it("keeps Delete busy until the server answers, then shows its sentence and keeps the connection", async () => {
		isInUse = true;
		let answer: (reply: Reply) => void = () => {};
		deleteReplies = new Promise((resolve) => {
			answer = resolve;
		});
		renderSettings();

		const { dialog, deleteButton } = await deleteNorthwind();

		await vi.waitFor(() =>
			expect(
				asked,
				"WHAT: the page did not ask the server to delete this connection over GraphQL. WHY: only that answer brings the reason to the dialog. HOW: delete through the connections module.",
			).toContain('delete connection {"id":2}'),
		);
		expect(
			deleteButton,
			"WHAT: Delete can be pressed again while the server has not answered. WHY: a second press sends a second delete. HOW: hold the button back until the answer is there.",
		).toBeDisabled();

		answer(deletedOr({ reason: "IN_USE", message: STILL_IN_USE }));

		expect(await within(dialog).findByText(STILL_IN_USE)).toBeVisible();
		expect(deleteButton).toBeEnabled();
		expect(
			// The open dialog hides the page behind it from the accessibility tree.
			screen.getByRole("link", { name: "Northwind ADO", hidden: true }),
		).toBeInTheDocument();
	});

	it("closes the dialog and reads the list again when the server deleted the connection", async () => {
		deleteReplies = Promise.resolve(deletedOr(null));
		renderSettings();
		await screen.findByText("Northwind ADO");
		theServerLists([]);

		await deleteNorthwind();

		expect(await screen.findByTestId("no-connections-alert")).toBeVisible();
		await vi.waitFor(() =>
			expect(screen.queryByRole("dialog")).not.toBeInTheDocument(),
		);
		expect(
			asked,
			"WHAT: the page asked for something else, or in another way. WHY: a list from before would still show the deleted connection. HOW: read, delete and read again through the connections module.",
		).toEqual(["list", 'delete connection {"id":2}', "list"]);
	});
});

describe("The connections in Settings could not be loaded", () => {
	it("says so and reads them again on Retry", async () => {
		listReplies = { status: 500, body: "Internal details" };
		renderSettings();

		expect(
			await screen.findByText("Could not load the Work Tracking Systems."),
		).toBeVisible();
		const retry = screen.getByRole("button", { name: "Retry" });
		theServerLists([northwind]);
		fireEvent.click(retry);

		expect(await screen.findByText("Northwind ADO")).toBeVisible();
		expect(retry).not.toBeInTheDocument();
	});
});
