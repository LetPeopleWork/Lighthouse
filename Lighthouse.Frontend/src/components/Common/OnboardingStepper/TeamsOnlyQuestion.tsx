import { Box, Button, Typography } from "@mui/material";
import type React from "react";
import { useState } from "react";
import type { ILevel } from "../../../models/Levels/Level";
import { fireAndForget } from "../../../utils/fireAndForget";

interface TeamsOnlyQuestionProps {
	/** The two levels, in whatever order they arrive. */
	levels: readonly [ILevel, ILevel];
	onKeepBothLevels: () => void;
	onTeamsOnly: () => Promise<void>;
}

const TeamsOnlyQuestion: React.FC<TeamsOnlyQuestionProps> = ({
	levels,
	onKeepBothLevels,
	onTeamsOnly,
}) => {
	const [lower, upper] =
		levels[0].ordinal < levels[1].ordinal ? levels : [levels[1], levels[0]];
	const [isRemoving, setIsRemoving] = useState(false);
	const [removalFailed, setRemovalFailed] = useState(false);

	const chooseTeamsOnly = async () => {
		setIsRemoving(true);
		setRemovalFailed(false);
		try {
			await onTeamsOnly();
		} catch {
			setRemovalFailed(true);
		} finally {
			setIsRemoving(false);
		}
	};

	return (
		<Box
			sx={{
				mt: 2,
				display: "flex",
				flexDirection: "column",
				alignItems: "center",
				gap: 1,
			}}
		>
			<Typography variant="body2">
				{`Do you also group ${lower.unitPlural} into ${upper.unitPlural}?`}
			</Typography>
			<Box sx={{ display: "flex", gap: 1, flexWrap: "wrap" }}>
				<Button
					variant="outlined"
					size="small"
					disabled={isRemoving}
					onClick={onKeepBothLevels}
				>
					{`Yes, ${lower.unitPlural} and ${upper.unitPlural}`}
				</Button>
				<Button
					variant="outlined"
					size="small"
					disabled={isRemoving}
					onClick={() => fireAndForget(chooseTeamsOnly())}
				>
					{`${lower.unitPlural} only — you can add the level above later in Organization.`}
				</Button>
			</Box>
			{removalFailed && (
				<Typography variant="body2" color="error">
					Could not save. Try again.
				</Typography>
			)}
		</Box>
	);
};

export default TeamsOnlyQuestion;
