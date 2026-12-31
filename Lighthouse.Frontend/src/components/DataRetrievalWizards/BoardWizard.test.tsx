import { act, render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { IBoard } from "../../models/Boards/Board";
import type { IBoardInformation } from "../../models/Boards/BoardInformation";
import { ApiError } from "../../services/Api/ApiError";
import { ApiServiceContext } from "../../services/Api/ApiServiceContext";
import BoardWizard from "./BoardWizard";

// What the backend already says when a board read is refused, carried to the browser as an ApiError
// by BaseApiService.parseApiErrorPayload. Retrying fixes none of the failures this replaces.
const REFUSAL =
	"ServiceNow refused to read the table 'vtb_board' with this account. Grant the account a role that can read that table.";

const NOTHING_TO_OFFER =
	"No boards are available to this connection. The account may not have access to any board, or none of the boards it can see can be used by Lighthouse.";

describe("BoardWizard", () => {
	const mockOnComplete = vi.fn();
	const mockOnCancel = vi.fn();
	const mockGetBoards = vi.fn();
	const mockGetBoardInformation = vi.fn();

	const mockBoards: IBoard[] = [
		{ id: "1", name: "Sprint Board" },
		{ id: "2", name: "Kanban Board" },
		{ id: "3", name: "Project X Board" },
	];

	const mockBoardInformation: IBoardInformation = {
		dataRetrievalValue: "board-1",
		workItemTypes: ["Story", "Bug"],
		toDoStates: ["To Do"],
		doingStates: ["In Progress"],
		doneStates: ["Done"],
	};

	const mockApiServiceContext = {
		connectionsApi: {
			getBoards: mockGetBoards,
			getBoard: mockGetBoardInformation,
		},
		// biome-ignore lint/suspicious/noExplicitAny: Required for testing context
	} as any;

	beforeEach(() => {
		mockOnComplete.mockClear();
		mockOnCancel.mockClear();
		mockGetBoards.mockClear();
		mockGetBoardInformation.mockClear();
	});

	it("calls what it picks by the word it is given", async () => {
		mockGetBoards.mockResolvedValue(mockBoards);

		render(
			<ApiServiceContext.Provider value={mockApiServiceContext}>
				<BoardWizard
					noun="Swimlane"
					open={true}
					workTrackingSystemConnectionId={1}
					onComplete={mockOnComplete}
					onCancel={mockOnCancel}
				/>
			</ApiServiceContext.Provider>,
		);

		expect(await screen.findByLabelText("Swimlane")).toHaveAttribute(
			"placeholder",
			"Search for a swimlane...",
		);
		expect(
			screen.getByRole("dialog", { name: "Select Swimlane" }),
		).toBeInTheDocument();
	});

	it("renders the wizard when open", async () => {
		mockGetBoards.mockResolvedValue(mockBoards);

		render(
			<ApiServiceContext.Provider value={mockApiServiceContext}>
				<BoardWizard
					noun="Board"
					open={true}
					workTrackingSystemConnectionId={1}
					onComplete={mockOnComplete}
					onCancel={mockOnCancel}
				/>
			</ApiServiceContext.Provider>,
		);

		expect(screen.getByText("Confirm")).toBeInTheDocument();
		expect(screen.getByRole("button", { name: "Cancel" })).toBeInTheDocument();

		// Wait for boards to load
		await waitFor(() => {
			expect(screen.getByLabelText("Board")).toBeInTheDocument();
		});
	});

	it("does not render when closed", () => {
		mockGetBoards.mockResolvedValue(mockBoards);

		render(
			<ApiServiceContext.Provider value={mockApiServiceContext}>
				<BoardWizard
					noun="Board"
					open={false}
					workTrackingSystemConnectionId={1}
					onComplete={mockOnComplete}
					onCancel={mockOnCancel}
				/>
			</ApiServiceContext.Provider>,
		);

		expect(screen.queryByText("Select Board")).not.toBeInTheDocument();
		expect(mockGetBoards).not.toHaveBeenCalled();
	});

	it("shows loading state while fetching boards", () => {
		const delayedPromise = new Promise<IBoard[]>((resolve) =>
			setTimeout(() => resolve(mockBoards), 100),
		);
		mockGetBoards.mockImplementation(() => delayedPromise);

		render(
			<ApiServiceContext.Provider value={mockApiServiceContext}>
				<BoardWizard
					noun="Board"
					open={true}
					workTrackingSystemConnectionId={1}
					onComplete={mockOnComplete}
					onCancel={mockOnCancel}
				/>
			</ApiServiceContext.Provider>,
		);

		expect(screen.getByRole("progressbar")).toBeInTheDocument();
	});

	it("fetches boards on open", async () => {
		mockGetBoards.mockResolvedValue(mockBoards);

		render(
			<ApiServiceContext.Provider value={mockApiServiceContext}>
				<BoardWizard
					noun="Board"
					open={true}
					workTrackingSystemConnectionId={1}
					onComplete={mockOnComplete}
					onCancel={mockOnCancel}
				/>
			</ApiServiceContext.Provider>,
		);

		await waitFor(() => {
			expect(mockGetBoards).toHaveBeenCalledWith(1);
		});
	});

	it("displays fetched boards in autocomplete", async () => {
		mockGetBoards.mockResolvedValue(mockBoards);

		render(
			<ApiServiceContext.Provider value={mockApiServiceContext}>
				<BoardWizard
					noun="Board"
					open={true}
					workTrackingSystemConnectionId={1}
					onComplete={mockOnComplete}
					onCancel={mockOnCancel}
				/>
			</ApiServiceContext.Provider>,
		);

		await waitFor(() => {
			expect(screen.getByLabelText("Board")).toBeInTheDocument();
		});

		const autocomplete = screen.getByLabelText("Board");
		await userEvent.click(autocomplete);

		await waitFor(() => {
			expect(screen.getByText("Sprint Board")).toBeInTheDocument();
			expect(screen.getByText("Kanban Board")).toBeInTheDocument();
			expect(screen.getByText("Project X Board")).toBeInTheDocument();
		});

		expect(screen.queryByText(NOTHING_TO_OFFER)).not.toBeInTheDocument();
	});

	it("disables Confirm button when no board is selected", async () => {
		mockGetBoards.mockResolvedValue(mockBoards);

		render(
			<ApiServiceContext.Provider value={mockApiServiceContext}>
				<BoardWizard
					noun="Board"
					open={true}
					workTrackingSystemConnectionId={1}
					onComplete={mockOnComplete}
					onCancel={mockOnCancel}
				/>
			</ApiServiceContext.Provider>,
		);

		await waitFor(() => {
			expect(screen.getByLabelText("Board")).toBeInTheDocument();
		});

		const confirmButton = screen.getByRole("button", {
			name: "Confirm",
		});
		expect(confirmButton).toBeDisabled();
	});

	it("enables Confirm button when a board is selected", async () => {
		mockGetBoards.mockResolvedValue(mockBoards);
		mockGetBoardInformation.mockResolvedValue(mockBoardInformation);

		render(
			<ApiServiceContext.Provider value={mockApiServiceContext}>
				<BoardWizard
					noun="Board"
					open={true}
					workTrackingSystemConnectionId={1}
					onComplete={mockOnComplete}
					onCancel={mockOnCancel}
				/>
			</ApiServiceContext.Provider>,
		);

		await waitFor(() => {
			expect(screen.getByLabelText("Board")).toBeInTheDocument();
		});

		const autocomplete = screen.getByLabelText("Board");
		await userEvent.click(autocomplete);

		await waitFor(() => {
			expect(screen.getByText("Sprint Board")).toBeInTheDocument();
		});

		await userEvent.click(screen.getByText("Sprint Board"));

		// Wait for board information to be fetched
		await waitFor(() => {
			expect(mockGetBoardInformation).toHaveBeenCalled();
		});

		await waitFor(() => {
			const confirmButton = screen.getByRole("button", {
				name: "Confirm",
			});
			expect(confirmButton).not.toBeDisabled();
		});
	});

	it("calls onComplete with empty string when Confirm is clicked", async () => {
		mockGetBoards.mockResolvedValue(mockBoards);
		mockGetBoardInformation.mockResolvedValue(mockBoardInformation);

		render(
			<ApiServiceContext.Provider value={mockApiServiceContext}>
				<BoardWizard
					noun="Board"
					open={true}
					workTrackingSystemConnectionId={1}
					onComplete={mockOnComplete}
					onCancel={mockOnCancel}
				/>
			</ApiServiceContext.Provider>,
		);

		await waitFor(() => {
			expect(screen.getByLabelText("Board")).toBeInTheDocument();
		});

		const autocomplete = screen.getByLabelText("Board");
		await userEvent.click(autocomplete);

		await waitFor(() => {
			expect(screen.getByText("Kanban Board")).toBeInTheDocument();
		});

		await userEvent.click(screen.getByText("Kanban Board"));

		// Wait for board information to be fetched
		await waitFor(() => {
			expect(mockGetBoardInformation).toHaveBeenCalled();
		});

		const confirmButton = screen.getByRole("button", {
			name: "Confirm",
		});
		await userEvent.click(confirmButton);

		// This test will be updated to expect board information once implementation is complete
		// For now, keeping the old expectation to show the transition
		expect(mockOnComplete).toHaveBeenCalled();
		expect(mockOnCancel).not.toHaveBeenCalled();
	});

	it("calls onCancel when Cancel button is clicked", async () => {
		mockGetBoards.mockResolvedValue(mockBoards);

		render(
			<ApiServiceContext.Provider value={mockApiServiceContext}>
				<BoardWizard
					noun="Board"
					open={true}
					workTrackingSystemConnectionId={1}
					onComplete={mockOnComplete}
					onCancel={mockOnCancel}
				/>
			</ApiServiceContext.Provider>,
		);

		await waitFor(() => {
			expect(screen.getByLabelText("Board")).toBeInTheDocument();
		});

		const cancelButton = screen.getByRole("button", { name: "Cancel" });
		await userEvent.click(cancelButton);

		expect(mockOnCancel).toHaveBeenCalled();
		expect(mockOnComplete).not.toHaveBeenCalled();
	});

	// Every refusal used to arrive here as
	// "Failed to load boards. Please try again." — the same sentence for a rejected credential, a
	// table the account may not read and a board nobody shared, and advice that fixes none of them.
	// The backend already wrote the words that name the table and the role to grant.
	it("shows the reason the board list was refused", async () => {
		mockGetBoards.mockRejectedValue(new ApiError(403, REFUSAL));

		render(
			<ApiServiceContext.Provider value={mockApiServiceContext}>
				<BoardWizard
					noun="Board"
					open={true}
					workTrackingSystemConnectionId={1}
					onComplete={mockOnComplete}
					onCancel={mockOnCancel}
				/>
			</ApiServiceContext.Provider>,
		);

		await waitFor(() => {
			expect(screen.getByText(REFUSAL)).toBeInTheDocument();
		});
	});

	// The backend words its own refusals. Only a failure that never reached the backend
	// has no words of its own, and that is the one case this component may word itself. A plain
	// Error is not a refusal and its message is not for an administrator.
	it("words a failure that never reached the backend itself", async () => {
		mockGetBoards.mockRejectedValue(new Error("socket hang up"));

		render(
			<ApiServiceContext.Provider value={mockApiServiceContext}>
				<BoardWizard
					noun="Swimlane"
					open={true}
					workTrackingSystemConnectionId={1}
					onComplete={mockOnComplete}
					onCancel={mockOnCancel}
				/>
			</ApiServiceContext.Provider>,
		);

		await waitFor(() => {
			expect(
				screen.getByText("Failed to load swimlanes. Please try again."),
			).toBeInTheDocument();
		});

		expect(screen.queryByText("socket hang up")).not.toBeInTheDocument();
	});

	it("words a board read that never reached the backend itself", async () => {
		mockGetBoards.mockResolvedValue(mockBoards);
		mockGetBoardInformation.mockRejectedValue(new Error("socket hang up"));

		render(
			<ApiServiceContext.Provider value={mockApiServiceContext}>
				<BoardWizard
					noun="Swimlane"
					open={true}
					workTrackingSystemConnectionId={1}
					onComplete={mockOnComplete}
					onCancel={mockOnCancel}
				/>
			</ApiServiceContext.Provider>,
		);

		await waitFor(() => {
			expect(screen.getByLabelText("Swimlane")).toBeInTheDocument();
		});

		await userEvent.click(screen.getByLabelText("Swimlane"));
		await userEvent.click(await screen.findByText("Sprint Board"));

		await waitFor(() => {
			expect(
				screen.getByText("Failed to read the swimlane. Please try again."),
			).toBeInTheDocument();
		});

		expect(screen.queryByText("socket hang up")).not.toBeInTheDocument();
	});

	// The boards on offer belong to a connection, so a wizard pointed at another one must ask again
	// — and read the board it is then given against that connection, not the one it opened on.
	it("asks the connection it is now pointed at", async () => {
		mockGetBoards.mockResolvedValue(mockBoards);
		mockGetBoardInformation.mockResolvedValue(mockBoardInformation);

		const { rerender } = render(
			<ApiServiceContext.Provider value={mockApiServiceContext}>
				<BoardWizard
					noun="Board"
					open={true}
					workTrackingSystemConnectionId={1}
					onComplete={mockOnComplete}
					onCancel={mockOnCancel}
				/>
			</ApiServiceContext.Provider>,
		);

		await waitFor(() => expect(mockGetBoards).toHaveBeenCalledWith(1));

		rerender(
			<ApiServiceContext.Provider value={mockApiServiceContext}>
				<BoardWizard
					noun="Board"
					open={true}
					workTrackingSystemConnectionId={42}
					onComplete={mockOnComplete}
					onCancel={mockOnCancel}
				/>
			</ApiServiceContext.Provider>,
		);

		await waitFor(() => expect(mockGetBoards).toHaveBeenCalledWith(42));

		await userEvent.click(screen.getByLabelText("Board"));
		await userEvent.click(await screen.findByText("Sprint Board"));

		await waitFor(() =>
			expect(mockGetBoardInformation).toHaveBeenCalledWith(42, "1"),
		);
	});

	it("disables autocomplete when no boards are available", async () => {
		mockGetBoards.mockResolvedValue([]);

		render(
			<ApiServiceContext.Provider value={mockApiServiceContext}>
				<BoardWizard
					noun="Board"
					open={true}
					workTrackingSystemConnectionId={1}
					onComplete={mockOnComplete}
					onCancel={mockOnCancel}
				/>
			</ApiServiceContext.Provider>,
		);

		await waitFor(() => {
			expect(screen.getByLabelText("Board")).toBeInTheDocument();
		});

		const autocomplete = screen.getByLabelText("Board");
		expect(autocomplete).toBeDisabled();
	});

	it("resets state after successful completion", async () => {
		mockGetBoards.mockResolvedValue(mockBoards);
		mockGetBoardInformation.mockResolvedValue(mockBoardInformation);

		const { rerender } = render(
			<ApiServiceContext.Provider value={mockApiServiceContext}>
				<BoardWizard
					noun="Board"
					open={true}
					workTrackingSystemConnectionId={1}
					onComplete={mockOnComplete}
					onCancel={mockOnCancel}
				/>
			</ApiServiceContext.Provider>,
		);

		await waitFor(() => {
			expect(screen.getByLabelText("Board")).toBeInTheDocument();
		});

		const autocomplete = screen.getByLabelText("Board");
		await userEvent.click(autocomplete);

		await waitFor(() => {
			expect(screen.getByText("Sprint Board")).toBeInTheDocument();
		});

		await userEvent.click(screen.getByText("Sprint Board"));

		// Wait for board information to be fetched
		await waitFor(() => {
			expect(mockGetBoardInformation).toHaveBeenCalled();
		});

		const confirmButton = screen.getByRole("button", {
			name: "Confirm",
		});
		await userEvent.click(confirmButton);

		expect(mockOnComplete).toHaveBeenCalled();

		// Close the wizard
		rerender(
			<ApiServiceContext.Provider value={mockApiServiceContext}>
				<BoardWizard
					noun="Board"
					open={false}
					workTrackingSystemConnectionId={1}
					onComplete={mockOnComplete}
					onCancel={mockOnCancel}
				/>
			</ApiServiceContext.Provider>,
		);

		// Clear the mock and reopen the wizard
		mockGetBoards.mockClear();
		mockGetBoards.mockResolvedValue(mockBoards);

		rerender(
			<ApiServiceContext.Provider value={mockApiServiceContext}>
				<BoardWizard
					noun="Board"
					open={true}
					workTrackingSystemConnectionId={1}
					onComplete={mockOnComplete}
					onCancel={mockOnCancel}
				/>
			</ApiServiceContext.Provider>,
		);

		// Should fetch boards again
		await waitFor(() => {
			expect(mockGetBoards).toHaveBeenCalled();
		});
	});

	it("has forgotten the chosen board when it is opened again after Cancel", async () => {
		mockGetBoards.mockResolvedValue(mockBoards);
		mockGetBoardInformation.mockResolvedValue(mockBoardInformation);
		const wizard = (open: boolean) => (
			<ApiServiceContext.Provider value={mockApiServiceContext}>
				<BoardWizard
					noun="Board"
					open={open}
					workTrackingSystemConnectionId={1}
					onComplete={mockOnComplete}
					onCancel={mockOnCancel}
				/>
			</ApiServiceContext.Provider>
		);
		const { rerender } = render(wizard(true));
		await userEvent.click(await screen.findByLabelText("Board"));
		await userEvent.click(screen.getByText("Project X Board"));
		await waitFor(() =>
			expect(screen.getByRole("button", { name: "Confirm" })).toBeEnabled(),
		);

		await userEvent.click(screen.getByRole("button", { name: "Cancel" }));
		rerender(wizard(false));
		rerender(wizard(true));

		expect(await screen.findByLabelText("Board")).toHaveValue("");
		expect(screen.getByRole("button", { name: "Confirm" })).toBeDisabled();
	});

	it("allows searching through boards", async () => {
		mockGetBoards.mockResolvedValue(mockBoards);

		render(
			<ApiServiceContext.Provider value={mockApiServiceContext}>
				<BoardWizard
					noun="Board"
					open={true}
					workTrackingSystemConnectionId={1}
					onComplete={mockOnComplete}
					onCancel={mockOnCancel}
				/>
			</ApiServiceContext.Provider>,
		);

		await waitFor(() => {
			expect(screen.getByLabelText("Board")).toBeInTheDocument();
		});

		const autocomplete = screen.getByLabelText("Board");
		await userEvent.type(autocomplete, "Kanban");

		await waitFor(() => {
			expect(screen.getByText("Kanban Board")).toBeInTheDocument();
		});

		// Sprint Board should be filtered out
		expect(screen.queryByText("Sprint Board")).not.toBeInTheDocument();
	});

	it("uses the correct connection ID when fetching boards", async () => {
		mockGetBoards.mockResolvedValue(mockBoards);

		render(
			<ApiServiceContext.Provider value={mockApiServiceContext}>
				<BoardWizard
					noun="Board"
					open={true}
					workTrackingSystemConnectionId={42}
					onComplete={mockOnComplete}
					onCancel={mockOnCancel}
				/>
			</ApiServiceContext.Provider>,
		);

		await waitFor(() => {
			expect(mockGetBoards).toHaveBeenCalledWith(42);
		});
	});

	it("disables Confirm button during loading", () => {
		const delayedPromise = new Promise<IBoard[]>((resolve) =>
			setTimeout(() => resolve(mockBoards), 100),
		);
		mockGetBoards.mockImplementation(() => delayedPromise);

		render(
			<ApiServiceContext.Provider value={mockApiServiceContext}>
				<BoardWizard
					noun="Board"
					open={true}
					workTrackingSystemConnectionId={1}
					onComplete={mockOnComplete}
					onCancel={mockOnCancel}
				/>
			</ApiServiceContext.Provider>,
		);

		const confirmButton = screen.getByRole("button", {
			name: "Confirm",
		});
		expect(confirmButton).toBeDisabled();
	});

	it("fetches board information when a board is selected", async () => {
		mockGetBoards.mockResolvedValue(mockBoards);
		mockGetBoardInformation.mockResolvedValue(mockBoardInformation);

		render(
			<ApiServiceContext.Provider value={mockApiServiceContext}>
				<BoardWizard
					noun="Board"
					open={true}
					workTrackingSystemConnectionId={1}
					onComplete={mockOnComplete}
					onCancel={mockOnCancel}
				/>
			</ApiServiceContext.Provider>,
		);

		await waitFor(() => {
			expect(screen.getByLabelText("Board")).toBeInTheDocument();
		});

		const autocomplete = screen.getByLabelText("Board");
		await userEvent.click(autocomplete);

		await waitFor(() => {
			expect(screen.getByText("Sprint Board")).toBeInTheDocument();
		});

		await userEvent.click(screen.getByText("Sprint Board"));

		await waitFor(() => {
			expect(mockGetBoardInformation).toHaveBeenCalledWith(1, "1");
		});
	});

	it("shows loading spinner while fetching board information", async () => {
		mockGetBoards.mockResolvedValue(mockBoards);
		let resolvePromise: (value: IBoardInformation) => void;
		const delayedPromise = new Promise<IBoardInformation>((resolve) => {
			resolvePromise = resolve;
		});
		mockGetBoardInformation.mockImplementation(() => delayedPromise);

		render(
			<ApiServiceContext.Provider value={mockApiServiceContext}>
				<BoardWizard
					noun="Board"
					open={true}
					workTrackingSystemConnectionId={1}
					onComplete={mockOnComplete}
					onCancel={mockOnCancel}
				/>
			</ApiServiceContext.Provider>,
		);

		await waitFor(() => {
			expect(screen.getByLabelText("Board")).toBeInTheDocument();
		});

		const autocomplete = screen.getByLabelText("Board");
		await userEvent.click(autocomplete);

		await waitFor(() => {
			expect(screen.getByText("Sprint Board")).toBeInTheDocument();
		});

		await userEvent.click(screen.getByText("Sprint Board"));

		// Should show loading indicator while fetching
		await waitFor(() => {
			expect(mockGetBoardInformation).toHaveBeenCalled();
		});

		// At this point, fetchingBoardInfo should be true, check for spinner
		const spinners = screen.queryAllByRole("progressbar");
		expect(spinners.length).toBeGreaterThan(0);

		// Resolve the promise
		// biome-ignore lint/style/noNonNullAssertion: Test code - variable is initialized in promise constructor
		resolvePromise!(mockBoardInformation);

		// Wait for loading to complete
		await waitFor(() => {
			const confirmButton = screen.getByRole("button", {
				name: "Confirm",
			});
			expect(confirmButton).not.toBeDisabled();
		});
	});

	it("calls onComplete with board information when Confirm is clicked", async () => {
		mockGetBoards.mockResolvedValue(mockBoards);
		mockGetBoardInformation.mockResolvedValue(mockBoardInformation);

		render(
			<ApiServiceContext.Provider value={mockApiServiceContext}>
				<BoardWizard
					noun="Board"
					open={true}
					workTrackingSystemConnectionId={1}
					onComplete={mockOnComplete}
					onCancel={mockOnCancel}
				/>
			</ApiServiceContext.Provider>,
		);

		await waitFor(() => {
			expect(screen.getByLabelText("Board")).toBeInTheDocument();
		});

		const autocomplete = screen.getByLabelText("Board");
		await userEvent.click(autocomplete);

		await waitFor(() => {
			expect(screen.getByText("Kanban Board")).toBeInTheDocument();
		});

		await userEvent.click(screen.getByText("Kanban Board"));

		// Wait for board information to be fetched
		await waitFor(() => {
			expect(mockGetBoardInformation).toHaveBeenCalledWith(1, "2");
		});

		const selectButton = screen.getByRole("button", {
			name: "Confirm",
		});
		await userEvent.click(selectButton);

		expect(mockOnComplete).toHaveBeenCalledWith(mockBoardInformation);
		expect(mockOnCancel).not.toHaveBeenCalled();
	});

	// A failed board read used to be substituted by an all-empty board, which is truthy,
	// which enabled Confirm. Nothing was overwritten — the settings screen writes each field only
	// when the incoming value is non-empty — so the dialog reported success and silently did
	// nothing. A refusal wearing a success costume, for all four connectors.
	it("cannot be confirmed when the board could not be read", async () => {
		mockGetBoards.mockResolvedValue(mockBoards);
		mockGetBoardInformation.mockRejectedValue(new ApiError(403, REFUSAL));

		render(
			<ApiServiceContext.Provider value={mockApiServiceContext}>
				<BoardWizard
					noun="Board"
					open={true}
					workTrackingSystemConnectionId={1}
					onComplete={mockOnComplete}
					onCancel={mockOnCancel}
				/>
			</ApiServiceContext.Provider>,
		);

		await waitFor(() => {
			expect(screen.getByLabelText("Board")).toBeInTheDocument();
		});

		const autocomplete = screen.getByLabelText("Board");
		await userEvent.click(autocomplete);

		await waitFor(() => {
			expect(screen.getByText("Sprint Board")).toBeInTheDocument();
		});

		await userEvent.click(screen.getByText("Sprint Board"));

		// Wait for the failed fetch attempt
		await waitFor(() => {
			expect(mockGetBoardInformation).toHaveBeenCalled();
		});

		await waitFor(() => {
			expect(screen.getByText(REFUSAL)).toBeInTheDocument();
		});

		const confirmButton = screen.getByRole("button", { name: "Confirm" });

		expect(confirmButton).toBeDisabled();

		// A disabled MUI button carries pointer-events: none, which user-event refuses to click
		// unless told to; the point here is that clicking it anyway still completes nothing.
		await userEvent.click(confirmButton, { pointerEventsCheck: 0 });

		expect(mockOnComplete).not.toHaveBeenCalled();
	});

	it("displays 'Loading Board Information' when fetching board information", async () => {
		mockGetBoards.mockResolvedValue(mockBoards);

		let resolveBoardInfo: ((value: IBoardInformation) => void) | undefined;
		const delayedPromise = new Promise<IBoardInformation>((resolve) => {
			resolveBoardInfo = resolve;
		});
		mockGetBoardInformation.mockImplementation(() => delayedPromise);

		render(
			<ApiServiceContext.Provider value={mockApiServiceContext}>
				<BoardWizard
					noun="Board"
					open={true}
					workTrackingSystemConnectionId={1}
					onComplete={mockOnComplete}
					onCancel={mockOnCancel}
				/>
			</ApiServiceContext.Provider>,
		);

		await waitFor(() => {
			expect(screen.getByLabelText("Board")).toBeInTheDocument();
		});

		const autocomplete = screen.getByLabelText("Board");
		await userEvent.click(autocomplete);

		await waitFor(() => {
			expect(screen.getByText("Sprint Board")).toBeInTheDocument();
		});

		await userEvent.click(screen.getByText("Sprint Board"));

		await waitFor(() => {
			expect(screen.getByText("Loading Board Information")).toBeInTheDocument();
		});

		// Clean up
		if (resolveBoardInfo) {
			resolveBoardInfo(mockBoardInformation);
		}
	});

	it("displays board information after it is loaded", async () => {
		mockGetBoards.mockResolvedValue(mockBoards);
		mockGetBoardInformation.mockResolvedValue(mockBoardInformation);

		render(
			<ApiServiceContext.Provider value={mockApiServiceContext}>
				<BoardWizard
					noun="Board"
					open={true}
					workTrackingSystemConnectionId={1}
					onComplete={mockOnComplete}
					onCancel={mockOnCancel}
				/>
			</ApiServiceContext.Provider>,
		);

		await waitFor(() => {
			expect(screen.getByLabelText("Board")).toBeInTheDocument();
		});

		const autocomplete = screen.getByLabelText("Board");
		await userEvent.click(autocomplete);

		await waitFor(() => {
			expect(screen.getByText("Sprint Board")).toBeInTheDocument();
		});

		await userEvent.click(screen.getByText("Sprint Board"));

		// Wait for board information to be fetched
		await waitFor(() => {
			expect(mockGetBoardInformation).toHaveBeenCalled();
		});

		// Check that board information is displayed
		await waitFor(() => {
			expect(screen.getByText("Board Information")).toBeInTheDocument();
			expect(screen.getByText("Story")).toBeInTheDocument();
			expect(screen.getByText("Bug")).toBeInTheDocument();
		});
	});

	it("displays JQL in board information preview", async () => {
		mockGetBoards.mockResolvedValue(mockBoards);
		mockGetBoardInformation.mockResolvedValue(mockBoardInformation);

		render(
			<ApiServiceContext.Provider value={mockApiServiceContext}>
				<BoardWizard
					noun="Board"
					open={true}
					workTrackingSystemConnectionId={1}
					onComplete={mockOnComplete}
					onCancel={mockOnCancel}
				/>
			</ApiServiceContext.Provider>,
		);

		await waitFor(() => {
			expect(screen.getByLabelText("Board")).toBeInTheDocument();
		});

		const autocomplete = screen.getByLabelText("Board");
		await userEvent.click(autocomplete);

		await waitFor(() => {
			expect(screen.getByText("Sprint Board")).toBeInTheDocument();
		});

		await userEvent.click(screen.getByText("Sprint Board"));

		await waitFor(() => {
			expect(mockGetBoardInformation).toHaveBeenCalled();
		});

		await waitFor(() => {
			expect(screen.getByText("board-1")).toBeInTheDocument();
		});
	});

	it("does not display board information before board selection", async () => {
		mockGetBoards.mockResolvedValue(mockBoards);

		render(
			<ApiServiceContext.Provider value={mockApiServiceContext}>
				<BoardWizard
					noun="Board"
					open={true}
					workTrackingSystemConnectionId={1}
					onComplete={mockOnComplete}
					onCancel={mockOnCancel}
				/>
			</ApiServiceContext.Provider>,
		);

		await waitFor(() => {
			expect(screen.getByLabelText("Board")).toBeInTheDocument();
		});

		expect(screen.queryByText("Board Information")).not.toBeInTheDocument();
		expect(
			screen.queryByText("Loading Board Information"),
		).not.toBeInTheDocument();
	});

	describe("telling an empty list from a failed one", () => {
		const THE_LIST_WAS_REFUSED =
			"Lighthouse could not read the boards from Jira: 401 Unauthorized. Check the connection's URL and sign-in details, then try again.";
		const THE_BOARD_WAS_REFUSED =
			"Lighthouse could not read this board from Jira: 403 Forbidden. Check the connection's URL and sign-in details, then try again.";

		const thePickerFor = (connectionId: number) => (
			<ApiServiceContext.Provider value={mockApiServiceContext}>
				<BoardWizard
					noun="Board"
					open={true}
					workTrackingSystemConnectionId={connectionId}
					onComplete={mockOnComplete}
					onCancel={mockOnCancel}
				/>
			</ApiServiceContext.Provider>
		);

		it("names the possible causes of an empty list and cannot be confirmed", async () => {
			mockGetBoards.mockResolvedValue([]);

			render(thePickerFor(1));

			expect(await screen.findByText(NOTHING_TO_OFFER)).toBeInTheDocument();
			expect(screen.getByRole("button", { name: "Confirm" })).toBeDisabled();
		});

		it("shows what the tracker said about a board and cannot be confirmed", async () => {
			mockGetBoards.mockResolvedValue(mockBoards);
			mockGetBoardInformation.mockRejectedValue(
				new ApiError(400, THE_BOARD_WAS_REFUSED),
			);

			render(thePickerFor(1));
			await userEvent.click(await screen.findByLabelText("Board"));
			await userEvent.click(await screen.findByText("Sprint Board"));

			expect(
				await screen.findByText(THE_BOARD_WAS_REFUSED),
			).toBeInTheDocument();
			expect(screen.getByRole("button", { name: "Confirm" })).toBeDisabled();
		});

		it("takes away the first board's information when the next board cannot be read", async () => {
			mockGetBoards.mockResolvedValue(mockBoards);
			mockGetBoardInformation.mockImplementation(
				(_: number, boardId: string) =>
					boardId === "1"
						? Promise.resolve(mockBoardInformation)
						: Promise.reject(new ApiError(400, THE_BOARD_WAS_REFUSED)),
			);

			render(thePickerFor(1));
			await userEvent.click(await screen.findByLabelText("Board"));
			await userEvent.click(await screen.findByText("Sprint Board"));
			expect(await screen.findByText("board-1")).toBeInTheDocument();
			expect(screen.getByRole("button", { name: "Confirm" })).toBeEnabled();

			await userEvent.click(screen.getByLabelText("Board"));
			await userEvent.click(await screen.findByText("Kanban Board"));

			expect(
				await screen.findByText(THE_BOARD_WAS_REFUSED),
			).toBeInTheDocument();
			expect(screen.queryByText("board-1")).not.toBeInTheDocument();
			expect(screen.getByRole("button", { name: "Confirm" })).toBeDisabled();
		});

		it("takes away the boards of the last answer when the list is refused", async () => {
			mockGetBoards.mockImplementation((connectionId: number) =>
				connectionId === 1
					? Promise.resolve(mockBoards)
					: Promise.reject(new ApiError(400, THE_LIST_WAS_REFUSED)),
			);

			const { rerender } = render(thePickerFor(1));
			await waitFor(() => expect(screen.getByLabelText("Board")).toBeEnabled());

			rerender(thePickerFor(42));

			expect(await screen.findByText(THE_LIST_WAS_REFUSED)).toBeInTheDocument();
			expect(screen.getByLabelText("Board")).toBeDisabled();
			expect(screen.getByRole("button", { name: "Confirm" })).toBeDisabled();
		});
	});

	it("reads the same board again on Retry, and takes no list of an earlier connection", async () => {
		const user = userEvent.setup();
		let answerTheFirstConnection: (boards: IBoard[]) => void = () => {};
		mockGetBoards
			.mockImplementationOnce(
				() =>
					new Promise<IBoard[]>((resolve) => {
						answerTheFirstConnection = resolve;
					}),
			)
			.mockResolvedValue([{ id: "9", name: "Board of the second" }]);
		mockGetBoardInformation
			.mockRejectedValueOnce(new ApiError(400, REFUSAL))
			.mockResolvedValue(mockBoardInformation);
		vi.spyOn(console, "error").mockImplementation(() => undefined);
		const wizardFor = (connectionId: number) => (
			<ApiServiceContext.Provider value={mockApiServiceContext}>
				<BoardWizard
					noun="Board"
					open={true}
					workTrackingSystemConnectionId={connectionId}
					onComplete={mockOnComplete}
					onCancel={mockOnCancel}
				/>
			</ApiServiceContext.Provider>
		);
		const { rerender } = render(wizardFor(1));

		rerender(wizardFor(2));
		await screen.findByRole("combobox", { name: "Board" });
		await act(async () => answerTheFirstConnection(mockBoards));
		await user.click(screen.getByRole("combobox", { name: "Board" }));
		expect(screen.queryByRole("option", { name: "Sprint Board" })).toBeNull();
		await user.click(
			screen.getByRole("option", { name: "Board of the second" }),
		);
		await user.click(await screen.findByRole("button", { name: "Retry" }));

		await waitFor(() =>
			expect(screen.getByRole("button", { name: "Confirm" })).toBeEnabled(),
		);
		expect(screen.queryByText(REFUSAL)).toBeNull();
		expect(mockGetBoardInformation.mock.calls).toEqual([
			[2, "9"],
			[2, "9"],
		]);
		expect(screen.queryByRole("button", { name: "Retry" })).toBeNull();
	});

	it("keeps waiting for the connection it is now pointed at when an earlier one fails late", async () => {
		let failTheFirstConnection: (reason: unknown) => void = () => {};
		mockGetBoards
			.mockImplementationOnce(
				() =>
					new Promise<IBoard[]>((_, reject) => {
						failTheFirstConnection = reject;
					}),
			)
			.mockImplementationOnce(() => new Promise<IBoard[]>(() => {}));
		vi.spyOn(console, "error").mockImplementation(() => undefined);
		const wizardFor = (connectionId: number) => (
			<ApiServiceContext.Provider value={mockApiServiceContext}>
				<BoardWizard
					noun="Board"
					open={true}
					workTrackingSystemConnectionId={connectionId}
					onComplete={mockOnComplete}
					onCancel={mockOnCancel}
				/>
			</ApiServiceContext.Provider>
		);
		const { rerender } = render(wizardFor(1));

		rerender(wizardFor(2));
		await act(async () => failTheFirstConnection(new ApiError(400, REFUSAL)));

		expect(screen.getByRole("progressbar")).toBeInTheDocument();
		expect(screen.queryByText(REFUSAL)).toBeNull();
		expect(screen.queryByRole("button", { name: "Retry" })).toBeNull();
	});

	it("takes the reason and Retry away with the board that could not be read", async () => {
		const user = userEvent.setup();
		mockGetBoards.mockResolvedValue(mockBoards);
		mockGetBoardInformation.mockRejectedValue(new ApiError(400, REFUSAL));
		vi.spyOn(console, "error").mockImplementation(() => undefined);
		render(
			<ApiServiceContext.Provider value={mockApiServiceContext}>
				<BoardWizard
					noun="Board"
					open={true}
					workTrackingSystemConnectionId={1}
					onComplete={mockOnComplete}
					onCancel={mockOnCancel}
				/>
			</ApiServiceContext.Provider>,
		);
		const picker = await screen.findByRole("combobox", { name: "Board" });
		await user.click(picker);
		await user.click(screen.getByRole("option", { name: "Sprint Board" }));
		await screen.findByText(REFUSAL);

		await user.click(screen.getByRole("button", { name: "Clear" }));

		expect(picker).toHaveValue("");
		expect(screen.queryByText(REFUSAL)).toBeNull();
		expect(screen.queryByRole("button", { name: "Retry" })).toBeNull();
	});

	describe("an answer about a board that is no longer the selected one", () => {
		const THE_BOARD_WAS_REFUSED =
			"Lighthouse could not read this board from Jira: 403 Forbidden. Check the connection's URL and sign-in details, then try again.";
		const sprintBoard: IBoardInformation = {
			...mockBoardInformation,
			dataRetrievalValue: "the query of the Sprint Board",
		};
		const kanbanBoard: IBoardInformation = {
			...mockBoardInformation,
			dataRetrievalValue: "the query of the Kanban Board",
		};

		const anAnswerStillOnItsWay = (information: IBoardInformation) => {
			let resolve: (answer: IBoardInformation) => void = () => {};
			let reject: (reason: unknown) => void = () => {};
			const promise = new Promise<IBoardInformation>((res, rej) => {
				resolve = res;
				reject = rej;
			});

			return {
				promise,
				arrives: () => act(async () => resolve(information)),
				isRefused: () =>
					act(async () => reject(new ApiError(400, THE_BOARD_WAS_REFUSED))),
			};
		};

		const thePickerWithBothBoardsAskedFor = async () => {
			const sprint = anAnswerStillOnItsWay(sprintBoard);
			const kanban = anAnswerStillOnItsWay(kanbanBoard);
			mockGetBoards.mockResolvedValue(mockBoards);
			mockGetBoardInformation.mockImplementation(
				(_connectionId: number, boardId: string) =>
					boardId === "1" ? sprint.promise : kanban.promise,
			);

			render(
				<ApiServiceContext.Provider value={mockApiServiceContext}>
					<BoardWizard
						noun="Board"
						open={true}
						workTrackingSystemConnectionId={1}
						onComplete={mockOnComplete}
						onCancel={mockOnCancel}
					/>
				</ApiServiceContext.Provider>,
			);

			await pick("Sprint Board");
			await pick("Kanban Board");

			return { sprint, kanban };
		};

		const pick = async (boardName: string) => {
			await userEvent.click(await screen.findByLabelText("Board"));
			await userEvent.click(await screen.findByText(boardName));
		};

		it("keeps the newer board when the older one answers last", async () => {
			const { sprint, kanban } = await thePickerWithBothBoardsAskedFor();

			await kanban.arrives();
			await sprint.arrives();

			expect(
				screen.getByText("the query of the Kanban Board"),
			).toBeInTheDocument();
			expect(
				screen.queryByText("the query of the Sprint Board"),
			).not.toBeInTheDocument();

			await userEvent.click(screen.getByRole("button", { name: "Confirm" }));

			expect(mockOnComplete).toHaveBeenCalledWith(kanbanBoard);
		});

		it("says nothing about the older board being refused after the newer one answered", async () => {
			const { sprint, kanban } = await thePickerWithBothBoardsAskedFor();

			await kanban.arrives();
			await sprint.isRefused();

			expect(screen.queryByText(THE_BOARD_WAS_REFUSED)).not.toBeInTheDocument();
			expect(
				screen.getByText("the query of the Kanban Board"),
			).toBeInTheDocument();
			expect(screen.getByRole("button", { name: "Confirm" })).toBeEnabled();
		});

		it.each(["arrives", "isRefused"] as const)(
			"keeps waiting for the newer board when the older one %s first",
			async (howTheOlderOneEnds) => {
				const { sprint } = await thePickerWithBothBoardsAskedFor();

				await sprint[howTheOlderOneEnds]();

				expect(
					screen.getByText("Loading Board Information"),
				).toBeInTheDocument();
				expect(
					screen.queryByText(THE_BOARD_WAS_REFUSED),
				).not.toBeInTheDocument();
				expect(screen.getByRole("button", { name: "Confirm" })).toBeDisabled();
			},
		);

		it("ignores an answer that arrives after the selection was cleared", async () => {
			const sprint = anAnswerStillOnItsWay(sprintBoard);
			mockGetBoards.mockResolvedValue(mockBoards);
			mockGetBoardInformation.mockReturnValue(sprint.promise);

			render(
				<ApiServiceContext.Provider value={mockApiServiceContext}>
					<BoardWizard
						noun="Board"
						open={true}
						workTrackingSystemConnectionId={1}
						onComplete={mockOnComplete}
						onCancel={mockOnCancel}
					/>
				</ApiServiceContext.Provider>,
			);

			await pick("Sprint Board");
			await userEvent.clear(screen.getByLabelText("Board"));
			await sprint.arrives();

			expect(
				screen.queryByText("the query of the Sprint Board"),
			).not.toBeInTheDocument();
			expect(
				screen.queryByText("Loading Board Information"),
			).not.toBeInTheDocument();
			expect(screen.getByRole("button", { name: "Confirm" })).toBeDisabled();
		});
	});
});
