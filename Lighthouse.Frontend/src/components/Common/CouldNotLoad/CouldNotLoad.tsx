import WarningAmberIcon from "@mui/icons-material/WarningAmber";
import Box from "@mui/material/Box";
import Button from "@mui/material/Button";
import Typography from "@mui/material/Typography";
import type React from "react";

interface CouldNotLoadProps {
	message: string;
	buttonText?: string;
	/** Left out when reading again cannot help. */
	onTryAgain?: () => void;
}

const CouldNotLoad: React.FC<CouldNotLoadProps> = ({
	message,
	buttonText = "Try again",
	onTryAgain,
}) => (
	<Box sx={{ display: "flex", alignItems: "center", gap: 1, p: 2 }}>
		<WarningAmberIcon color="warning" fontSize="small" />
		<Typography variant="body2" color="text.secondary">
			{message}
		</Typography>
		{onTryAgain && (
			<Button size="small" onClick={onTryAgain}>
				{buttonText}
			</Button>
		)}
	</Box>
);

export default CouldNotLoad;
