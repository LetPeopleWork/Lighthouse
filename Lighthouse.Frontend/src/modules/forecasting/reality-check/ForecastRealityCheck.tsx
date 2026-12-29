import InfoOutlinedIcon from "@mui/icons-material/InfoOutlined";
import { Box, Button, IconButton, Tooltip } from "@mui/material";
import type React from "react";
import { useTerminology } from "../../../services/TerminologyContext";
import RealityCheckDialog from "./RealityCheckDialog";
import { triggerExplanation } from "./realityCheckCopy";
import { useRealityCheck } from "./useRealityCheck";

interface ForecastRealityCheckProps {
	teamId: number;
	unitName: string;
	applyFilterOverride?: boolean;
}

const ForecastRealityCheck: React.FC<ForecastRealityCheckProps> = ({
	teamId,
	unitName,
	applyFilterOverride,
}) => {
	const { getTerm } = useTerminology();
	const { isOpen, run, openAndRun, startCheck, close } = useRealityCheck(
		teamId,
		applyFilterOverride,
	);

	return (
		<>
			<Box
				sx={{
					display: "flex",
					justifyContent: "flex-end",
					alignItems: "center",
					gap: 1,
				}}
			>
				<Tooltip title={triggerExplanation(getTerm)} describeChild>
					<IconButton aria-label="What does the reality check do?">
						<InfoOutlinedIcon fontSize="small" />
					</IconButton>
				</Tooltip>
				<Button variant="contained" onClick={openAndRun}>
					Run reality check
				</Button>
			</Box>
			<RealityCheckDialog
				open={isOpen}
				run={run}
				unitName={unitName}
				onRunAgain={startCheck}
				onClose={close}
			/>
		</>
	);
};

export default ForecastRealityCheck;
