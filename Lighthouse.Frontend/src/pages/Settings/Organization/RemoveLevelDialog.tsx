import Alert from "@mui/material/Alert";
import Button from "@mui/material/Button";
import Dialog from "@mui/material/Dialog";
import DialogActions from "@mui/material/DialogActions";
import DialogContent from "@mui/material/DialogContent";
import DialogContentText from "@mui/material/DialogContentText";
import type React from "react";
import { useId, useState } from "react";
import { COULD_NOT_SAVE } from "../../../components/Common/ConnectionMapping/couldNotSave";
import type { ILevel } from "../../../models/Levels/Level";
import { fireAndForget } from "../../../utils/fireAndForget";
import { removeLevelQuestion } from "./removeLevelQuestion";

interface RemoveLevelDialogProps {
	readonly level: ILevel;
	/** Every level the organisation holds, so the question can name what is left once this one is gone. */
	readonly levels: readonly ILevel[];
	readonly onRemove: () => Promise<void>;
	readonly onClose: () => void;
}

/** Asks before a level is removed; a failed removal keeps it open so the admin can try again. */
const RemoveLevelDialog: React.FC<RemoveLevelDialogProps> = ({
	level,
	levels,
	onRemove,
	onClose,
}) => {
	const questionId = useId();
	const [removing, setRemoving] = useState(false);
	const [failed, setFailed] = useState(false);

	const remove = async () => {
		setRemoving(true);
		setFailed(false);
		try {
			await onRemove();
			onClose();
		} catch {
			setFailed(true);
		} finally {
			setRemoving(false);
		}
	};

	return (
		<Dialog open onClose={onClose} aria-labelledby={questionId}>
			<DialogContent>
				<DialogContentText id={questionId}>
					{removeLevelQuestion(level, levels)}
				</DialogContentText>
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
					color="error"
					onClick={() => fireAndForget(remove())}
					disabled={removing}
				>
					Remove
				</Button>
			</DialogActions>
		</Dialog>
	);
};

export default RemoveLevelDialog;
