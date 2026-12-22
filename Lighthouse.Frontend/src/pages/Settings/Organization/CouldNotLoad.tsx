import WarningAmberIcon from "@mui/icons-material/WarningAmber";
import Box from "@mui/material/Box";
import Button from "@mui/material/Button";
import Typography from "@mui/material/Typography";
import type React from "react";
import { COULD_NOT_LOAD_THE_MAPPING } from "../../../components/Common/ConnectionMapping/connectionMappingWords";

const CouldNotLoad: React.FC<{ message?: string; onTryAgain: () => void }> = ({
	message = COULD_NOT_LOAD_THE_MAPPING,
	onTryAgain,
}) => (
	<Box sx={{ display: "flex", alignItems: "center", gap: 1, p: 2 }}>
		<WarningAmberIcon color="warning" fontSize="small" />
		<Typography variant="body2" color="text.secondary">
			{message}
		</Typography>
		<Button size="small" onClick={onTryAgain}>
			Try again
		</Button>
	</Box>
);

export default CouldNotLoad;
