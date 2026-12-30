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
		return Promise.resolve({
			data: JSON.stringify(
				asked.isGraphQl
					? overGraphQl(isMissing)
					: overRest(asked.trackers, isMissing),
			),
			status: 200,
			statusText: "",
			headers: { "content-type": "application/json" },
			config,
		});
	});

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
