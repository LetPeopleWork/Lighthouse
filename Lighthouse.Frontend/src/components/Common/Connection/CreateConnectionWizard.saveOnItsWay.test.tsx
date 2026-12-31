import { act, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router";
import { beforeEach, expect, it, vi } from "vitest";
import type { IConnectionValidationResult } from "../../../models/WorkTracking/ConnectionValidationResult";
import type { SavedConnection } from "../../../models/WorkTracking/EnteredConnection";
import type { TrackerTemplate } from "../../../models/WorkTracking/TrackerTemplate";
import { ApiError } from "../../../services/Api/ApiError";
import { renderWithTerms } from "../../../tests/FieldTipsTestKit";
import { inSequence } from "../../../tests/inSequence";
import { createMockConnectionsApi } from "../../../tests/MockApiServiceProvider";
import CreateConnectionWizard from "./CreateConnectionWizard";

const popup = vi.hoisted(() => vi.fn());

vi.mock("../../../hooks/useOAuthPopup", () => ({
	useOAuthPopup: () => ({ openOAuthPopup: popup }),
}));

vi.mock("../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({
		licenseStatus: { canUsePremiumFeatures: true },
	}),
}));

beforeEach(() => {
	popup.mockReset();
	popup.mockResolvedValue({ status: "success" });
});

const aTracker = (
	name: string,
	workTrackingSystem: TrackerTemplate["workTrackingSystem"],
	signIn: string,
): TrackerTemplate => ({
	name,
	workTrackingSystem,
	options: [],
	availableAuthenticationMethods: [
		{
			key: signIn,
			displayName: signIn,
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

const withAToken = [aTracker("Linear", "Linear", "linear.apikey")];
const withASignIn = [aTracker("Linear", "Linear", "linear.oauth")];

/** A question to the server that is answered when the test says so. */
const onItsWay = <Answer,>() => {
	const waiting: ((answer: Answer | Promise<Answer>) => void)[] = [];
	const ask = vi.fn(
		() => new Promise<Answer>((resolve) => waiting.push(resolve)),
	);
	return {
		ask,
		answers: (question: number, answer: Answer | Promise<Answer>) =>
			act(async () => waiting[question](answer)),
	};
};

const theStored: SavedConnection = { id: 9, concurrencyToken: "v1" };

const openTheWizard = (
	trackers: TrackerTemplate[],
	server: {
		check?: () => Promise<IConnectionValidationResult>;
		save?: () => Promise<SavedConnection>;
		askWhereToSignIn?: () => Promise<{ authorizationUrl: string }>;
		deleteDraft?: () => Promise<void>;
	},
) =>
	renderWithTerms(
		<MemoryRouter>
			<CreateConnectionWizard
				trackers={{ status: "ready", trackers }}
				validateConnection={
					server.check ?? (() => Promise.resolve({ isValid: true }))
				}
				saveConnection={server.save ?? (() => Promise.resolve(theStored))}
				onDraftDeleted={vi.fn()}
				onCancel={vi.fn()}
			/>
		</MemoryRouter>,
		{},
		{
			oauthService: {
				initiateConnect:
					server.askWhereToSignIn ??
					(() =>
						Promise.resolve({
							authorizationUrl: "https://login.example.test",
						})),
				disconnect: () => Promise.resolve(),
			},
			connectionsApi: {
				...createMockConnectionsApi(),
				deleteConnection: server.deleteDraft ?? (() => Promise.resolve()),
			},
		},
	);

const button = (name: string) => screen.getByRole("button", { name });
const press = (name: string) => userEvent.click(button(name));

const fillIn = async () => {
	await userEvent.click(await screen.findByRole("button", { name: "Linear" }));
	await userEvent.type(screen.getByLabelText("Address"), "https://x.test");
};

it("cannot be left for another step or tracker while Create is on its way, and can again once it is refused", async () => {
	const save = onItsWay<SavedConnection>();
	await openTheWizard(withAToken, { save: save.ask });
	await fillIn();
	await press("Next");
	await userEvent.click(await screen.findByRole("button", { name: "Create" }));

	expect(
		button("Back"),
		"WHAT: Back can be pressed while a new connection is being stored. WHY: with another tracker chosen meanwhile, the next Create changes the first connection instead of creating one. HOW: disable Back until the save is answered.",
	).toBeDisabled();
	expect(button("Cancel")).toBeDisabled();

	await save.answers(0, Promise.reject(new ApiError(400, "Name taken.")));

	expect(button("Back")).toBeEnabled();
	expect(button("Cancel")).toBeEnabled();
});

it("cannot be left or started twice while the connection is stored before a sign-in, also when something is typed meanwhile", async () => {
	const save = onItsWay<SavedConnection>();
	const deleteDraft = vi.fn(() => Promise.resolve());
	await openTheWizard(withASignIn, { save: save.ask, deleteDraft });
	await fillIn();
	await press("Next");

	expect(button("Back")).toBeDisabled();
	expect(button("Cancel")).toBeDisabled();

	await userEvent.type(screen.getByLabelText("Address"), "/eu");

	expect(button("Validating...")).toBeDisabled();

	await save.answers(0, theStored);

	expect(
		deleteDraft,
		"WHAT: the connection stored with the address from before is not deleted. WHY: the person has typed another address, and the next sign-in creates a new connection. HOW: delete it once the save is answered.",
	).toHaveBeenCalledExactlyOnceWith(theStored.id);
	expect(button("Next")).toBeEnabled();
	expect(popup).not.toHaveBeenCalled();
});

it("offers Next again after going back during a check, and the answer of that check does not end the next one", async () => {
	const check = onItsWay<IConnectionValidationResult>();
	await openTheWizard(withAToken, { check: check.ask });
	await fillIn();
	await press("Next");
	await press("Back");
	await fillIn();

	await press("Next");
	await check.answers(0, { isValid: true });

	expect(check.ask).toHaveBeenCalledTimes(2);
	expect(button("Validating...")).toBeDisabled();
});

it("opens no sign-in window for a person who went back before it was known where to sign in", async () => {
	const whereToSignIn = onItsWay<{ authorizationUrl: string }>();
	await openTheWizard(withASignIn, { askWhereToSignIn: whereToSignIn.ask });
	await fillIn();
	await press("Next");
	await press("Back");

	await whereToSignIn.answers(0, {
		authorizationUrl: "https://login.example.test",
	});

	expect(popup).not.toHaveBeenCalled();
});

it.each([
	["a check that fails", withAToken, "check"],
	["the address to sign in at, which fails", withASignIn, "whereToSignIn"],
	["the sign-in window, which ends well", withASignIn, "window"],
] as const)(
	"stays on the step the person went back to, without a message, once %s is answered",
	async (_what, trackers, late) => {
		const check = onItsWay<IConnectionValidationResult>();
		const whereToSignIn = onItsWay<{ authorizationUrl: string }>();
		const signInWindow = onItsWay<{ status: string }>();
		popup.mockImplementation(signInWindow.ask);
		await openTheWizard(trackers, {
			check: check.ask,
			askWhereToSignIn:
				late === "whereToSignIn" ? whereToSignIn.ask : undefined,
		});
		await fillIn();
		await press("Next");
		await press("Back");

		const failure = () => Promise.reject(new ApiError(502, "No answer."));
		if (late === "check") {
			await check.answers(0, failure());
		} else if (late === "whereToSignIn") {
			await whereToSignIn.answers(0, failure());
		} else {
			await signInWindow.answers(0, { status: "success" });
		}

		expect(button("Linear")).toBeEnabled();
		expect(screen.queryByText("No answer.")).not.toBeInTheDocument();
	},
);

it("offers Next again once a check was refused", async () => {
	const check = onItsWay<IConnectionValidationResult>();
	await openTheWizard(withAToken, { check: check.ask });
	await fillIn();
	await press("Next");

	await check.answers(0, { isValid: false, message: "Wrong token." });

	expect(screen.getByText("Wrong token.")).toBeInTheDocument();
	expect(button("Next")).toBeEnabled();
});

it("starts no second sign-in while the window of the first one is still open", async () => {
	popup.mockReturnValue(new Promise(() => {}));
	await openTheWizard(withASignIn, {});
	await fillIn();
	await press("Next");
	await press("Back");

	await fillIn();

	expect(button("Validating...")).toBeDisabled();
	expect(popup).toHaveBeenCalledTimes(1);
});

it.each([
	["nothing can be created", [], "Create"],
	["no tracker can be chosen", ["Back", "Back"], "Linear"],
])(
	"while Cancel deletes the connection stored for the sign-in, %s",
	async (_what, goingBack, whatIsClosed) => {
		const deletion = onItsWay<void>();
		await openTheWizard(withASignIn, { deleteDraft: deletion.ask });
		await fillIn();
		await press("Next");
		await screen.findByLabelText("Connection Name");
		await inSequence(goingBack, press);

		await press("Cancel");

		expect(button(whatIsClosed)).toBeDisabled();
	},
);
