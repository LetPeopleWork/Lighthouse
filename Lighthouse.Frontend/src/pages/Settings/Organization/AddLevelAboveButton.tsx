import Box from "@mui/material/Box";
import Button from "@mui/material/Button";
import Typography from "@mui/material/Typography";
import type React from "react";
import type { ILevel } from "../../../models/Levels/Level";

const COULD_NOT_SAVE = "Could not save. Try again.";

/** Adds the level above back while the organisation works with the level where the work is done alone. */
const AddLevelAboveButton: React.FC<
	Readonly<{
		leaf: ILevel;
		isAdding: boolean;
		addFailed: boolean;
		onAdd: () => void;
	}>
> = ({ leaf, isAdding, addFailed, onAdd }) => (
	<Box sx={{ mt: 1 }}>
		<Button size="small" disabled={isAdding} onClick={onAdd}>
			{`+ Add a level above ${leaf.unitPlural}`}
		</Button>
		{addFailed && (
			<Typography variant="body2" color="error">
				{COULD_NOT_SAVE}
			</Typography>
		)}
	</Box>
);

export default AddLevelAboveButton;
