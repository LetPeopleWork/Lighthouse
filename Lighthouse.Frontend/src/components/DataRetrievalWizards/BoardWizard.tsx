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
	noun,
	usesItemTypes,
	open,
	workTrackingSystemConnectionId,
	onComplete,
	onCancel,
}) => {
	const { connectionsApi } = useContext(ApiServiceContext);
	const nounInASentence = noun.toLowerCase();
	const [boards, setBoards] = useState<IBoard[]>([]);
	const [selectedBoard, setSelectedBoard] = useState<IBoard | null>(null);
	const [boardInformation, setBoardInformation] =
		useState<IBoardInformation | null>(null);
	const [loading, setLoading] = useState<boolean>(false);
	const [fetchingBoardInfo, setFetchingBoardInfo] = useState<boolean>(false);
	const [error, setError] = useState<string>("");
	const [readFailed, setReadFailed] = useState<boolean>(false);
	// Each question has a number, so that only the answer to the latest one is shown.
	const latestListRead = useRef(0);
	const latestBoardRead = useRef(0);

	const forgetSelection = useCallback(() => {
		latestBoardRead.current += 1;
		setSelectedBoard(null);
		setBoardInformation(null);
		setFetchingBoardInfo(false);
		setError("");
		setReadFailed(false);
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
			setError(
				refusalOr(
					error_,
					`Failed to load ${nounInASentence}s. Please try again.`,
				),
			);
			setReadFailed(true);
		} finally {
			if (isLatest()) {
				setLoading(false);
			}
		}
	}, [
		connectionsApi,
		workTrackingSystemConnectionId,
		forgetSelection,
		nounInASentence,
	]);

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
			setReadFailed(false);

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
						refusalOr(
							error_,
							`Failed to read the ${nounInASentence}. Please try again.`,
						),
					);
					setReadFailed(true);
				}
			} finally {
				if (isLatest()) {
					setFetchingBoardInfo(false);
				}
			}
		},
		[connectionsApi, workTrackingSystemConnectionId, nounInASentence],
	);

	const handleBoardChange = useCallback(
		(_: unknown, newValue: IBoard | null) => {
			if (newValue) {
				setSelectedBoard(newValue);
				fetchBoardInformation(newValue).catch((error) => {
					console.error("Error fetching board information:", error);
				});
			} else {
				forgetSelection();
			}
		},
		[fetchBoardInformation, forgetSelection],
	);

	const handleConfirm = () => {
		if (boardInformation) {
			onComplete(boardInformation);
		}
	};

	const retry = () => {
		const read = selectedBoard
			? fetchBoardInformation(selectedBoard)
			: loadBoards();
		read.catch((error) => {
			console.error("Error reading again:", error);
		});
	};

	return (
		<Dialog open={open} onClose={onCancel} maxWidth="sm" fullWidth>
			<DialogTitle>Select {noun}</DialogTitle>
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
									label={noun}
									placeholder={`Search for a ${nounInASentence}...`}
									fullWidth
									margin="normal"
								/>
							)}
							isOptionEqualToValue={(option, value) => option.id === value.id}
							disabled={boards.length === 0}
							noOptionsText={`No ${nounInASentence}s available`}
						/>
						<BoardInformationDisplay
							noun={noun}
							usesItemTypes={usesItemTypes}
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
				{readFailed && <Button onClick={retry}>Retry</Button>}
			</DialogContent>
			<DialogActions>
				<Button onClick={onCancel}>Cancel</Button>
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
