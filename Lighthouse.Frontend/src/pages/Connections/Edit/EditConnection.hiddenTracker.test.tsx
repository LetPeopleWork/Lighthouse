import { screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import type { InternalAxiosRequestConfig } from "axios";
import { MemoryRouter, Route, Routes } from "react-router";
import { beforeEach, expect, it, vi } from "vitest";
import { ConnectionsApi } from "../../../modules/connections/ConnectionsApi";
import { renderWithTerms } from "../../../tests/FieldTipsTestKit";
import EditConnectionPage from "./EditConnection";

// Stands in for the server at the last step before the network, so what the page asks for and sends is the real question.
const server = await vi.hoisted(async () => {
	const { default: realAxios } = await import("axios");
	const answer = vi.fn();
	realAxios.defaults.adapter = answer;
	return answer;
});

vi.mock("../../../hooks/useRbacGate", () => ({
	useRbacGate: () => ({ allowed: true, isLoading: false }),
}));

const field = (key: string, displayName: string, isSecret = false) => ({
	key,
	displayName,
	isSecret,
	isOptional: key === "branch",
	isAddress: key === "address",
});

const theWaysIn = [
	{
		key: "open",
		displayName: "HTTPS, no sign-in",
		isPremium: false,
		options: [
			field("address", "Repository URL"),
			field("branch", "Branch (optional)"),
		],
	},
	{
		key: "token",
		displayName: "HTTPS with access token",
		isPremium: false,
		options: [
			field("address", "Repository URL"),
			field("branch", "Branch (optional)"),
			field("token", "Access token", true),
		],
	},
];

const theAnswers: Record<string, unknown> = {
	Trackers: { trackers: [] },
	Connection: {
		connection: {
			id: 7,
			name: "Lighthouse backlog",
			tracker: "KANBAN_AS_CODE",
			version: "v1",
			signIn: {
				method: "token",
				grantedRights: null,
				needsReconnect: false,
				needsConsent: false,
				methods: theWaysIn,
			},
			options: [
				{
					key: "address",
					value: "https://git.example.test/backlog",
					isOptional: false,
					secretState: null,
				},
				{ key: "branch", value: "", isOptional: true, secretState: null },
				{
					key: "token",
					value: null,
					isOptional: false,
					secretState: "STORED",
				},
			],
		},
	},
	CheckConnection: {
		checkConnection: {
			code: "valid",
			message: "",
			technicalDetails: null,
			field: null,
		},
	},
	EditConnection: {
		editConnection: { connection: { id: 7, version: "v2" }, refusal: null },
	},
};

const askedOf = (config: InternalAxiosRequestConfig) =>
	JSON.parse(config.data ?? "{}");

const sentWith = (operation: string) =>
	server.mock.calls
		.map(([config]) => askedOf(config))
		.find(({ operationName }) => operationName === operation)?.variables;

beforeEach(() => {
	server.mockReset();
	server.mockImplementation((config: InternalAxiosRequestConfig) =>
		Promise.resolve({
			data: JSON.stringify({
				data: theAnswers[askedOf(config).operationName] ?? {},
			}),
			status: 200,
			statusText: "",
			headers: { "content-type": "application/json" },
			config,
		}),
	);
});

it("still shows and saves a stored connection when the server no longer offers its tracker", async () => {
	const user = userEvent.setup();
	await renderWithTerms(
		<MemoryRouter initialEntries={["/connections/edit/7"]}>
			<Routes>
				<Route path="/connections/edit/:id" element={<EditConnectionPage />} />
				<Route path="*" element={<p>The list</p>} />
			</Routes>
		</MemoryRouter>,
		{},
		{ connectionsApi: new ConnectionsApi() },
	);
	await screen.findByDisplayValue("Lighthouse backlog");

	expect(screen.getByRole("combobox", { name: "Access" })).toHaveTextContent(
		"HTTPS with access token",
	);
	expect(screen.getByLabelText("Repository URL")).toHaveValue(
		"https://git.example.test/backlog",
	);
	expect(screen.getByLabelText("Access token")).toHaveValue("");

	await user.type(screen.getByLabelText("Branch (optional)"), "kanban");
	await user.click(screen.getByRole("button", { name: "Save" }));

	await waitFor(() => expect(screen.getByText("The list")).toBeVisible());
	expect(sentWith("EditConnection")).toEqual({
		id: 7,
		edit: {
			name: "Lighthouse backlog",
			signInMethod: "token",
			version: "v1",
			options: [
				{
					key: "address",
					value: "https://git.example.test/backlog",
					isSecret: false,
					isOptional: false,
				},
				{ key: "branch", value: "kanban", isSecret: false, isOptional: true },
				{ key: "token", value: "", isSecret: true, isOptional: false },
			],
		},
	});
});
