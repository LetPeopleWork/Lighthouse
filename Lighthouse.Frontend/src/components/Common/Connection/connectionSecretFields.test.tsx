import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router";
import { expect, it, vi } from "vitest";
import { WorkTrackingSystemConnection } from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import { renderWithTerms } from "../../../tests/FieldTipsTestKit";
import ConnectionAuthSection from "./ConnectionAuthSection";
import CreateConnectionWizard from "./CreateConnectionWizard";
import { judgeConnectionForm } from "./connectionFormRules";

const BASIC = {
	key: "basic",
	displayName: "Basic",
	options: [
		{
			key: "Username",
			displayName: "Username",
			isSecret: false,
			isOptional: false,
		},
		{
			key: "Password",
			displayName: "Password",
			isSecret: true,
			isOptional: false,
		},
		{
			key: "Branch",
			displayName: "Branch",
			isSecret: false,
			isOptional: true,
		},
	],
};
const TYPED = BASIC.options.map(({ key, isSecret, isOptional }) => ({
	key,
	isSecret,
	isOptional,
	value: "typed",
}));

const expectOnlyThePasswordToBeHidden = () => {
	expect(screen.getByLabelText("Password")).toHaveAttribute("type", "password");
	expect(screen.getByLabelText("Username")).toHaveAttribute("type", "text");
};

const expectTheBranchToSayWhatEmptyMeans = () =>
	expect(screen.getByLabelText("Branch")).toHaveAttribute(
		"placeholder",
		"default branch",
	);

it("on the connection page a password is hidden, no other field is, and an empty branch says what it stands for", () => {
	render(
		<ConnectionAuthSection
			title="Authentication"
			authOptions={TYPED}
			selectedAuthMethod={BASIC}
			keepsStoredSecrets={false}
			lockOAuthField={false}
			onOptionChange={vi.fn()}
		/>,
	);

	expectOnlyThePasswordToBeHidden();
	expectTheBranchToSayWhatEmptyMeans();
});

it("in the create wizard a password is hidden, no other field is, and an empty branch says what it stands for", async () => {
	const system = new WorkTrackingSystemConnection({
		id: 0,
		name: "ServiceNow",
		workTrackingSystem: "ServiceNow",
		options: [],
		availableAuthenticationMethods: [BASIC],
	});
	await renderWithTerms(
		<MemoryRouter>
			<CreateConnectionWizard
				trackers={{ status: "ready", trackers: [system] }}
				validateConnection={vi.fn()}
				saveConnection={vi.fn()}
				onDraftDeleted={vi.fn()}
				onCancel={vi.fn()}
			/>
		</MemoryRouter>,
		{},
	);
	await userEvent.click(
		await screen.findByRole("button", { name: "ServiceNow" }),
	);

	expectOnlyThePasswordToBeHidden();
	expectTheBranchToSayWhatEmptyMeans();
});

it.each([
	["", false],
	["Payments", true],
])("a connection named '%s' can be saved: %s", (name, canSave) => {
	expect(
		judgeConnectionForm({ name, method: BASIC, options: TYPED }).canSave,
	).toBe(canSave);
});
