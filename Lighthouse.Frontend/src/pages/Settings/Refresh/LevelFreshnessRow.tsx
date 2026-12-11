import Stack from "@mui/material/Stack";
import TextField from "@mui/material/TextField";
import Typography from "@mui/material/Typography";
import type React from "react";
import { useState } from "react";
import type { UnitLevel } from "../../../models/Mapping/UnitLevel";

const AT_LEAST_ONE_MINUTE = "At least 1 minute";

interface LevelFreshnessRowProps {
	levelId: UnitLevel;
	levelName: string;
	savedMinutes: number;
	onSave: (levelId: UnitLevel, maxAgeMinutes: number) => Promise<boolean>;
}

const isValidFreshness = (value: number) =>
	Number.isInteger(value) && value >= 1;

const LevelFreshnessRow: React.FC<LevelFreshnessRowProps> = ({
	levelId,
	levelName,
	savedMinutes,
	onSave,
}) => {
	const [draft, setDraft] = useState<string>(String(savedMinutes));
	const minutes = Number(draft);
	const refused = !isValidFreshness(minutes);

	const saveOnLeave = async () => {
		if (refused || minutes === savedMinutes) {
			return;
		}

		const saved = await onSave(levelId, minutes);
		if (!saved) {
			setDraft(String(savedMinutes));
		}
	};

	return (
		<Stack direction="row" spacing={1} sx={{ alignItems: "baseline" }}>
			<Typography>{`${levelName}: Refresh data that is older than`}</Typography>
			<TextField
				type="number"
				size="small"
				value={draft}
				onChange={(event) => setDraft(event.target.value)}
				onBlur={saveOnLeave}
				error={refused}
				helperText={refused ? AT_LEAST_ONE_MINUTE : undefined}
				data-testid={`data-freshness-${levelId}`}
				slotProps={{
					htmlInput: {
						min: 1,
						"aria-label": `${levelName} freshness in minutes`,
					},
				}}
			/>
			<Typography>minutes</Typography>
		</Stack>
	);
};

export default LevelFreshnessRow;
