import { Typography } from "@mui/material";
import type React from "react";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import { useTerminology } from "../../../services/TerminologyContext";

/** What the line calls the things it counts; a Feature goes by the instance's own word. */
export type HiddenItemsWord = "item" | "feature";

interface HiddenItemsLineProps {
	count: number;
	word?: HiddenItemsWord;
}

const HiddenItemsLine: React.FC<HiddenItemsLineProps> = ({
	count,
	word = "item",
}) => {
	const { getTerm } = useTerminology();
	if (count === 0) return null;

	const [one, several] =
		word === "feature"
			? [getTerm(TERMINOLOGY_KEYS.FEATURE), getTerm(TERMINOLOGY_KEYS.FEATURES)]
			: ["item", "items"];

	return (
		<Typography variant="body2" color="text.secondary" sx={{ mt: 2 }}>
			{`${count} more ${count === 1 ? one : several} you can't open`}
		</Typography>
	);
};

export default HiddenItemsLine;
