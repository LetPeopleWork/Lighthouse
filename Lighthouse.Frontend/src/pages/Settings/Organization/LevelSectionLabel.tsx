import Typography from "@mui/material/Typography";
import type React from "react";

/** The small heading over one group of settings inside a level's box, one step below the level's name. */
const LevelSectionLabel: React.FC<{ children: React.ReactNode }> = ({
	children,
}) => (
	<Typography
		variant="caption"
		color="text.secondary"
		component="h5"
		sx={{ display: "block", mt: 1 }}
	>
		{children}
	</Typography>
);

export default LevelSectionLabel;
