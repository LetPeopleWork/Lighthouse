import InfoOutlinedIcon from "@mui/icons-material/InfoOutlined";
import IconButton from "@mui/material/IconButton";
import Tooltip from "@mui/material/Tooltip";
import type React from "react";

/** The info icon beside a column header; it explains the column on hover, focus or click. */
const LevelNameTipButton: React.FC<{
	readonly column: string;
	readonly tip: string;
}> = ({ column, tip }) => (
	<Tooltip title={tip}>
		<IconButton size="small" aria-label={`About ${column}`}>
			<InfoOutlinedIcon fontSize="inherit" />
		</IconButton>
	</Tooltip>
);

export default LevelNameTipButton;
