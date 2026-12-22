import WarningAmberIcon from "@mui/icons-material/WarningAmber";
import Box from "@mui/material/Box";
import Button from "@mui/material/Button";
import Chip from "@mui/material/Chip";
import Stack from "@mui/material/Stack";
import Typography from "@mui/material/Typography";
import type React from "react";
import type { LevelWords } from "../../../models/Levels/LevelWords";
import type { IMappedLevel } from "../../../models/Mapping/ConnectionMapping";

/** The types one level of a connection lists, each removable, and the button that adds one. */
const LevelRow: React.FC<{
	level: IMappedLevel;
	words: LevelWords;
	onAdd: () => void;
	onRemove: (type: string) => void;
}> = ({ level, words, onAdd, onRemove }) => (
	<Box sx={{ mb: 2 }}>
		<Typography variant="subtitle2" component="h4" sx={{ mb: 1 }}>
			{`${words.unitSingular} level`}
		</Typography>
		<Stack direction="row" spacing={1} useFlexGap sx={{ flexWrap: "wrap" }}>
			{level.types.map((type) => (
				<Chip
					key={type.name}
					label={type.name}
					icon={type.onBothLevels ? <WarningAmberIcon /> : undefined}
					color={type.onBothLevels ? "warning" : "default"}
					onDelete={() => onRemove(type.name)}
				/>
			))}
			<Button size="small" onClick={onAdd}>
				+ Add type
			</Button>
		</Stack>
	</Box>
);

export default LevelRow;
