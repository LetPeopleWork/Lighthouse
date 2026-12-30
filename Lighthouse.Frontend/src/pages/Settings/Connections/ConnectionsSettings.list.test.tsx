import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import {
	fireEvent,
	render,
	screen,
	waitFor,
	within,
} from "@testing-library/react";
import { MemoryRouter } from "react-router";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import type { ListedConnection } from "../../../modules/connections";
import type { IConnectionsApi } from "../../../modules/connections/ConnectionsApi";
import { ApiError } from "../../../services/Api/ApiError";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { TerminologyProvider } from "../../../services/TerminologyContext";
import {
	createMockApiServiceContext,
	createMockConnectionsApi,
} from "../../../tests/MockApiServiceProvider";
import {
	givenANarrowWindow,
	givenTextIsWiderThanItsColumn,
	resetTheCut,
	resetTheWindow,
	thenALongTextIsCutToItsColumn,
	thenHoveringOverItOpensNoTooltip,
	thenTheActionsColumnIsPinnedAndLast,
	thenTheColumnIsShownWhole,
	thenTheFullTextIsInATooltip,
	thenTheTableSaysColumnsAreOutOfSightOnItsRight,
	whenThePersonHoversOver,
	whenThePersonReachesWithTheKeyboard,
} from "../../../tests/SharedGridFitKit";
import ConnectionsSettings from "./ConnectionsSettings";

vi.mock("@mui/x-data-grid", async () =>
	(await import("../../../tests/SharedGridFitKit")).dataGridWithItsBoxStated(),
);

const connectionNamed = (name: string): ListedConnection => ({
	id: 2,
	name,
	workTrackingSystem: "AzureDevOps",
	authenticationMethodKey: "ado.pat",
});

const northwind = connectionNamed("Northwind ADO");

const renderSettings = (connectionsApi: IConnectionsApi) =>
	render(
		<QueryClientProvider
			client={
				new QueryClient({ defaultOptions: { queries: { retry: false } } })
			}
		>
			<ApiServiceContext.Provider
				value={createMockApiServiceContext({ connectionsApi })}
			>
				<TerminologyProvider>
					<MemoryRouter>
						<ConnectionsSettings />
					</MemoryRouter>
				</TerminologyProvider>
			</ApiServiceContext.Provider>
		</QueryClientProvider>,
	);

const openDeleteDialog = async () => {
	fireEvent.click(await screen.findByTestId("delete-connection-button"));
	return screen.findByRole("dialog");
};

describe("ConnectionsSettings", () => {
	it("says how to start when there is no connection, and shows no list", async () => {
		renderSettings(createMockConnectionsApi([]));

		expect(await screen.findByTestId("no-connections-alert")).toHaveTextContent(
			"No Work Tracking System found. Load Demo Data or Check the documentation for more information.",
		);
		expect(
			screen.queryByTestId("connections-datagrid-container"),
		).not.toBeInTheDocument();
	});

	it("names what it is loading while the list is on its way", () => {
		const connectionsApi = createMockConnectionsApi();
		connectionsApi.getConnections.mockReturnValue(new Promise(() => {}));
		renderSettings(connectionsApi);

		expect(
			screen.getByRole("progressbar", {
				name: "Loading the Work Tracking Systems",
			}),
		).toBeInTheDocument();
	});

	it("closes the dialog on Cancel without deleting", async () => {
		const connectionsApi = createMockConnectionsApi([northwind]);
		renderSettings(connectionsApi);

		const dialog = await openDeleteDialog();
		fireEvent.click(within(dialog).getByRole("button", { name: "Cancel" }));

		await waitFor(() =>
			expect(screen.queryByRole("dialog")).not.toBeInTheDocument(),
		);
		expect(connectionsApi.deleteConnection).not.toHaveBeenCalled();
	});

	it("gives the general failure message when the server fails for another reason than a conflict", async () => {
		const connectionsApi = createMockConnectionsApi([northwind]);
		connectionsApi.deleteConnection.mockRejectedValue(
			new ApiError(500, "Internal details nobody should read"),
		);
		renderSettings(connectionsApi);

		const dialog = await openDeleteDialog();
		fireEvent.click(within(dialog).getByRole("button", { name: "Delete" }));

		expect(
			await within(dialog).findByText(
				"Failed to delete Work Tracking System. Please try again.",
			),
		).toBeVisible();
		expect(
			within(dialog).queryByText("Internal details nobody should read"),
		).not.toBeInTheDocument();
	});
});

describe("the Connections table fits its columns, pins its actions and says when some are out of sight", () => {
	const LONG_NAME =
		"Northwind Azure DevOps organisation for the platform engineering department in the northern region";

	beforeEach(() => {
		givenANarrowWindow();
	});

	afterEach(() => {
		resetTheCut();
		resetTheWindow();
		localStorage.clear();
	});

	const whenTheConnectionsShow = async () => {
		const view = renderSettings(
			createMockConnectionsApi([connectionNamed(LONG_NAME)]),
		);
		await screen.findByText(LONG_NAME);
		return view;
	};

	it("cuts a long connection name to its column and shows the type whole", async () => {
		givenTextIsWiderThanItsColumn();
		const { container } = await whenTheConnectionsShow();

		thenALongTextIsCutToItsColumn(container, "name");
		thenTheColumnIsShownWhole(container, "workTrackingSystem");
	});

	it("pins the actions column as the last column and says columns are out of sight", async () => {
		const { container } = await whenTheConnectionsShow();

		thenTheActionsColumnIsPinnedAndLast(container, "actions");
		thenTheTableSaysColumnsAreOutOfSightOnItsRight(container);
	});

	it("shows the full connection name in a tooltip when the person hovers over a cut name", async () => {
		givenTextIsWiderThanItsColumn();
		await whenTheConnectionsShow();

		whenThePersonHoversOver(screen.getByText(LONG_NAME));

		await thenTheFullTextIsInATooltip(LONG_NAME);
	});

	it("shows the full connection name in a tooltip when the person reaches a cut name with the keyboard", async () => {
		givenTextIsWiderThanItsColumn();
		await whenTheConnectionsShow();

		whenThePersonReachesWithTheKeyboard(screen.getByText(LONG_NAME));

		await thenTheFullTextIsInATooltip(LONG_NAME);
	});

	it("opens no tooltip over a connection name that fits its column", async () => {
		await whenTheConnectionsShow();

		await thenHoveringOverItOpensNoTooltip(screen.getByText(LONG_NAME));
	});
});
