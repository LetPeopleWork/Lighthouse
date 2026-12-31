import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { expect, it, vi } from "vitest";
import { ApiError } from "../../services/Api/ApiError";
import { ApiServiceContext } from "../../services/Api/ApiServiceContext";
import BoardWizard from "./BoardWizard";

const WHY_IT_FAILED =
	"Jira did not answer in time. Check the connection, then try again.";

it("offers Retry after the boards could not be read, and Retry reads them again", async () => {
	const user = userEvent.setup();
	const getBoards = vi
		.fn()
		.mockRejectedValueOnce(new ApiError(400, WHY_IT_FAILED))
		.mockResolvedValue([{ id: "b-1", name: "Delivery" }]);
	const askedOverRest = vi
		.fn()
		.mockRejectedValue(new ApiError(400, "The old address was asked."));
	const context = {
		connectionsApi: { getBoards, getBoard: vi.fn() },
		// The service the picker asks today. Its answer is another one, so only the port above passes.
		wizardService: {
			getBoards: askedOverRest,
			getBoardInformation: vi.fn(),
		},
		// biome-ignore lint/suspicious/noExplicitAny: only what the picker reads is stood in for
	} as any;
	const queries = new QueryClient({
		defaultOptions: { queries: { retry: false } },
	});
	vi.spyOn(console, "error").mockImplementation(() => undefined);

	render(
		<QueryClientProvider client={queries}>
			<ApiServiceContext.Provider value={context}>
				<BoardWizard
					open={true}
					workTrackingSystemConnectionId={7}
					onComplete={vi.fn()}
					onCancel={vi.fn()}
				/>
			</ApiServiceContext.Provider>
		</QueryClientProvider>,
	);

	expect(await screen.findByText(WHY_IT_FAILED)).toBeInTheDocument();
	await user.click(screen.getByRole("button", { name: "Retry" }));
	await user.click(await screen.findByRole("combobox", { name: "Board" }));

	expect(
		await screen.findByRole("option", { name: "Delivery" }),
	).toBeInTheDocument();
	expect(screen.queryByText(WHY_IT_FAILED)).not.toBeInTheDocument();
	expect(getBoards.mock.calls).toEqual([[7], [7]]);
});
