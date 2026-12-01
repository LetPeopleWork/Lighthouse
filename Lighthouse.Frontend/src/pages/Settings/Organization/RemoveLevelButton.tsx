import Button from "@mui/material/Button";
import Tooltip from "@mui/material/Tooltip";
import type React from "react";
import type { ILevel } from "../../../models/Levels/Level";
import type { LevelRemoval } from "./useLevelAboveChanges";

// A count the levels read did not give is not taken for an empty level: the server stays the judge.
const whyItCannotBeRemoved = (level: ILevel): string | undefined => {
	if (level.unitCount === undefined) {
		return "";
	}
	return level.unitCount > 0
		? `Delete the ${level.unitCount} ${level.unitPlural} first to remove this level.`
		: undefined;
};

/** The Remove button on a level's row, disabled with its reason while the level still holds units. */
const RemoveLevelButton: React.FC<
	Readonly<{ level: ILevel; removal: LevelRemoval }>
> = ({ level, removal }) => {
	const reason = whyItCannotBeRemoved(level);
	return (
		<Tooltip title={reason ?? ""}>
			<span>
				<Button
					size="small"
					color="error"
					disabled={reason !== undefined || removal.isSaving}
					onClick={() => removal.onRemove(level)}
				>
					Remove
				</Button>
			</span>
		</Tooltip>
	);
};

export default RemoveLevelButton;
