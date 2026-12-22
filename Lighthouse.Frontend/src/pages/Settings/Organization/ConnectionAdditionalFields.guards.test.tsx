import { fireEvent, screen, waitFor, within } from "@testing-library/react";
import { MemoryRouter } from "react-router";
import { describe, expect, it, vi } from "vitest";
import { ApiError } from "../../../services/Api/ApiError";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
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
	saveAdditionalFields: () => Promise<never>,
): { saveAdditionalFields: ReturnType<typeof vi.fn> } => {
	const service = createMockWorkTrackingSystemService();
	const save = vi.fn(saveAdditionalFields);
	vi.mocked(service.getConfiguredWorkTrackingSystems).mockResolvedValue(
		["Jira prod", "Jira test"].map((name, index) => ({
			id: index + 1,
			name,
			workTrackingSystem: "Jira",
		})) as never,
	);
	vi.mocked(service.getAdditionalFields).mockResolvedValue({
		fields,
		concurrencyToken: "token-1",
	});
	service.saveAdditionalFields = save;

	renderWithQueryClient(
		<ApiServiceContext.Provider
			value={createMockApiServiceContext({
				workTrackingSystemService: service,
			})}
		>
			<MemoryRouter>
				<ConnectionMappingTab />
			</MemoryRouter>
		</ApiServiceContext.Provider>,
	);
	return { saveAdditionalFields: save };
};

const rowButtons = (name: "edit" | "delete") =>
	screen.getAllByRole("button", { name });

describe("Guards on a connection's Additional Fields", () => {
	it("does not show one connection's refusal on another connection's tab", async () => {
		openTheTab(() =>
			Promise.reject(
				new ApiError(
					409,
					InUse,
					undefined,
					undefined,
					"additional-field-in-use",
				),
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

		fireEvent.click(save);

		await waitFor(() => expect(save).toBeDisabled());
		fireEvent.click(save);
		expect(saveAdditionalFields).toHaveBeenCalledTimes(1);
	});
});
