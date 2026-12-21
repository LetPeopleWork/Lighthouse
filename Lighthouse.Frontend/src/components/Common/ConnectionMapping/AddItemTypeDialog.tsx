import Alert from "@mui/material/Alert";
import Button from "@mui/material/Button";
import Dialog from "@mui/material/Dialog";
import DialogActions from "@mui/material/DialogActions";
import DialogContent from "@mui/material/DialogContent";
import DialogContentText from "@mui/material/DialogContentText";
import DialogTitle from "@mui/material/DialogTitle";
import TextField from "@mui/material/TextField";
import type React from "react";
import { useId, useState } from "react";
import { itemTypeSpellingKey } from "../../../models/Mapping/ConnectionMapping";
import { fireAndForget } from "../../../utils/fireAndForget";
import {
	alreadyOnThisLevelLine,
	couldReadItLine,
	NEEDS_A_NAME,
} from "./connectionMappingWords";
import { COULD_NOT_SAVE } from "./couldNotSave";

interface AddItemTypeDialogProps {
	readonly unitSingular: string;
	readonly unitPlural: string;
	readonly unitCount: number;
	/** The types the level lists already, which cannot be added again in any spelling. */
	readonly listed: readonly string[];
	readonly onAdd: (type: string) => Promise<void>;
	readonly onClose: () => void;
}

const whyNotAddable = (
	type: string,
	listed: readonly string[],
): string | undefined => {
	if (type === "") {
		return NEEDS_A_NAME;
	}
	const held = listed.find(
		(each) => itemTypeSpellingKey(each) === itemTypeSpellingKey(type),
	);
	return held === undefined ? undefined : alreadyOnThisLevelLine(held);
};

/** Adds a type to one level; no unit reads it until the unit ticks it. A failed add keeps the dialog open. */
const AddItemTypeDialog: React.FC<AddItemTypeDialogProps> = ({
	unitSingular,
	unitPlural,
	unitCount,
	listed,
	onAdd,
	onClose,
}) => {
	const titleId = useId();
	const [name, setName] = useState("");
	const [saving, setSaving] = useState(false);
	const [failed, setFailed] = useState(false);
	const type = name.trim();
	const refusal = whyNotAddable(type, listed);

	const add = async () => {
		setSaving(true);
		setFailed(false);
		try {
			await onAdd(type);
			onClose();
		} catch {
			setFailed(true);
		} finally {
			setSaving(false);
		}
	};

	return (
		<Dialog open onClose={onClose} aria-labelledby={titleId}>
			<DialogTitle
				id={titleId}
			>{`Add a type to the ${unitSingular} level`}</DialogTitle>
			<DialogContent>
				<DialogContentText>
					{couldReadItLine(unitCount, unitPlural)}
				</DialogContentText>
				<TextField
					autoFocus
					fullWidth
					margin="dense"
					label="Type"
					value={name}
					onChange={(event) => setName(event.target.value)}
					error={refusal !== undefined && name !== ""}
					helperText={refusal}
				/>
				{failed && (
					<Alert severity="error" sx={{ mt: 2 }}>
						{COULD_NOT_SAVE}
					</Alert>
				)}
			</DialogContent>
			<DialogActions>
				<Button onClick={onClose}>Cancel</Button>
				<Button
					variant="contained"
					onClick={() => fireAndForget(add())}
					disabled={saving || refusal !== undefined}
				>
					Add
				</Button>
			</DialogActions>
		</Dialog>
	);
};

export default AddItemTypeDialog;
