import { Typography } from "@mui/material";
import type React from "react";

/** What a chart shows, said where a reader who cannot choose would find the selector. */
const ShownChoice: React.FC<Readonly<{ children: React.ReactNode }>> = ({
	children,
}) => (
	<Typography variant="body2" color="text.secondary">
		{children}
	</Typography>
);

export default ShownChoice;
