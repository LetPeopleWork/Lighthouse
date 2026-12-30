import { Stack, TextField, Typography } from "@mui/material";
import type React from "react";
import { TEAM_LEVEL } from "../../../../../models/Mapping/UnitLevel";
import { FROZEN_NOTE } from "../frozenNote";
import { useRefusalWords, windowRefusalCopyFor } from "../reportRefusalCopy";
import type { ReportTypeStepProps } from "../reportTypeStepProps";
import {
	lengthOf,
	type ReportWindow,
	type ThenAndNowDraft,
	thenEndOf,
	thenRefusalOf,
	windowDaysOf,
	windowsOf,
	windowsRelationLineOf,
} from "./thenAndNowDraft";
import WindowLengthControl from "./WindowLengthControl";

const daysOf = (window: ReportWindow): string | null =>
	windowDaysOf(window.start, window.end);

/** Several units are picked last, and the windows ask for nothing of a unit's own. */
const NO_UNIT_YET = { level: TEAM_LEVEL, id: 0 } as const;

const ThenStep: React.FC<Readonly<ReportTypeStepProps<ThenAndNowDraft>>> = ({
	owner = NO_UNIT_YET,
	ownerName,
	templates,
	draft,
	onChange,
	disabled,
	windowPresets,
	forSeveralOwners = false,
	frozen = false,
}) => {
	const end = thenEndOf(draft, templates);
	const windows = windowsOf(draft, templates);
	const relationLine = windowsRelationLineOf(draft, templates);
	const refusalWordsFor = useRefusalWords(owner, ownerName);
	const refusal = frozen ? null : thenRefusalOf(draft, templates);
	const locked = disabled || frozen;

	return (
		<Stack spacing={2}>
			<TextField
				label="Then ends on"
				type="date"
				value={end}
				disabled={locked}
				onChange={(event) =>
					onChange({ ...draft, thenEnd: event.target.value })
				}
				slotProps={{
					inputLabel: { shrink: true },
					htmlInput: { max: templates.today },
				}}
			/>
			<WindowLengthControl
				owner={owner}
				presets={windowPresets}
				length={draft.thenLength}
				onChange={(thenLength) => onChange({ ...draft, thenLength })}
				disabled={locked}
				fieldLabel="Then length in days"
				presetsLabel="Then length presets"
				minimumLengthDays={templates.minimumLengthDays}
				customLabel={forSeveralOwners ? "" : "Custom:"}
				customChoice={forSeveralOwners}
			/>
			{windows !== null && (
				<>
					<Typography color="text.secondary">
						{`Then ${daysOf(windows.thenWindow)} (${windows.thenWindow.lengthDays} days)`}
						{frozen && ` · ${FROZEN_NOTE}`}
					</Typography>
					<Typography color="text.secondary">
						{`Now ${daysOf(windows.nowWindow)} (${windows.nowWindow.lengthDays} days, ends today)`}
					</Typography>
				</>
			)}
			{relationLine !== null && (
				<Typography color="text.secondary">{relationLine}</Typography>
			)}
			{refusal !== null && (
				<Typography color="error" role="alert">
					{windowRefusalCopyFor(
						refusal,
						refusalWordsFor(templates, lengthOf(draft.thenLength)),
					)}
				</Typography>
			)}
		</Stack>
	);
};

export default ThenStep;
