import { Alert } from "@mui/material";
import Grid from "@mui/material/Grid";
import { useQuery } from "@tanstack/react-query";
import type React from "react";
import { useContext } from "react";
import { useWords } from "../../../hooks/useWords";
import {
	UNNAMED_ITEM_WORDS,
	UNNAMED_UNIT_WORDS,
} from "../../../models/Levels/wordsOfLevel";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";

interface UnitSizeNoteProps {
	readonly level: number;
	readonly unitId: number;
}

/** Says when the unit holds more items than its pages handle quickly, or that its size could not be read. Never blocks anything. */
const UnitSizeNote: React.FC<UnitSizeNoteProps> = ({ level, unitId }) => {
	const { unitService } = useContext(ApiServiceContext);
	const { unit: unitWordsOn, item } = useWords();
	const unitWords = unitWordsOn(level) ?? UNNAMED_UNIT_WORDS;
	const itemWords = item(level) ?? UNNAMED_ITEM_WORDS;
	const size = useQuery({
		queryKey: ["unitSize", level, unitId],
		queryFn: () => unitService.getUnitSize(level, unitId),
		enabled: unitId > 0,
		retry: false,
		staleTime: 0,
	});

	const unit = unitWords.unitSingular;
	const features = itemWords.itemPlural;

	let message: string | null = null;
	if (size.isError) {
		message = `Couldn't check this ${unit}'s size.`;
	} else if (size.data?.isOverThreshold) {
		message = `This ${unit} holds ${size.data.featureCount} ${features} (as of its last update). Above ${size.data.threshold}, its pages and forecasts get slower. If you don't plan with all of them, narrow the query.`;
	}

	if (message === null) {
		return null;
	}

	return (
		<Grid size={{ xs: 12 }}>
			<Alert severity="info">{message}</Alert>
		</Grid>
	);
};

export default UnitSizeNote;
