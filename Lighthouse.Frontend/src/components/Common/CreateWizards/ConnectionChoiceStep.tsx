import { Box, Button, Typography } from "@mui/material";
import type React from "react";
import type { IWorkTrackingSystemConnection } from "../../../models/WorkTracking/WorkTrackingSystemConnection";

interface ConnectionChoiceStepProps {
	connections: IWorkTrackingSystemConnection[];
	/** The lower-case word of the unit being created. */
	unitWord: string | undefined;
	/** What an empty list says; given only once the connections have been read. */
	noConnectionCanFillText?: string;
	onSelectConnection: (connection: IWorkTrackingSystemConnection) => void;
}

const askingFor = (unitWord: string | undefined): string =>
	unitWord
		? `Select the connection to use for this ${unitWord}:`
		: "Select the connection to use:";

const ConnectionChoiceStep: React.FC<ConnectionChoiceStepProps> = ({
	connections,
	unitWord,
	noConnectionCanFillText,
	onSelectConnection,
}) => (
	<Box sx={{ display: "flex", flexDirection: "column", gap: 2, mt: 2 }}>
		<Typography variant="body1">
			{connections.length === 0 && noConnectionCanFillText !== undefined
				? noConnectionCanFillText
				: askingFor(unitWord)}
		</Typography>
		{connections.map((connection) => (
			<Button
				key={connection.id}
				variant="outlined"
				onClick={() => onSelectConnection(connection)}
				sx={{ justifyContent: "flex-start", textTransform: "none" }}
			>
				{connection.name}
			</Button>
		))}
	</Box>
);

export default ConnectionChoiceStep;
