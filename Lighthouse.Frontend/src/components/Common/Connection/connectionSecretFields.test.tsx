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

it("hides a password while it is typed on the connection page, and no other field", () => {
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
});

it("hides a password while it is typed in the create wizard, and no other field", async () => {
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
});

it.each([
	["", false],
	["Payments", true],
])("a connection named '%s' can be saved: %s", (name, canSave) => {
	expect(
		judgeConnectionForm({ name, method: BASIC, options: TYPED }).canSave,
	).toBe(canSave);
});
