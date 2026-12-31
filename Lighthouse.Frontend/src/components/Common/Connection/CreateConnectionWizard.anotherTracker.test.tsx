import { screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router";
import { expect, it, vi } from "vitest";
import type { EnteredConnection } from "../../../models/WorkTracking/EnteredConnection";
import {
	WorkTrackingSystemConnection,
	type WorkTrackingSystemType,
} from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import { ApiError } from "../../../services/Api/ApiError";
import { renderWithTerms } from "../../../tests/FieldTipsTestKit";
import { createMockConnectionsApi } from "../../../tests/MockApiServiceProvider";
import CreateConnectionWizard from "./CreateConnectionWizard";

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

const aTrackerWithOAuth = (
	name: string,
	workTrackingSystem: WorkTrackingSystemType,
) =>
	new WorkTrackingSystemConnection({
		id: 0,
		name,
		workTrackingSystem,
		options: [],
		availableAuthenticationMethods: [
			{
				key: `${workTrackingSystem}.oauth`,
				displayName: "OAuth",
				options: [
					{
						key: "Url",
						displayName: "Address",
						isSecret: false,
						isOptional: false,
						isAddress: true,
					},
				],
			},
		],
	});

const openTheWizard = async () => {
	const stored = new Map<number, string>();
	let created = 0;
	/** Like the server: a stored connection never becomes one of another tracker. */
	const saveConnection = (sent: EnteredConnection) => {
		const id = sent.id || ++created;
		if (
			(stored.get(id) ?? sent.workTrackingSystem) !== sent.workTrackingSystem
		) {
			return Promise.reject(
				new ApiError(400, "Enter the secret again to save this connection."),
			);
		}
		stored.set(id, sent.workTrackingSystem);
		return Promise.resolve({ id, concurrencyToken: `v${created}` });
	};
	/** The answer never arrives, as on a slow connection. */
	const deleteConnection = (id: number) => {
		stored.delete(id);
		return new Promise<void>(() => {});
	};
	const systems = [
		aTrackerWithOAuth("Azure DevOps", "AzureDevOps"),
		aTrackerWithOAuth("Jira", "Jira"),
	];

	await renderWithTerms(
		<MemoryRouter>
			<CreateConnectionWizard
				trackers={{ status: "ready", trackers: systems }}
				validateConnection={() => Promise.resolve({ isValid: true })}
				saveConnection={saveConnection}
				onDraftDeleted={vi.fn()}
				onCancel={vi.fn()}
			/>
		</MemoryRouter>,
		{},
		{
			oauthService: {
				initiateConnect: () =>
					Promise.resolve({ authorizationUrl: "https://login.example.test" }),
				disconnect: () => Promise.resolve(),
			},
			connectionsApi: {
				...createMockConnectionsApi(),
				deleteConnection,
			},
		},
	);
	return stored;
};

const signInTo = async (tracker: string) => {
	await userEvent.click(await screen.findByRole("button", { name: tracker }));
	await userEvent.type(screen.getByLabelText("Address"), "https://x.test");
	await userEvent.click(screen.getByRole("button", { name: "Next" }));
	await waitFor(() =>
		expect(screen.queryByLabelText("Address")).not.toBeInTheDocument(),
	);
};

const goBackToTheFirstStep = async () => {
	await userEvent.click(screen.getByRole("button", { name: "Back" }));
	await userEvent.click(screen.getByRole("button", { name: "Back" }));
};

it.each([
	["another tracker is picked starts a new connection", "Jira", [[2, "Jira"]]],
	[
		"the same tracker is picked again keeps the connection",
		"Azure DevOps",
		[[1, "AzureDevOps"]],
	],
])(
	"signing in with OAuth, going back to the first step and signing in after %s, and only that one is left",
	async (_choice, tracker, left) => {
		const stored = await openTheWizard();
		await signInTo("Azure DevOps");
		await goBackToTheFirstStep();

		await signInTo(tracker);

		expect([...stored]).toEqual(left);
	},
);
