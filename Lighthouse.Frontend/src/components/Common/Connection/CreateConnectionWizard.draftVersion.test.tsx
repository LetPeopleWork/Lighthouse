import { screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import type { InternalAxiosRequestConfig } from "axios";
import { MemoryRouter, Route, Routes } from "react-router";
import { expect, it, vi } from "vitest";
import { ConnectionsApi } from "../../../modules/connections/ConnectionsApi";
import EditConnectionPage from "../../../pages/Connections/Edit/EditConnection";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { UsageDataEventName } from "../../../services/Api/UsageDataEventName";
import { WorkTrackingSystemService } from "../../../services/Api/WorkTrackingSystemService";
import { createMockApiServiceContext } from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";

// Stands in for the server at the last step before the network, so the questions are the real ones.
const server = await vi.hoisted(async () => {
	const { default: realAxios } = await import("axios");
	const answer = vi.fn();
	realAxios.defaults.adapter = answer;
	return answer;
});

const reportUsage = vi.hoisted(() => vi.fn());

vi.mock("../../../services/UsageData/usageDataReporter", async (original) => ({
	...(await original()),
	useUsageDataReporter: () => reportUsage,
}));

vi.mock("../../../hooks/useRbacGate", () => ({
	useRbacGate: () => ({ allowed: true, isLoading: false }),
}));

vi.mock("../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({
		licenseStatus: { canUsePremiumFeatures: true },
	}),
}));

vi.mock("../../../hooks/useOAuthPopup", () => ({
	useOAuthPopup: () => ({
		openOAuthPopup: () => Promise.resolve({ status: "success" }),
	}),
}));

const VERSIONS = [
	"11111111-1111-4111-8111-111111111111",
	"22222222-2222-4222-8222-222222222222",
	"33333333-3333-4333-8333-333333333333",
];

const theUrl = { key: "Url", isSecret: false, isOptional: false };

// A tracker without a step for item types, so that nothing but the sign-ins and Create saves.
const theTracker = {
	tracker: "LINEAR",
	name: "New Linear Connection",
	highestPlace: 2,
	signInMethods: [
		{
			key: "linear.oauth",
			displayName: "Sign in",
			isPremium: true,
			options: [{ ...theUrl, displayName: "Address", isAddress: true }],
		},
	],
	options: [{ ...theUrl, value: "" }],
};

const theDraft = (version: string) => ({
	id: 9,
	name: "New Linear Connection",
	tracker: "LINEAR",
	version,
	highestPlace: 2,
	signIn: {
		method: "linear.oauth",
		grantedRights: null,
		needsReconnect: false,
		needsConsent: false,
	},
	options: [{ ...theUrl, value: "https://x.test", secretState: null }],
	usedBy: { leafUnits: 0, upperUnits: 0 },
});

/** The same answers as REST gives them, for as long as the form still saves there. */
const overRest = (url = "") =>
	url.endsWith("/supported")
		? [
				{
					...theTracker,
					id: 0,
					workTrackingSystem: "Linear",
					availableAuthenticationMethods: theTracker.signInMethods,
				},
			]
		: { ...theDraft(VERSIONS[0]), workTrackingSystem: "Linear" };

/** Answers every save with a new version and notes which version the save named. */
const givenAServerThatChangesTheVersionWithEverySave = () => {
	const saves: string[] = [];
	const savedBy = (change: string, note: string) => {
		saves.push(note);
		return {
			[change]: {
				connection: theDraft(VERSIONS[saves.length - 1]),
				refusal: null,
			},
		};
	};
	const overGraphQl = (question: string) => {
		const { query } = JSON.parse(question);
		if (/\bcreateConnection\b/.test(query)) {
			return savedBy("createConnection", "created");
		}
		if (/\beditConnection\b/.test(query)) {
			const named = /"version":"([^"]*)"/.exec(question)?.[1];
			return savedBy("editConnection", `edited from version ${named}`);
		}
		return { trackers: [theTracker] };
	};
	server.mockImplementation(async (config: InternalAxiosRequestConfig) => ({
		data: JSON.stringify(
			config.url?.endsWith("/graphql")
				? { data: overGraphQl(config.data) }
				: overRest(config.url),
		),
		status: 200,
		statusText: "",
		headers: { "content-type": "application/json" },
		config,
	}));
	return saves;
};

const openTheFormForANewConnection = () =>
	renderWithQueryClient(
		<ApiServiceContext.Provider
			value={createMockApiServiceContext({
				connectionsApi: new ConnectionsApi(),
				workTrackingSystemService: new WorkTrackingSystemService(),
				oauthService: {
					initiateConnect: () =>
						Promise.resolve({ authorizationUrl: "https://login.example.test" }),
					disconnect: () => Promise.resolve(),
				},
			})}
		>
			<MemoryRouter initialEntries={["/connections/new"]}>
				<Routes>
					<Route path="/connections/new" element={<EditConnectionPage />} />
					<Route path="*" element={<p>Back in the list</p>} />
				</Routes>
			</MemoryRouter>
		</ApiServiceContext.Provider>,
	);

const signIn = async () => {
	await userEvent.click(screen.getByRole("button", { name: "Next" }));
	await screen.findByLabelText("Connection Name");
};

it("saves a new connection again from the version it was given last, and counts it as connected once", async () => {
	const saves = givenAServerThatChangesTheVersionWithEverySave();
	openTheFormForANewConnection();
	await userEvent.click(
		await screen.findByRole("button", { name: "New Linear Connection" }),
	);
	await userEvent.type(screen.getByLabelText("Address"), "https://x.test");
	await signIn();
	await userEvent.click(screen.getByRole("button", { name: "Back" }));

	await signIn();
	await userEvent.click(screen.getByRole("button", { name: "Create" }));

	expect(await screen.findByText("Back in the list")).toBeInTheDocument();
	expect(
		saves,
		"WHAT: the saves did not each name the version the save before answered. WHY: a save from an older version is refused as if someone else had changed the connection. HOW: keep the version of every answer, the first and each later one.",
	).toEqual([
		"created",
		`edited from version ${VERSIONS[0]}`,
		`edited from version ${VERSIONS[1]}`,
	]);
	expect(reportUsage.mock.calls).toEqual([
		[
			expect.objectContaining({
				name: UsageDataEventName.WorkTrackingSystemConnected,
			}),
		],
	]);
});
