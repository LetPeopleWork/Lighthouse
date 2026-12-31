import {
	Autocomplete,
	Button,
	CircularProgress,
	Dialog,
	DialogActions,
	DialogContent,
	DialogTitle,
	TextField,
	Typography,
} from "@mui/material";
import { useCallback, useContext, useEffect, useRef, useState } from "react";
import type { IBoard } from "../../models/Boards/Board";
import type { IBoardInformation } from "../../models/Boards/BoardInformation";
import type { DataRetrievalWizardProps } from "../../models/DataRetrievalWizard/DataRetrievalWizard";
import { ApiError } from "../../services/Api/ApiError";
import { ApiServiceContext } from "../../services/Api/ApiServiceContext";
import BoardInformationDisplay from "../DataRetrieval/BoardInformationDisplay";

// An empty list has causes nothing on the instance can tell apart, so the copy names the
// possibilities and asserts none of them.
const NO_BOARDS =
	"No boards are available to this connection. The account may not have access to any board, or none of the boards it can see can be used by Lighthouse.";

// The backend words its own refusals; only a failure that never reached it needs copy here.
const refusalOr = (err: unknown, fallback: string): string =>
	err instanceof ApiError && err.message ? err.message : fallback;

const BoardWizard: React.FC<DataRetrievalWizardProps> = ({
	open,
	workTrackingSystemConnectionId,
	onComplete,
	onCancel,
	boardType = "Board",
}) => {
	const { connectionsApi } = useContext(ApiServiceContext);
	const [boards, setBoards] = useState<IBoard[]>([]);
	const [selectedBoard, setSelectedBoard] = useState<IBoard | null>(null);
	const [boardInformation, setBoardInformation] =
		useState<IBoardInformation | null>(null);
	const [loading, setLoading] = useState<boolean>(false);
	const [fetchingBoardInfo, setFetchingBoardInfo] = useState<boolean>(false);
	const [error, setError] = useState<string>("");
	const [failedRead, setFailedRead] = useState<"list" | "board" | null>(null);
	// Each question has a number, so that only the answer to the latest one is shown.
	const latestListRead = useRef(0);
	const latestBoardRead = useRef(0);

	const forgetSelection = useCallback(() => {
		latestBoardRead.current += 1;
		setSelectedBoard(null);
		setBoardInformation(null);
		setFetchingBoardInfo(false);
		setError("");
		setFailedRead(null);
	}, []);

	const loadBoards = useCallback(async () => {
		const read = ++latestListRead.current;
		const isLatest = () => latestListRead.current === read;
		forgetSelection();
		setBoards([]);
		setLoading(true);

		try {
			const fetchedBoards = await connectionsApi.getBoards(
				workTrackingSystemConnectionId,
			);
			if (!isLatest()) return;
			setBoards(fetchedBoards);

			if (fetchedBoards.length === 0) {
				setError(NO_BOARDS);
			}
		} catch (error_) {
			console.error("Error loading boards:", error_);
			if (!isLatest()) return;
			setError(refusalOr(error_, "Failed to load boards. Please try again."));
			setFailedRead("list");
		} finally {
			if (isLatest()) {
				setLoading(false);
			}
		}
	}, [connectionsApi, workTrackingSystemConnectionId, forgetSelection]);

	useEffect(() => {
		if (open) {
			loadBoards().catch((error) => {
				console.error("Error loading boards:", error);
			});
		}
	}, [open, loadBoards]);

	const fetchBoardInformation = useCallback(
		async (board: IBoard) => {
			const read = ++latestBoardRead.current;
			const isLatest = () => latestBoardRead.current === read;
			setFetchingBoardInfo(true);
			setError("");
			setFailedRead(null);

			try {
				const info = await connectionsApi.getBoard(
					workTrackingSystemConnectionId,
					board.id,
				);
				if (isLatest()) {
					setBoardInformation(info);
				}
			} catch (error_) {
				console.error("Error fetching board information:", error_);
				if (isLatest()) {
					setBoardInformation(null);
					setError(
						refusalOr(error_, "Failed to read the board. Please try again."),
					);
					setFailedRead("board");
				}
			} finally {
				if (isLatest()) {
					setFetchingBoardInfo(false);
				}
			}
		},
		[connectionsApi, workTrackingSystemConnectionId],
	);

	const handleBoardChange = useCallback(
		(_: unknown, newValue: IBoard | null) => {
			setSelectedBoard(newValue);
			if (newValue) {
				fetchBoardInformation(newValue).catch((error) => {
					console.error("Error fetching board information:", error);
				});
			} else {
				latestBoardRead.current += 1;
				setBoardInformation(null);
				setFetchingBoardInfo(false);
				setError("");
				setFailedRead(null);
			}
		},
		[fetchBoardInformation],
	);

	const handleConfirm = () => {
		if (boardInformation) {
			onComplete(boardInformation);
		}

		forgetSelection();
	};

	const retry = () => {
		const read =
			failedRead === "board" && selectedBoard
				? fetchBoardInformation(selectedBoard)
				: loadBoards();
		read.catch((error) => {
			console.error("Error reading again:", error);
		});
	};

	const handleCancel = () => {
		forgetSelection();
		onCancel();
	};

	return (
		<Dialog open={open} onClose={handleCancel} maxWidth="sm" fullWidth>
			<DialogTitle>Select {boardType}</DialogTitle>
			<DialogContent>
				{loading ? (
					<CircularProgress sx={{ display: "block", margin: "2rem auto" }} />
				) : (
					<>
						<Autocomplete
							options={boards}
							getOptionLabel={(option) => option.name}
							value={selectedBoard}
							onChange={handleBoardChange}
							renderInput={(params) => (
								<TextField
									{...params}
									label={boardType}
									placeholder={`Search for a ${boardType.toLowerCase()}...`}
									fullWidth
									margin="normal"
								/>
							)}
							isOptionEqualToValue={(option, value) => option.id === value.id}
							disabled={boards.length === 0}
							noOptionsText={`No ${boardType.toLowerCase()}s available`}
						/>
						<BoardInformationDisplay
							boardInformation={boardInformation}
							loading={fetchingBoardInfo}
						/>
					</>
				)}
				{error && (
					<Typography color="error" sx={{ mt: 2 }}>
						{error}
					</Typography>
				)}
				{failedRead && <Button onClick={retry}>Retry</Button>}
			</DialogContent>
			<DialogActions>
				<Button onClick={handleCancel}>Cancel</Button>
				<Button
					onClick={handleConfirm}
					variant="contained"
					disabled={!boardInformation || loading || fetchingBoardInfo}
				>
					Confirm
				</Button>
			</DialogActions>
		</Dialog>
	);
};

export default BoardWizard;
