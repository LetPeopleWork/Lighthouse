import { screen } from "@testing-library/react";
import { MemoryRouter } from "react-router";
import { expect, it, vi } from "vitest";
import { WorkTrackingSystemConnection } from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import { renderWithTerms } from "../../../tests/FieldTipsTestKit";
import ModifyConnectionSettings from "./ModifyConnectionSettings";

const theToken = {
	key: "Api Token",
	displayName: "API Token",
	isSecret: true,
	isOptional: false,
};

const aConnection = (id: number, furtherOptions: string[] = []) =>
	new WorkTrackingSystemConnection({
		id,
		name: "Jira",
		workTrackingSystem: "Jira",
		authenticationMethodKey: "jira.datacenter",
		availableAuthenticationMethods: [
			{
				key: "jira.datacenter",
				displayName: "Jira Data Center",
				options: [theToken],
			},
		],
		options: [
			{ ...theToken, value: "" },
			...furtherOptions.map((key) => ({
				key,
				value: "100",
				isSecret: false,
				isOptional: true,
			})),
		],
	});

const openThePage = async (existing: WorkTrackingSystemConnection | null) => {
	const { container } = await renderWithTerms(
		<MemoryRouter>
			<ModifyConnectionSettings
				title="Connection"
				getSupportedSystems={vi.fn().mockResolvedValue([aConnection(0)])}
				getConnectionSettings={vi.fn().mockResolvedValue(existing)}
				saveConnectionSettings={vi.fn()}
				validateConnectionSettings={vi.fn()}
			/>
		</MemoryRouter>,
	);
	await screen.findAllByDisplayValue("Jira");
	return container;
};

it.each([
	[
		"below the last of its options",
		["Request Timeout", "Issues Per Request"],
		"Issues Per Request",
	],
	["below the sign-in fields when it has no further options", [], "API Token"],
])(
	'shows "Mapping and level defaults: Organization › Connection mapping ›" %s, right before Save, and opens the tab of this connection',
	async (_place, furtherOptions, lastField) => {
		const page = await openThePage(aConnection(7, furtherOptions));
		const theLink = screen.getByRole("link", {
			name: "Mapping and level defaults: Organization › Connection mapping ›",
		});

		const [aboveTheLink, inItsPlace, belowTheLink] = [
			...page.querySelectorAll("input, a, button"),
		].slice(-3);

		expect(aboveTheLink).toBe(screen.getByLabelText(lastField));
		expect(inItsPlace).toBe(theLink);
		expect(belowTheLink).toBe(screen.getByRole("button", { name: "Save" }));
		expect(theLink).toHaveAttribute(
			"href",
			"/settings/organization/connection-mapping?connection=7",
		);
	},
);

it("shows no way to the level defaults while the connection is being created", async () => {
	await openThePage(null);
	expect(
		screen.queryByRole("link", { name: /Connection mapping/ }),
	).not.toBeInTheDocument();
});
