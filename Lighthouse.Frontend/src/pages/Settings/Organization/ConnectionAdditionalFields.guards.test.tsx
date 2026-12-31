import { type QueryClient, useQueryClient } from "@tanstack/react-query";
import {
	act,
	fireEvent,
	screen,
	waitFor,
	within,
} from "@testing-library/react";
import { MemoryRouter } from "react-router";
import { describe, expect, it, vi } from "vitest";
import { ApiError } from "../../../services/Api/ApiError";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { connectionsApiOver } from "../../../tests/connectionsApiOver";
import {
	createMockApiServiceContext,
	createMockWorkTrackingSystemService,
} from "../../../tests/MockApiServiceProvider";
import { renderWithQueryClient } from "../../../tests/renderWithQueryClient";
import ConnectionMappingTab from "./ConnectionMappingTab";

vi.mock("../../../hooks/useLicenseRestrictions", () => ({
	useLicenseRestrictions: () => ({
		licenseStatus: { canUsePremiumFeatures: true },
	}),
}));

const InUse = '"Caused by" cannot be removed. Nothing was saved.';
const fields = [
	{ id: 11, displayName: "Story Points", reference: "customfield_10016" },
	{ id: 12, displayName: "Caused by", reference: "customfield_10500" },
];

/** Two connections that nobody uses, so a change is saved without a question. */
const openTheTab = (
	saveAdditionalFields: () => Promise<unknown>,
	usedBy?: { teams: number; portfolios: number },
) => {
	const service = createMockWorkTrackingSystemService();
	const save = vi.fn(saveAdditionalFields);
	vi.mocked(service.getConfiguredWorkTrackingSystems).mockResolvedValue(
		["Jira prod", "Jira test"].map((name, index) => ({
			id: index + 1,
			name,
			workTrackingSystem: "Jira",
			usedBy,
		})) as never,
	);
	const connectionsApi = connectionsApiOver(service);
	vi.mocked(connectionsApi.getAdditionalFields).mockResolvedValue({
		fields,
		concurrencyToken: "token-1",
	});
	connectionsApi.saveAdditionalFields =
		save as typeof connectionsApi.saveAdditionalFields;

	let queryClient: QueryClient | undefined;
	const KeepTheQueryClient = () => {
		queryClient = useQueryClient();
		return null;
	};
	renderWithQueryClient(
		<ApiServiceContext.Provider
			value={createMockApiServiceContext({
				connectionsApi,
				workTrackingSystemService: service,
			})}
		>
			<MemoryRouter>
				<ConnectionMappingTab />
				<KeepTheQueryClient />
			</MemoryRouter>
		</ApiServiceContext.Provider>,
	);
	const readEverythingAgain = () =>
		act(async () => {
			await queryClient?.invalidateQueries();
			// The cache tells its readers on the next tick.
			await new Promise((told) => setTimeout(told, 0));
		});
	return {
		saveAdditionalFields: save,
		service,
		connectionsApi,
		readEverythingAgain,
	};
};

const refusedWith = (status: number, message: string, code?: string) =>
	new ApiError(status, message, undefined, undefined, code);

const headings = () => screen.getAllByText("Additional fields (all levels)");

const rowButtons = (name: "edit" | "delete") =>
	screen.getAllByRole("button", { name });

describe("Guards on a connection's Additional Fields", () => {
	it("does not show one connection's refusal on another connection's tab", async () => {
		openTheTab(() =>
			Promise.reject(
				new ApiError(400, InUse, undefined, undefined, "FIELD_IN_USE"),
			),
		);
		await screen.findByText("Caused by");
		fireEvent.click(rowButtons("delete")[1]);
		await screen.findByText(InUse);

		fireEvent.click(screen.getByRole("tab", { name: "Jira test" }));

		await screen.findByText("Caused by");
		expect(screen.queryByText(InUse)).not.toBeInTheDocument();
	});

	it("holds 'Add Field', 'edit' and 'delete' while a save is on its way", async () => {
		const { saveAdditionalFields } = openTheTab(() => new Promise(() => {}));
		await screen.findByText("Caused by");

		fireEvent.click(rowButtons("delete")[1]);

		await waitFor(() =>
			expect(screen.getByRole("button", { name: "Add Field" })).toBeDisabled(),
		);
		for (const button of [...rowButtons("edit"), ...rowButtons("delete")]) {
			expect(button).toBeDisabled();
		}
		expect(saveAdditionalFields).toHaveBeenCalledTimes(1);
	});

	it("holds the dialog's 'Save' while what it holds is on its way", async () => {
		const { saveAdditionalFields } = openTheTab(() => new Promise(() => {}));
		await screen.findByText("Caused by");
		fireEvent.click(rowButtons("edit")[0]);
		const dialog = await screen.findByRole("dialog", { name: "Edit Field" });
		fireEvent.change(within(dialog).getByLabelText(/Display Name/), {
			target: { value: "Estimate" },
		});
		const save = within(dialog).getByRole("button", { name: "Save" });
		expect(within(dialog).queryByRole("alert")).not.toBeInTheDocument();

		fireEvent.click(save);

		await waitFor(() => expect(save).toBeDisabled());
		fireEvent.click(save);
		expect(saveAdditionalFields).toHaveBeenCalledTimes(1);
	});

	it("heads the block once, while the fields are on their way and when they are shown", async () => {
		openTheTab(() => Promise.resolve({}));

		await screen.findByRole("region", {
			name: "Additional fields (all levels)",
		});
		expect(headings()).toHaveLength(1);
		await screen.findByText("Caused by");
		expect(headings()).toHaveLength(1);
	});

	it("says the plan allows no more when a save is answered 403", async () => {
		openTheTab(() => Promise.reject(refusedWith(403, "")));
		await screen.findByText("Caused by");

		fireEvent.click(rowButtons("delete")[1]);

		expect(
			await screen.findByText(
				"You've exceeded the number of additional fields allowed on your plan.",
			),
		).toBeInTheDocument();
	});

	it("takes an old refusal away on the next change, saves it with updates and reads the connections again", async () => {
		const { saveAdditionalFields, service } = openTheTab(() =>
			Promise.resolve({}),
		);
		saveAdditionalFields.mockRejectedValueOnce(
			refusedWith(400, InUse, "FIELD_IN_USE"),
		);
		await screen.findByText("Caused by");
		fireEvent.click(rowButtons("delete")[1]);
		await screen.findByText(InUse);
		expect(service.getConfiguredWorkTrackingSystems).toHaveBeenCalledTimes(1);

		fireEvent.click(rowButtons("delete")[1]);

		await waitFor(() =>
			expect(service.getConfiguredWorkTrackingSystems).toHaveBeenCalledTimes(2),
		);
		expect(screen.queryByText(InUse)).not.toBeInTheDocument();
		expect(saveAdditionalFields).toHaveBeenLastCalledWith(
			1,
			expect.objectContaining({ startUpdates: true }),
		);
	});

	it("keeps the list as read after a refusal that is no conflict, and drops the refusal with the dialog", async () => {
		const { connectionsApi } = openTheTab(() =>
			Promise.reject(refusedWith(400, "Jira knows no such field.")),
		);
		await screen.findByText("Caused by");
		fireEvent.click(rowButtons("edit")[0]);
		const dialog = await screen.findByRole("dialog", { name: "Edit Field" });
		fireEvent.click(within(dialog).getByRole("button", { name: "Save" }));
		await within(dialog).findByRole("alert");
		expect(connectionsApi.getAdditionalFields).toHaveBeenCalledTimes(1);

		fireEvent.click(within(dialog).getByRole("button", { name: "Cancel" }));

		await waitFor(() =>
			expect(screen.queryByRole("dialog")).not.toBeInTheDocument(),
		);
		expect(
			screen.queryByText("Jira knows no such field."),
		).not.toBeInTheDocument();
	});

	it("saves a change under question with the version of the list it was made on, not of a later read", async () => {
		const { saveAdditionalFields, readEverythingAgain, connectionsApi } =
			openTheTab(() => Promise.resolve({}), { teams: 2, portfolios: 0 });
		await screen.findByText("Caused by");
		fireEvent.click(rowButtons("delete")[1]);
		await screen.findByRole("dialog");
		vi.mocked(connectionsApi.getAdditionalFields).mockResolvedValue({
			fields,
			concurrencyToken: "token-2",
		});
		await readEverythingAgain();
		expect(connectionsApi.getAdditionalFields).toHaveBeenCalledTimes(2);

		fireEvent.click(screen.getByRole("button", { name: "Save only" }));

		await waitFor(() => expect(saveAdditionalFields).toHaveBeenCalledTimes(1));
		expect(saveAdditionalFields).toHaveBeenLastCalledWith(
			1,
			expect.objectContaining({ concurrencyToken: "token-1" }),
		);
	});
});
