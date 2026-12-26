import {
	Box,
	Checkbox,
	FormControlLabel,
	FormGroup,
	FormHelperText,
} from "@mui/material";
import type React from "react";
import { useId } from "react";
import { NO_NUMBER_SHOWN } from "../reportRefusalCopy";
import { lacksANumber, type OfferedNumber } from "./sectionsDraft";

interface MetricNumbersChoiceProps {
	/** The metric the numbers belong to, which names their group. */
	name: string;
	offered: readonly OfferedNumber[];
	disabled: boolean;
	onTick: (number: string, ticked: boolean) => void;
}

/** Which of a metric's numbers its section shows; at least one has to stay ticked. */
const MetricNumbersChoice: React.FC<Readonly<MetricNumbersChoiceProps>> = ({
	name,
	offered,
	disabled,
	onTick,
}) => {
	const missingId = useId();
	const isMissing = lacksANumber(offered);

	return (
		<Box>
			<FormGroup
				row
				role="group"
				aria-label={name}
				aria-describedby={isMissing ? missingId : undefined}
			>
				{offered.map(({ number, label, ticked }) => (
					<FormControlLabel
						key={number}
						label={label}
						control={
							<Checkbox
								size="small"
								checked={ticked}
								disabled={disabled}
								onChange={(event) => onTick(number, event.target.checked)}
							/>
						}
					/>
				))}
			</FormGroup>
			{isMissing && (
				<FormHelperText id={missingId} error sx={{ mt: 0 }}>
					{NO_NUMBER_SHOWN}
				</FormHelperText>
			)}
		</Box>
	);
};

export default MetricNumbersChoice;
