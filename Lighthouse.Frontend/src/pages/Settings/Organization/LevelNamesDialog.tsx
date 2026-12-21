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
import { COULD_NOT_SAVE } from "../../../components/Common/ConnectionMapping/couldNotSave";
import type { ILevelNames } from "../../../models/Levels/LevelNames";
import { fireAndForget } from "../../../utils/fireAndForget";
import { ITEM_NAME_TIP, NAME_TIP } from "./levelNameTips";

const NEEDS_A_NAME = "Needs a name";

const THE_FOUR_NAMES: readonly {
	field: keyof ILevelNames;
	label: string;
	tip?: string;
}[] = [
	{ field: "unitSingular", label: "Name (singular)", tip: NAME_TIP },
	{ field: "unitPlural", label: "Name (plural)" },
	{ field: "itemSingular", label: "Item name (singular)", tip: ITEM_NAME_TIP },
	{ field: "itemPlural", label: "Item name (plural)" },
];

interface LevelNamesDialogProps {
	readonly title: string;
	readonly initialNames: ILevelNames;
	readonly actionLabel: string;
	readonly onSave: (names: ILevelNames) => Promise<void>;
	readonly onClose: () => void;
	/** The text shown when the save is refused; by default the general could-not-save line. */
	readonly describeFailure?: (error: unknown) => string;
}

const isBlank = (name: string): boolean => name.trim() === "";

/** The four names of a level, its unit and its item, singular and plural, as typed; the action saves them all. */
const LevelNamesDialog: React.FC<LevelNamesDialogProps> = ({
	title,
	initialNames,
	actionLabel,
	onSave,
	onClose,
	describeFailure = () => COULD_NOT_SAVE,
}) => {
	const titleId = useId();
	const [names, setNames] = useState<ILevelNames>(initialNames);
	const [saving, setSaving] = useState(false);
	const [failure, setFailure] = useState<string | undefined>(undefined);

	const aNameIsMissing = THE_FOUR_NAMES.some(({ field }) =>
		isBlank(names[field]),
	);

	const save = async () => {
		setSaving(true);
		setFailure(undefined);
		try {
			await onSave(names);
			onClose();
		} catch (error) {
			setFailure(describeFailure(error));
		} finally {
			setSaving(false);
		}
	};

	return (
		<Dialog open onClose={onClose} aria-labelledby={titleId}>
			<DialogTitle id={titleId}>{title}</DialogTitle>
			<DialogContent>
				<Stack spacing={2} sx={{ pt: 1 }}>
					{THE_FOUR_NAMES.map(({ field, label, tip }) => (
						<TextField
							key={field}
							label={label}
							value={names[field]}
							onChange={(event) =>
								setNames((typed) => ({ ...typed, [field]: event.target.value }))
							}
							error={isBlank(names[field])}
							helperText={isBlank(names[field]) ? NEEDS_A_NAME : tip}
							fullWidth
						/>
					))}
					{failure && <Alert severity="error">{failure}</Alert>}
				</Stack>
			</DialogContent>
			<DialogActions>
				<Button onClick={onClose}>Cancel</Button>
				<Button
					variant="contained"
					onClick={() => fireAndForget(save())}
					disabled={saving || aNameIsMissing}
				>
					{actionLabel}
				</Button>
			</DialogActions>
		</Dialog>
	);
};

export default LevelNamesDialog;
