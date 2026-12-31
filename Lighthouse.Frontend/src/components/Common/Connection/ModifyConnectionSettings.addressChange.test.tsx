import { screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router";
import { afterEach, describe, expect, it, vi } from "vitest";
import type { IConnectionValidationResult } from "../../../models/WorkTracking/ConnectionValidationResult";
import type { EnteredConnection } from "../../../models/WorkTracking/EnteredConnection";
import {
	type IAuthenticationMethod,
	WorkTrackingSystemConnection,
} from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import {
	type SecretState,
	SecretStates,
} from "../../../models/WorkTracking/WorkTrackingSystemOption";
import { ApiError } from "../../../services/Api/ApiError";
import { renderWithTerms } from "../../../tests/FieldTipsTestKit";
import { inSequence } from "../../../tests/inSequence";
import { createMockConnectionsApi } from "../../../tests/MockApiServiceProvider";
import ModifyConnectionSettings from "./ModifyConnectionSettings";

vi.mock("../../../hooks/useOAuthPopup", () => ({
	useOAuthPopup: () => ({
		openOAuthPopup: () => Promise.resolve({ status: "success" }),
	}),
}));

vi.mock("../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({
		licenseStatus: { canUsePremiumFeatures: true },
	}),
}));

const SIGNS_OUT =
	"Saving signs this connection out. Sign in again after saving.";

const LOADED = "https://loaded.example.com";
const ANOTHER = "https://another.example.com";

const aField = (key: string, displayName: string) => ({
	key,
	displayName,
	isSecret: false,
	isOptional: false,
});

const serviceNow: IAuthenticationMethod = {
	key: "servicenow.basic",
	displayName: "Username and Password",
	options: [
		{
			...aField("Instance Url", "ServiceNow Instance URL"),
			isAddress: true,
		},
		aField("Username", "Username"),
		{ ...aField("Password", "Password"), isSecret: true },
	],
};

const jiraOAuth: IAuthenticationMethod = {
	key: "jira.oauth",
	displayName: "Jira Cloud (OAuth)",
	options: [
		{ ...aField("Jira Url", "Jira URL"), isAddress: true },
		aField("oauth.clientId", "Client ID"),
		{ ...aField("oauth.clientSecret", "Client Secret"), isSecret: true },
	],
};

interface StoredConnection {
	method: IAuthenticationMethod;
	address: string;
	version: string;
	requiresReconnect?: boolean;
	secretState?: SecretState;
}

const valueShownFor = (
	{ isSecret, isAddress }: IAuthenticationMethod["options"][number],
	address: string,
) => {
	if (isSecret) {
		return "";
	}
	return isAddress ? address : "somebody";
};

/** What the server answers to a read: a new object each time, and never the stored secret. */
const readOf = ({
	method,
	address,
	version,
	requiresReconnect,
	secretState,
}: StoredConnection) =>
	new WorkTrackingSystemConnection({
		id: 7,
		name: "Payments",
		workTrackingSystem: method === serviceNow ? "ServiceNow" : "Jira",
		authenticationMethodKey: method.key,
		availableAuthenticationMethods: [method],
		options: method.options.map((option) => ({
			key: option.key,
			value: valueShownFor(option, address),
			isSecret: option.isSecret,
			isOptional: option.isOptional,
			secretState: option.isSecret ? secretState : null,
		})),
		concurrencyToken: version,
		requiresReconnect,
	});

const noOtherSystems = () => Promise.resolve([]);

/** Opens the page on a server that refuses a save naming another version than the one it holds. */
const openThePage = async (
	stored: StoredConnection,
	check: () => Promise<IConnectionValidationResult> = async () => ({
		isValid: true,
	}),
) => {
	const server = {
		stored,
		saved: [] as EnteredConnection[],
		refusal: null as ApiError | null,
	};
	const read = async () => readOf(server.stored);
	const save = (sent: EnteredConnection) => {
		if (server.refusal) {
			return Promise.reject(server.refusal);
		}
		if (
			sent.concurrencyToken !== undefined &&
			sent.concurrencyToken !== server.stored.version
		) {
			return Promise.reject(new ApiError(409, "Conflict"));
		}
		server.saved.push(sent);
		return Promise.resolve();
	};

	await renderWithTerms(
		<MemoryRouter>
			<ModifyConnectionSettings
				title="Update Connection"
				getSupportedSystems={noOtherSystems}
				getConnectionSettings={read}
				saveConnectionSettings={save}
				validateConnectionSettings={check}
			/>
		</MemoryRouter>,
		{},
		{
			connectionsApi: {
				...createMockConnectionsApi(),
				startSignIn: () => Promise.resolve("https://login.example.test"),
			},
		},
	);
	await screen.findByLabelText("Connection Name");
	return server;
};

const fillIn = async (label: string, value: string) => {
	const field = screen.getByLabelText(label);
	await userEvent.clear(field);
	await userEvent.click(field);
	await userEvent.paste(value);
};

const theSaveButton = () => screen.getByRole("button", { name: "Save" });

const pressSave = () => userEvent.click(theSaveButton());

describe("changing the address on the connection page", () => {
	afterEach(async () => {
		await waitFor(() =>
			expect(document.querySelector('[aria-busy="true"]')).toBeNull(),
		);
	});

	it('shows "The address changed. Enter the Password again." at the Password field and keeps Save disabled only while the address differs and no password is typed', async () => {
		await openThePage({ method: serviceNow, address: LOADED, version: "v1" });
		const thePassword = screen.getByLabelText("Password");
		const nothingIsAsked = () => {
			expect(thePassword).not.toHaveAccessibleDescription();
			expect(theSaveButton()).toBeEnabled();
		};
		const thePasswordIsAsked = () => {
			expect(thePassword).toHaveAccessibleDescription(
				"The address changed. Enter the Password again.",
			);
			expect(theSaveButton()).toBeDisabled();
		};
		expect(thePassword).toHaveValue("");
		nothingIsAsked();

		await fillIn("Connection Name", "Treasury");
		nothingIsAsked();

		await fillIn("ServiceNow Instance URL", ANOTHER);
		thePasswordIsAsked();

		await fillIn("Password", "typed");
		nothingIsAsked();

		await userEvent.clear(thePassword);
		thePasswordIsAsked();

		await fillIn("ServiceNow Instance URL", LOADED);
		nothingIsAsked();
	});

	it('says "The address changed. Enter the Password again." also at a stored password that can no longer be read', async () => {
		await openThePage({
			method: serviceNow,
			address: LOADED,
			version: "v1",
			secretState: SecretStates.Unreadable,
		});
		expect(screen.getByLabelText("Password")).toHaveAccessibleDescription(
			/cannot be read with the current encryption key/,
		);

		await fillIn("ServiceNow Instance URL", ANOTHER);

		expect(screen.getByLabelText("Password")).toHaveAccessibleDescription(
			"The address changed. Enter the Password again.",
		);
	});

	it("saves a changed address with its password and names the version that was first loaded", async () => {
		const server = await openThePage({
			method: serviceNow,
			address: LOADED,
			version: "v1",
		});
		await fillIn("ServiceNow Instance URL", ANOTHER);
		await fillIn("Password", "typed");

		await pressSave();

		await waitFor(() => expect(server.saved).toHaveLength(1));
		expect(server.saved[0]).toMatchObject({
			concurrencyToken: "v1",
			options: expect.arrayContaining([
				expect.objectContaining({ key: "Instance Url", value: ANOTHER }),
				expect.objectContaining({ key: "Password", value: "typed" }),
			]),
		});
	});

	it('of a connection that signs in with OAuth shows "Saving signs this connection out. Sign in again after saving.", asks for no secret and saves without a check first', async () => {
		const server = await openThePage(
			{ method: jiraOAuth, address: LOADED, version: "v1" },
			() =>
				Promise.reject(
					new ApiError(400, "The address changed. Sign in again."),
				),
		);
		const theAddress = screen.getByLabelText("Jira URL");
		expect(screen.queryByText(SIGNS_OUT)).not.toBeInTheDocument();
		expect(theAddress).not.toHaveAttribute("readonly");
		expect(theAddress).not.toHaveAccessibleDescription(/Locked/);

		await fillIn("Jira URL", ANOTHER);
		expect(screen.getByText(SIGNS_OUT)).toBeInTheDocument();
		expect(screen.queryByText(/Enter the .* again/)).not.toBeInTheDocument();
		await pressSave();

		await waitFor(() => expect(server.saved).toHaveLength(1));
		expect(server.saved[0]).toMatchObject({
			concurrencyToken: "v1",
			options: expect.arrayContaining([
				expect.objectContaining({ key: "Jira Url", value: ANOTHER }),
			]),
		});
	});

	it.each([
		[
			"a changed address with its password",
			serviceNow,
			[
				["ServiceNow Instance URL", ANOTHER],
				["Password", "typed"],
			],
		],
		[
			"a new name of a connection that signs in with OAuth",
			jiraOAuth,
			[["Connection Name", "Treasury"]],
		],
	])(
		"%s is still checked with the tracker, and a failed check saves nothing",
		async (_change, method, edits) => {
			const server = await openThePage(
				{ method, address: LOADED, version: "v1" },
				async () => ({ isValid: false, message: "Not reachable." }),
			);
			await inSequence(edits, ([label, value]) => fillIn(label, value));

			await pressSave();

			expect(await screen.findByText("Not reachable.")).toBeInTheDocument();
			expect(server.saved).toEqual([]);
		},
	);

	it('after someone else changed the connection, a save shows "This connection was changed by someone else since you opened it. Reload to get the latest values, then re-apply your change.", also when it was signed in again in between', async () => {
		const server = await openThePage({
			method: jiraOAuth,
			address: LOADED,
			version: "v1",
			requiresReconnect: true,
		});
		server.stored = { method: jiraOAuth, address: ANOTHER, version: "v2" };
		await userEvent.click(screen.getByRole("button", { name: "Reconnect" }));
		await waitFor(() =>
			expect(
				screen.queryByRole("button", { name: "Reconnect" }),
			).not.toBeInTheDocument(),
		);
		expect(screen.queryByText(SIGNS_OUT)).not.toBeInTheDocument();

		await fillIn("Jira URL", ANOTHER);
		expect(screen.getByText(SIGNS_OUT)).toBeInTheDocument();
		await pressSave();

		expect(
			await screen.findByText(
				"This connection was changed by someone else since you opened it. Reload to get the latest values, then re-apply your change.",
			),
		).toBeInTheDocument();
		expect(server.saved).toEqual([]);
	});

	it('a refused save shows "Enter the secret again to save this connection." and keeps what was typed', async () => {
		const server = await openThePage({
			method: serviceNow,
			address: LOADED,
			version: "v1",
		});
		server.refusal = new ApiError(
			400,
			"Enter the secret again to save this connection.",
		);
		await fillIn("Connection Name", "Treasury");
		await fillIn("ServiceNow Instance URL", ANOTHER);
		await fillIn("Password", "typed");

		await pressSave();

		expect(
			await screen.findByText(
				"Enter the secret again to save this connection.",
			),
		).toBeInTheDocument();
		expect(screen.getByLabelText("Connection Name")).toHaveValue("Treasury");
		expect(screen.getByLabelText("ServiceNow Instance URL")).toHaveValue(
			ANOTHER,
		);
		expect(screen.getByLabelText("Password")).toHaveValue("typed");
	});
});
