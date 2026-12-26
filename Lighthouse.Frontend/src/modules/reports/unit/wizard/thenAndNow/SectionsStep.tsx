import { FormGroup, FormHelperText, Stack, TextField } from "@mui/material";
import type React from "react";
import { useTerminology } from "../../../../../services/TerminologyContext";
import { metricNameOf } from "../../panels/reportPanelRegistry";
import { NO_SECTION_SHOWN } from "../reportRefusalCopy";
import type { ReportTypeStepProps } from "../reportTypes";
import MetricNumbersChoice from "./MetricNumbersChoice";
import SectionRow from "./SectionRow";
import {
	isCaptured,
	offeredMetricsOf,
	offeredNumbersOf,
	shownMetricsOf,
	withMetricTicked,
	withNumberTicked,
} from "./sectionsDraft";
import { nameOf, type ThenAndNowDraft } from "./thenAndNowDraft";

const NAME_MAX_LENGTH = 200;

const SectionsStep: React.FC<
	Readonly<ReportTypeStepProps<ThenAndNowDraft>>
> = ({ templates, draft, onChange, disabled }) => {
	const { getTerm } = useTerminology();
	const shown = shownMetricsOf(draft, templates);

	return (
		<Stack spacing={2}>
			<FormGroup>
				{offeredMetricsOf(templates).map((key) => {
					const name = metricNameOf(key, getTerm);
					const isShown = shown.includes(key);
					const offered = offeredNumbersOf(draft, templates, key);
					return (
						<SectionRow
							key={key}
							name={name}
							ticked={isShown}
							captured={isCaptured(draft, key)}
							disabled={disabled}
							onTick={(ticked) =>
								onChange(withMetricTicked(draft, templates, key, ticked))
							}
						>
							{isShown && offered.length > 0 && (
								<MetricNumbersChoice
									name={name}
									offered={offered}
									disabled={disabled}
									onTick={(number, ticked) =>
										onChange(
											withNumberTicked(draft, templates, key, number, ticked),
										)
									}
								/>
							)}
						</SectionRow>
					);
				})}
				{shown.length === 0 && (
					<FormHelperText error>{NO_SECTION_SHOWN}</FormHelperText>
				)}
			</FormGroup>
			<TextField
				label="Name"
				value={nameOf(draft, templates)}
				disabled={disabled}
				slotProps={{ htmlInput: { maxLength: NAME_MAX_LENGTH } }}
				onChange={(event) => onChange({ ...draft, name: event.target.value })}
			/>
		</Stack>
	);
};

export default SectionsStep;
