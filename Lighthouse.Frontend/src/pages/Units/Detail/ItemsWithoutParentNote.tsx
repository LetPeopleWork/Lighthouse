import Alert from "@mui/material/Alert";
import Box from "@mui/material/Box";
import Button from "@mui/material/Button";
import Typography from "@mui/material/Typography";
import type React from "react";
import type { FeatureListLook } from "../../../hooks/useFeatureList";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import { useTerminology } from "../../../services/TerminologyContext";

interface ItemsWithoutParentNoteProps {
	/** How many of the unit's items have no parent on the next level up; absent for a unit with no level above. */
	count: number | null | undefined;
	look: FeatureListLook;
	onRetry: () => void;
}

/**
 * Says how many of a unit's items have no parent on the next level up. It shares the list's look: nothing while the
 * list loads, so it never says zero, and one line with a Retry when the list cannot be loaded.
 */
const ItemsWithoutParentNote: React.FC<ItemsWithoutParentNoteProps> = ({
	count,
	look,
	onRetry,
}) => {
	const { getTerm } = useTerminology();

	if (look === "error") {
		return (
			<Box sx={{ display: "flex", alignItems: "center", gap: 1 }}>
				<Typography variant="body2" color="text.secondary">
					The note about items without a parent could not be loaded.
				</Typography>
				<Button
					size="small"
					onClick={onRetry}
					aria-label="Retry the note about items without a parent"
				>
					Retry
				</Button>
			</Box>
		);
	}

	if (look === "loading" || !count) {
		return null;
	}

	return (
		<Alert severity="info" sx={{ mb: 1 }}>
			{`${count} ${getTerm(TERMINOLOGY_KEYS.FEATURES)} have no parent on the next level up.`}
		</Alert>
	);
};

export default ItemsWithoutParentNote;
