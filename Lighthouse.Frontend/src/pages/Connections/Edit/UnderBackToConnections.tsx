import { Box, Container, Link } from "@mui/material";
import type React from "react";
import { Link as RouterLink } from "react-router";
import { connectionsTabPath } from "../../../models/Settings/settingsAreas";

// One block for the whole page: the app's main area is a flex row and would put the link beside the page.
const UnderBackToConnections: React.FC<{
	connectionsTerm: string;
	children: React.ReactNode;
}> = ({ connectionsTerm, children }) => (
	<Box sx={{ width: "100%" }}>
		<Container maxWidth={false} sx={{ mb: 1 }}>
			<Link component={RouterLink} to={connectionsTabPath()}>
				{`Back to ${connectionsTerm}`}
			</Link>
		</Container>
		{children}
	</Box>
);

export default UnderBackToConnections;
