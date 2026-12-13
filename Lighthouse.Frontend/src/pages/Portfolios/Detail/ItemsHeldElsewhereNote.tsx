import Alert from "@mui/material/Alert";
import Box from "@mui/material/Box";
import Button from "@mui/material/Button";
import Typography from "@mui/material/Typography";
import type React from "react";
import type { FeatureListLook } from "../../../hooks/useFeatureList";
import type { IItemHeldElsewhere } from "../../../models/FeatureList";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import { useTerminology } from "../../../services/TerminologyContext";

const NO_ACCESS = "(no access)";

interface ItemsHeldElsewhereNoteProps {
	items: IItemHeldElsewhere[] | undefined;
	look: FeatureListLook;
	onRetry: () => void;
}

/** The reference ids of the items each holder has, in the order the answer lists them; a holder the reader may not see is not named. */
export const byHolder = (
	items: IItemHeldElsewhere[],
): { holder: string; referenceIds: string[] }[] => {
	const groups = new Map<string, string[]>();
	for (const item of items) {
		const holder = item.holderName ?? NO_ACCESS;
		groups.set(holder, [...(groups.get(holder) ?? []), item.referenceId]);
	}
	return [...groups].map(([holder, referenceIds]) => ({
		holder,
		referenceIds,
	}));
};

/**
 * Says which items the upper unit's query returns that another unit holds, so the reader knows why they are not in the
 * list. While the list loads it shows nothing, so it never says zero.
 */
const ItemsHeldElsewhereNote: React.FC<ItemsHeldElsewhereNoteProps> = ({
	items,
	look,
	onRetry,
}) => {
	const { getTerm } = useTerminology();

	if (look === "error") {
		return (
			<Box sx={{ display: "flex", alignItems: "center", gap: 1 }}>
				<Typography variant="body2" color="text.secondary">
					The note about items another unit holds could not be loaded.
				</Typography>
				<Button
					size="small"
					onClick={onRetry}
					aria-label="Retry the note about items another unit holds"
				>
					Retry
				</Button>
			</Box>
		);
	}

	if (look === "loading" || items === undefined || items.length === 0) {
		return null;
	}

	return (
		<Alert severity="info" sx={{ mb: 1 }}>
			{`${items.length} ${getTerm(TERMINOLOGY_KEYS.FEATURES)} your query returns belong to another ${getTerm(TERMINOLOGY_KEYS.PORTFOLIO)}.`}
			{byHolder(items).map(({ holder, referenceIds }) => (
				<Box component="span" key={holder} sx={{ ml: 3 }}>
					{`${referenceIds.join(", ")} -> ${holder}`}
				</Box>
			))}
		</Alert>
	);
};

export default ItemsHeldElsewhereNote;
