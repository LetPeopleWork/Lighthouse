import {
	Box,
	Checkbox,
	FormControlLabel,
	FormGroup,
	FormHelperText,
} from "@mui/material";
import type React from "react";
import { useId } from "react";
import type { ReportMetricKey } from "../../../models/Report";
import { metricNameOf } from "../../panels/reportPanelRegistry";
import { NO_NUMBER_SHOWN } from "../reportRefusalCopy";
import type { SectionSettingsProps } from "../sections/reportTypeSections";
import {
	lacksANumber,
	offeredNumbersOf,
	withNumberTicked,
} from "./metricNumbers";
import type { ThenAndNowDraft } from "./thenAndNowDraft";

/** Which of a metric's numbers its section shows; at least one has to stay ticked. */
const MetricNumbersChoice: React.FC<
	Readonly<SectionSettingsProps<ThenAndNowDraft>>
> = ({
	sectionId,
	draft,
	onChange,
	context: { templates, getTerm },
	disabled,
}) => {
	const missingId = useId();
	const key = sectionId as ReportMetricKey;
	const offered = offeredNumbersOf(draft, templates, key);
	if (offered.length === 0) return null;

	const isMissing = lacksANumber(offered);
	const tick = (number: string, ticked: boolean) =>
		onChange(withNumberTicked(draft, templates, key, number, ticked));

	return (
		<Box>
			<FormGroup
				row
				role="group"
				aria-label={metricNameOf(key, getTerm)}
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
								onChange={(event) => tick(number, event.target.checked)}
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
