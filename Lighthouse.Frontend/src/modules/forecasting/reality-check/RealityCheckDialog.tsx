import CloseIcon from "@mui/icons-material/Close";
import {
	Button,
	CircularProgress,
	Dialog,
	DialogActions,
	DialogContent,
	DialogTitle,
	IconButton,
	Stack,
	Typography,
	useMediaQuery,
	useTheme,
} from "@mui/material";
import type React from "react";
import { useId } from "react";
import RealityCheckLegend from "./RealityCheckLegend";
import type { RealityCheckResult } from "./RealityCheckResult";
import RealityCheckSummary from "./RealityCheckSummary";
import RealityCheckTable from "./RealityCheckTable";
import { LOADING } from "./realityCheckCopy";

export type RealityCheckRun =
	| { state: "running" }
	| { state: "answered"; result: RealityCheckResult }
	| { state: "failed"; message: string };

interface RealityCheckDialogProps {
	open: boolean;
	run: RealityCheckRun;
	unitName: string;
	onRunAgain: () => void;
	onClose: () => void;
}

interface RealityCheckRunContentProps {
	run: RealityCheckRun;
	unitName: string;
}

const RealityCheckRunContent: React.FC<
	Readonly<RealityCheckRunContentProps>
> = ({ run, unitName }) => {
	if (run.state === "running") {
		return null;
	}
	if (run.state === "failed") {
		return <Typography role="alert">{run.message}</Typography>;
	}
	return (
		<Stack spacing={3}>
			<RealityCheckSummary result={run.result} />
			<RealityCheckTable result={run.result} unitName={unitName} />
			<RealityCheckLegend />
		</Stack>
	);
};

const RealityCheckDialog: React.FC<Readonly<RealityCheckDialogProps>> = ({
	open,
	run,
	unitName,
	onRunAgain,
	onClose,
}) => {
	const theme = useTheme();
	const isNarrowScreen = useMediaQuery(theme.breakpoints.down("sm"));
	const titleId = useId();

	return (
		<Dialog
			open={open}
			onClose={onClose}
			fullWidth
			maxWidth="lg"
			fullScreen={isNarrowScreen}
			aria-labelledby={titleId}
		>
			<DialogTitle id={titleId} sx={{ pr: 6 }}>
				Forecast reality check
			</DialogTitle>
			<IconButton
				aria-label="Close"
				onClick={onClose}
				sx={{ position: "absolute", right: 8, top: 8 }}
			>
				<CloseIcon />
			</IconButton>
			<DialogContent dividers>
				{/* Kept mounted between runs: a screen reader announces a change to a live region it already knows, not a new one. */}
				<Stack
					role="status"
					direction="row"
					spacing={2}
					sx={{ alignItems: "center" }}
				>
					{run.state === "running" ? (
						<>
							<CircularProgress size={24} aria-hidden />
							<Typography>{LOADING}</Typography>
						</>
					) : null}
				</Stack>
				<RealityCheckRunContent run={run} unitName={unitName} />
			</DialogContent>
			<DialogActions>
				<Button onClick={onRunAgain} disabled={run.state === "running"}>
					Run again
				</Button>
				<Button onClick={onClose}>Close</Button>
			</DialogActions>
		</Dialog>
	);
};

export default RealityCheckDialog;
