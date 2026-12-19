import { Box, CircularProgress, Typography } from "@mui/material";
import type React from "react";

/** What a Delivery's details show while the words of its level are on their way, or when they could not be read. */
export const DeliveryItemWordsNotRead: React.FC<{
	status: "loading" | "failed";
	deliveryTerm: string;
}> = ({ status, deliveryTerm }) =>
	status === "loading" ? (
		<Box sx={{ p: 2, display: "flex", justifyContent: "center" }}>
			<CircularProgress size={24} />
		</Box>
	) : (
		<Typography variant="body2" color="text.secondary" sx={{ p: 2 }}>
			Could not load this {deliveryTerm}. Reload the page to try again.
		</Typography>
	);
