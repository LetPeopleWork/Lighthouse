import Alert from "@mui/material/Alert";
import Button from "@mui/material/Button";
import Dialog from "@mui/material/Dialog";
import DialogActions from "@mui/material/DialogActions";
import DialogContent from "@mui/material/DialogContent";
import DialogTitle from "@mui/material/DialogTitle";
import Stack from "@mui/material/Stack";
import TextField from "@mui/material/TextField";
import type React from "react";
import { useId, useState } from "react";
import type { ILevel } from "../../../models/Levels/Level";
import type { ILevelNames } from "../../../models/Levels/LevelNames";
import { fireAndForget } from "../../../utils/fireAndForget";

const NEEDS_A_NAME = "Needs a name";

const COULD_NOT_SAVE = "Could not save. Try again.";

const THE_FOUR_NAMES: readonly { field: keyof ILevelNames; label: string }[] = [
	{ field: "unitSingular", label: "Unit (singular)" },
	{ field: "unitPlural", label: "Unit (plural)" },
	{ field: "itemSingular", label: "Item (singular)" },
	{ field: "itemPlural", label: "Item (plural)" },
];

interface RenameLevelDialogProps {
	readonly level: ILevel;
	readonly onSave: (names: ILevelNames) => Promise<void>;
	readonly onClose: () => void;
}

const isBlank = (name: string): boolean => name.trim() === "";

/** Renames a level's unit and item, singular and plural; it opens with the names the level holds. */
const RenameLevelDialog: React.FC<RenameLevelDialogProps> = ({
	level,
	onSave,
	onClose,
}) => {
	const titleId = useId();
	const [names, setNames] = useState<ILevelNames>({
		unitSingular: level.unitSingular,
		unitPlural: level.unitPlural,
		itemSingular: level.itemSingular,
		itemPlural: level.itemPlural,
	});
	const [saving, setSaving] = useState(false);
	const [failed, setFailed] = useState(false);

	const aNameIsMissing = THE_FOUR_NAMES.some(({ field }) =>
		isBlank(names[field]),
	);

	const save = async () => {
		setSaving(true);
		setFailed(false);
		try {
			await onSave(names);
			onClose();
		} catch {
			setFailed(true);
		} finally {
			setSaving(false);
		}
	};

	return (
		<Dialog open onClose={onClose} aria-labelledby={titleId}>
			<DialogTitle id={titleId}>{`Rename level ${level.ordinal}`}</DialogTitle>
			<DialogContent>
				<Stack spacing={2} sx={{ pt: 1 }}>
					{THE_FOUR_NAMES.map(({ field, label }) => (
						<TextField
							key={field}
							label={label}
							value={names[field]}
							onChange={(event) =>
								setNames((typed) => ({ ...typed, [field]: event.target.value }))
							}
							error={isBlank(names[field])}
							helperText={isBlank(names[field]) ? NEEDS_A_NAME : undefined}
							fullWidth
						/>
					))}
					{failed && <Alert severity="error">{COULD_NOT_SAVE}</Alert>}
				</Stack>
			</DialogContent>
			<DialogActions>
				<Button onClick={onClose}>Cancel</Button>
				<Button
					variant="contained"
					onClick={() => fireAndForget(save())}
					disabled={saving || aNameIsMissing}
				>
					Save
				</Button>
			</DialogActions>
		</Dialog>
	);
};

export default RenameLevelDialog;
