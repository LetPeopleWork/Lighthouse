import { FormControlLabel, Switch } from "@mui/material";
import { type ChangeEvent, type ReactElement, useState } from "react";
import { TERMINOLOGY_KEYS } from "../../../../models/TerminologyKeys";
import { useTerminology } from "../../../../services/TerminologyContext";
import ShownChoice from "../ShownChoice";

export interface ThroughputChartFilterToggleProps {
	readonly isPremium: boolean;
	readonly hasFilter: boolean;
	/** Given by a chart that keeps the choice itself; without it the switch keeps its own. */
	readonly filtered?: boolean;
	/** Without it there is no switch to draw, only the words for a filtered chart. */
	readonly onChange?: (filtered: boolean) => void;
}

const ThroughputChartFilterToggle = ({
	isPremium,
	hasFilter,
	filtered,
	onChange,
}: ThroughputChartFilterToggleProps): ReactElement | null => {
	const [ownFiltered, setOwnFiltered] = useState(false);
	const { getTerm } = useTerminology();
	const throughputTerm = getTerm(TERMINOLOGY_KEYS.THROUGHPUT);

	if (!onChange) {
		return filtered ? (
			<ShownChoice>{`Filtered ${throughputTerm}`}</ShownChoice>
		) : null;
	}

	if (!isPremium || !hasFilter) {
		return null;
	}

	const handleChange = (
		_event: ChangeEvent<HTMLInputElement>,
		next: boolean,
	) => {
		setOwnFiltered(next);
		onChange(next);
	};

	return (
		<FormControlLabel
			control={
				<Switch
					checked={filtered ?? ownFiltered}
					onChange={handleChange}
					size="small"
				/>
			}
			label={`Use filtered ${throughputTerm}`}
			sx={{ m: 0 }}
		/>
	);
};

export default ThroughputChartFilterToggle;
