import {
	Box,
	Divider,
	FormGroup,
	FormHelperText,
	Stack,
	TextField,
} from "@mui/material";
import type React from "react";
import { useState } from "react";
import MoveButtons from "../../../../../components/Common/MoveButtons/MoveButtons";
import { useTerminology } from "../../../../../services/TerminologyContext";
import type { ReportMetricKey } from "../../../models/Report";
import { metricNameOf } from "../../panels/reportPanelRegistry";
import { visuallyHidden } from "../../panels/ThenNowLineParts";
import { NO_SECTION_SHOWN } from "../reportRefusalCopy";
import type { ReportTypeStepProps } from "../reportTypeStepProps";
import MetricNumbersChoice from "./MetricNumbersChoice";
import { offeredNumbersOf, withNumberTicked } from "./metricNumbers";
import NotesInPdfChoice from "./NotesInPdfChoice";
import SectionRow from "./SectionRow";
import {
	isCaptured,
	listedMetricsOf,
	moveSection,
	shownMetricsOf,
	withMetricTicked,
} from "./sectionsDraft";
import {
	nameOf,
	notesInPdfOf,
	type ThenAndNowDraft,
	withAuthorNames,
	withNotesIncluded,
} from "./thenAndNowDraft";

const NAME_MAX_LENGTH = 200;

const SectionsStep: React.FC<
	Readonly<ReportTypeStepProps<ThenAndNowDraft>>
> = ({ templates, draft, onChange, disabled }) => {
	const { getTerm } = useTerminology();
	const shown = shownMetricsOf(draft, templates);
	const listed = listedMetricsOf(draft, templates);
	const [moveAnnouncement, setMoveAnnouncement] = useState("");

	const move = (key: ReportMetricKey, direction: "up" | "down") => {
		const moved = moveSection(draft, templates, key, direction);
		const places = listedMetricsOf(moved, templates);
		setMoveAnnouncement(
			`${metricNameOf(key, getTerm)} is now ${places.indexOf(key) + 1} of ${places.length}`,
		);
		onChange(moved);
	};

	return (
		<Stack spacing={2}>
			<FormGroup>
				<Stack divider={<Divider />}>
					{listed.map((key, position) => {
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
								moveButtons={
									<MoveButtons
										name={name}
										position={position}
										canMoveUp={!disabled && position > 0}
										canMoveDown={!disabled && position < listed.length - 1}
										onMoveUp={() => move(key, "up")}
										onMoveDown={() => move(key, "down")}
									/>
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
				</Stack>
				{shown.length === 0 && (
					<FormHelperText error>{NO_SECTION_SHOWN}</FormHelperText>
				)}
			</FormGroup>
			<Box role="status" sx={visuallyHidden}>
				{moveAnnouncement}
			</Box>
			<NotesInPdfChoice
				choice={notesInPdfOf(draft)}
				disabled={disabled}
				onInclude={(included) => onChange(withNotesIncluded(draft, included))}
				onNames={(named) => onChange(withAuthorNames(draft, named))}
			/>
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
