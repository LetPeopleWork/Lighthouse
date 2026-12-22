import { screen } from "@testing-library/react";
import { MemoryRouter } from "react-router";
import { expect, it, vi } from "vitest";
import { WorkTrackingSystemConnection } from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import { renderWithTerms } from "../../../tests/FieldTipsTestKit";
import ModifyConnectionSettings from "./ModifyConnectionSettings";

const aConnection = (id: number) =>
	new WorkTrackingSystemConnection({
		id,
		name: "Jira",
		workTrackingSystem: "Jira",
		options: [],
	});

const openThePage = async (existing: WorkTrackingSystemConnection | null) => {
	await renderWithTerms(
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
};

const theLinks = () =>
	screen
		.queryAllByRole("link", { name: /Connection mapping/ })
		.map((link) => link.getAttribute("href"));

it("points to the level defaults of a connection that exists", async () => {
	await openThePage(aConnection(7));
	expect(theLinks()).toEqual([
		"/settings/organization/connection-mapping?connection=7",
	]);
});

it("shows no way to the level defaults while the connection is being created", async () => {
	await openThePage(null);
	expect(theLinks()).toEqual([]);
});
