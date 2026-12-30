import { screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { AxiosError, type InternalAxiosRequestConfig } from "axios";
import { MemoryRouter, Route, Routes } from "react-router";
import { describe, expect, it, vi } from "vitest";
import { ConnectionsApi } from "../../../modules/connections/ConnectionsApi";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { WorkTrackingSystemService } from "../../../services/Api/WorkTrackingSystemService";
import { createMockApiServiceContext } from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import EditConnectionPage from "./EditConnection";

// Stands in for the server at the last step before the network, so the question and the handling of a failure are the real ones.
const server = await vi.hoisted(async () => {
	const { default: realAxios } = await import("axios");
	const answer = vi.fn();
	realAxios.defaults.adapter = answer;
	return answer;
});

vi.mock("../../../hooks/useRbacGate", () => ({
	useRbacGate: () => ({ allowed: true, isLoading: false }),
}));

vi.mock("../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({
		licenseStatus: { canUsePremiumFeatures: true },
	}),
}));

const theUrl = { key: "Url", isSecret: false, isOptional: false };

const signInMethods = [
	{
		key: "servicenow.basic",
		displayName: "Username and Password",
		isPremium: false,
		options: [{ ...theUrl, displayName: "Address", isAddress: true }],
	},
];

const theTrackers = [
	{
		tracker: "SERVICE_NOW",
		name: "New ServiceNow Connection",
		highestPlace: 1,
		signInMethods,
		options: [{ ...theUrl, value: "" }],
	},
];

const theConnection = {
	id: 7,
	name: "Checkout",
	tracker: "SERVICE_NOW",
	version: "5f0c1e52-6b0e-4d7e-9a53-0a4c7d1f2b11",
	highestPlace: 1,
	signIn: {
		method: "servicenow.basic",
		grantedRights: null,
		needsReconnect: false,
		needsConsent: false,
	},
	options: [{ ...theUrl, value: "https://x.test", secretState: null }],
	usedBy: { leafUnits: 0, upperUnits: 0 },
};

/** The same two answers as REST gives them, for as long as a page still asks there. */
const overRest = (asksForTrackers: boolean, isMissing: boolean) => {
	const inRestWords = {
		workTrackingSystem: "ServiceNow",
		authenticationMethodKey: "servicenow.basic",
		availableAuthenticationMethods: signInMethods,
	};
	if (asksForTrackers) {
		return [{ ...theTrackers[0], ...inRestWords, id: 0 }];
	}
	return isMissing ? [] : [{ ...theConnection, ...inRestWords }];
};

type Answer = "arrives" | "fails" | "names nothing";

const whatIsAskedFor = ({ url = "", data }: InternalAxiosRequestConfig) => {
	if (!url.endsWith("/graphql")) {
		const trackers = url.endsWith("/supported");
		return { isGraphQl: false, trackers, connection: !trackers };
	}
	const { query } = JSON.parse(data);
	return {
		isGraphQl: true,
		trackers: /\btrackers\b/.test(query),
		connection: /\bconnection\s*\(/.test(query),
	};
};

const overGraphQl = (isMissing: boolean) =>
	isMissing
		? {
				data: { trackers: theTrackers, connection: null },
				errors: [{ message: "Not found.", extensions: { code: "not-found" } }],
			}
		: { data: { trackers: theTrackers, connection: theConnection } };

const answered = (body: unknown, config: InternalAxiosRequestConfig) =>
	Promise.resolve({
		data: JSON.stringify(body),
		status: 200,
		statusText: "",
		headers: { "content-type": "application/json" },
		config,
	});

/** Answers the two questions of the page, asked alone or together. */
const givenTheServer = (trackers: Answer, connection: Answer) =>
	server.mockImplementation((config: InternalAxiosRequestConfig) => {
		const asked = whatIsAskedFor(config);
		const answers = [
			asked.trackers && trackers,
			asked.connection && connection,
		];
		if (answers.includes("fails")) {
			return Promise.reject(
				new AxiosError("Network Error", "ERR_NETWORK", config),
			);
		}
		const isMissing = answers.includes("names nothing");
		return answered(
			asked.isGraphQl
				? overGraphQl(isMissing)
				: overRest(asked.trackers, isMissing),
			config,
		);
	});

const passed = {
	code: "valid",
	message: "Connection validated successfully.",
	technicalDetails: null,
	field: null,
};

/** The page loads, a check ends with the verdict and a save with the refusal. Notes what the form asked for. */
const givenAServerThatRefuses = ({
	verdict = passed,
	refusal = null,
}: {
	verdict?: Record<string, string | null>;
	refusal?: { reason: string; message: string } | null;
}) => {
	const changes: string[] = [];
	givenTheServer("arrives", "arrives");
	const theReads = server.getMockImplementation();
	server.mockImplementation((config: InternalAxiosRequestConfig) => {
		const change = /\b(checkConnection|editConnection)\b/.exec(
			String(config.data),
		)?.[1];
		if (change === undefined) {
			return theReads?.(config);
		}
		changes.push(change);
		const answer =
			change === "checkConnection" ? verdict : { connection: null, refusal };
		return answered({ data: { [change]: answer } }, config);
	});
	return changes;
};

const whenTheConnectionIsOpened = () =>
	renderWithQueryClient(
		<ApiServiceContext.Provider
			value={createMockApiServiceContext({
				connectionsApi: new ConnectionsApi(),
				workTrackingSystemService: new WorkTrackingSystemService(),
			})}
		>
			<MemoryRouter initialEntries={["/connections/7"]}>
				<Routes>
					<Route path="/connections/:id" element={<EditConnectionPage />} />
				</Routes>
			</MemoryRouter>
		</ApiServiceContext.Provider>,
	);

const FORM_FAILED = "The connection form couldn't be loaded.";
const ANY_FAILURE =
	/^(The connection form couldn't be loaded|Could not load this connection)\.$/;

const expectNoForm = () =>
	expect(screen.queryByLabelText("Connection Name")).not.toBeInTheDocument();

describe("Editing a connection that cannot be shown", () => {
	it("says that the form could not be loaded when only the trackers fail, and Retry brings the form", async () => {
		givenTheServer("fails", "arrives");
		whenTheConnectionIsOpened();
		await screen.findByText(FORM_FAILED);
		expectNoForm();

		givenTheServer("arrives", "arrives");
		await userEvent.click(screen.getByRole("button", { name: "Retry" }));

		expect(await screen.findByLabelText("Connection Name")).toHaveValue(
			"Checkout",
		);
		expect(screen.queryByText(FORM_FAILED)).not.toBeInTheDocument();
	});

	it("says it once when both fail, and shows no empty form while only the connection is back", async () => {
		givenTheServer("fails", "fails");
		whenTheConnectionIsOpened();
		expect(await screen.findAllByText(ANY_FAILURE)).toHaveLength(1);
		expectNoForm();

		givenTheServer("fails", "arrives");
		await userEvent.click(
			screen.getByRole("button", { name: /^(Retry|Try again)$/ }),
		);
		await screen.findByText(FORM_FAILED);
		expectNoForm();

		givenTheServer("arrives", "arrives");
		await userEvent.click(screen.getByRole("button", { name: "Retry" }));

		expect(await screen.findByLabelText("Connection Name")).toHaveValue(
			"Checkout",
		);
	});

	it("says that a connection no longer exists and offers the way back instead of the form for a new one", async () => {
		givenTheServer("arrives", "names nothing");

		whenTheConnectionIsOpened();

		await screen.findByText("This connection no longer exists.");
		expectNoForm();
		for (const wayBack of screen.getAllByRole("link", { name: /^Back to / })) {
			expect(wayBack).toHaveAttribute("href", "/settings/system/connections");
		}
	});
});

const whenItIsSaved = async () => {
	whenTheConnectionIsOpened();
	await screen.findByLabelText("Connection Name");
	await userEvent.click(screen.getByRole("button", { name: /^Save$/ }));
};

describe("Saving a connection that is refused", () => {
	it("shows the tracker's own words and details and saves nothing when the check is refused", async () => {
		const changes = givenAServerThatRefuses({
			verdict: {
				code: "servicenow_login_refused",
				message: "ServiceNow did not accept the password.",
				technicalDetails: "HTTP 401 from the user table",
				field: "Password",
			},
		});

		await whenItIsSaved();

		await screen.findByText("ServiceNow did not accept the password.");
		expect(screen.getByText("HTTP 401 from the user table")).toBeVisible();
		expect(changes).toEqual(["checkConnection"]);
		expect(screen.getByLabelText("Connection Name")).toHaveValue("Checkout");
	});

	it.each([
		[
			"SECRET_NEEDED",
			"Enter the secret again to save this connection.",
			"Enter the secret again to save this connection.",
		],
		[
			"CHANGED_MEANWHILE",
			"Someone else has saved this connection.",
			"This connection was changed by someone else since you opened it. Reload to get the latest values, then re-apply your change.",
		],
	])(
		"stays open and says why when the save is refused with %s",
		async (reason, message, shown) => {
			const changes = givenAServerThatRefuses({ refusal: { reason, message } });

			await whenItIsSaved();

			await screen.findByText(shown);
			expect(changes).toEqual(["checkConnection", "editConnection"]);
			expect(screen.getByLabelText("Connection Name")).toHaveValue("Checkout");
		},
	);
});
