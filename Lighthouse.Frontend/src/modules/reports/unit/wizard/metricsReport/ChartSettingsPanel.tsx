import {
	Button,
	Checkbox,
	CircularProgress,
	FormControlLabel,
	FormGroup,
	FormLabel,
	MenuItem,
	Stack,
	TextField,
	Typography,
} from "@mui/material";
import type React from "react";
import { TERMINOLOGY_KEYS } from "../../../../../models/TerminologyKeys";
import { useAskAgain, useChartUnit } from "../../../../flow-metrics";
import {
	PERCENTILES_OFFERED,
	type StoredChartSettings,
} from "../../metricsReport/reportChartSettings";
import {
	ageSourceWords,
	STATE_WORDS,
	sizeAxisWords,
} from "../../metricsReport/sectionName";
import type { SectionSettingsProps } from "../sections/reportTypeSections";
import { type MetricsReportDraft, withSection } from "./metricsReportDraft";

const TITLE_MAX_LENGTH = 200;
const DEFAULT_CYCLE_TIME = 0;

interface Fields {
	readonly offered: readonly string[];
	readonly settings: StoredChartSettings;
	readonly set: (change: StoredChartSettings) => void;
	readonly disabled: boolean;
	readonly getTerm: (key: string) => string;
}

const Ticked: React.FC<{
	readonly label: string;
	readonly checked: boolean;
	readonly disabled: boolean;
	readonly onChange: (checked: boolean) => void;
}> = ({ label, checked, disabled, onChange }) => (
	<FormControlLabel
		label={label}
		disabled={disabled}
		control={
			<Checkbox
				checked={checked}
				onChange={(event) => onChange(event.target.checked)}
			/>
		}
	/>
);

/** The choices that need nothing from the unit. A box is ticked as the chart starts until the section says otherwise. */
const OwnChoices: React.FC<
	Fields & { readonly isSleShownAtFirst: boolean }
> = ({ offered, settings, set, disabled, getTerm, isSleShownAtFirst }) => {
	const lines: readonly number[] =
		settings.percentileLines ?? PERCENTILES_OFFERED;
	const states: readonly string[] = settings.states ?? ["done"];
	return (
		<>
			{offered.includes("sleLine") && (
				<Ticked
					label={`${getTerm(TERMINOLOGY_KEYS.SLE)} line`}
					checked={settings.sleLine ?? isSleShownAtFirst}
					disabled={disabled}
					onChange={(sleLine) => set({ sleLine })}
				/>
			)}
			{offered.includes("percentileLines") && (
				<FormGroup row aria-label="Percentiles" sx={{ alignItems: "center" }}>
					<FormLabel sx={{ mr: 2 }}>Percentiles</FormLabel>
					{PERCENTILES_OFFERED.map((line) => (
						<Ticked
							key={line}
							label={`${line}%`}
							checked={lines.includes(line)}
							disabled={disabled}
							onChange={(checked) =>
								set({
									percentileLines: PERCENTILES_OFFERED.filter((other) =>
										other === line ? checked : lines.includes(other),
									),
								})
							}
						/>
					))}
				</FormGroup>
			)}
			{offered.includes("hideOutliers") && (
				<Ticked
					label="Hide outliers"
					checked={settings.hideOutliers ?? true}
					disabled={disabled}
					onChange={(hideOutliers) => set({ hideOutliers })}
				/>
			)}
			{offered.includes("ageLinesFrom") && (
				<TextField
					select
					label="Percentile lines from"
					value={settings.ageLinesFrom ?? "cycle-time"}
					disabled={disabled}
					onChange={(event) => set({ ageLinesFrom: event.target.value })}
				>
					{["cycle-time", "work-item-age"].map((source) => (
						<MenuItem key={source} value={source}>
							{ageSourceWords(source, getTerm)}
						</MenuItem>
					))}
				</TextField>
			)}
			{offered.includes("background") && (
				<Ticked
					label="Pace percentiles"
					checked={settings.background === "pace-percentiles"}
					disabled={disabled}
					onChange={(isOn) =>
						set({ background: isOn ? "pace-percentiles" : "off" })
					}
				/>
			)}
			{offered.includes("states") && (
				<FormGroup row aria-label="States" sx={{ alignItems: "center" }}>
					<FormLabel sx={{ mr: 2 }}>States</FormLabel>
					{Object.entries(STATE_WORDS).map(([state, words]) => (
						<Ticked
							key={state}
							label={words}
							checked={states.includes(state)}
							// A chart of no state would show nothing, so the last one stays.
							disabled={
								disabled || (states.length === 1 && states[0] === state)
							}
							onChange={(checked) =>
								set({
									states: Object.keys(STATE_WORDS).filter((other) =>
										other === state ? checked : states.includes(other),
									),
								})
							}
						/>
					))}
				</FormGroup>
			)}
		</>
	);
};

/** The choices that depend on what the unit has set up. */
const ChoicesOfTheUnit: React.FC<
	Fields & { readonly level: number; readonly number: number }
> = ({ offered, settings, set, disabled, getTerm, level, number }) => {
	const { unit, status } = useChartUnit({ level, number });
	const askAgain = useAskAgain({ level, number });

	if (status === "error") {
		return (
			<Stack direction="row" spacing={1} sx={{ alignItems: "center" }}>
				<Typography color="text.secondary">Could not load.</Typography>
				<Button onClick={askAgain}>Retry</Button>
			</Stack>
		);
	}
	if (unit === null) {
		return <CircularProgress size={20} aria-label="Loading" />;
	}

	// The lowest level has nothing below its items, so it has no estimates to draw against.
	const hasEstimates = level > 1 && unit.hasEstimates === true;
	const definitions = unit.cycleTimeDefinitions ?? [];
	return (
		<>
			{offered.includes("namedCycleTime") && definitions.length > 0 && (
				<TextField
					select
					label={getTerm(TERMINOLOGY_KEYS.CYCLE_TIME)}
					value={settings.namedCycleTime ?? DEFAULT_CYCLE_TIME}
					disabled={disabled}
					onChange={(event) => {
						const chosen = Number(event.target.value);
						set({
							namedCycleTime: chosen === DEFAULT_CYCLE_TIME ? null : chosen,
						});
					}}
				>
					<MenuItem value={DEFAULT_CYCLE_TIME}>Default</MenuItem>
					{definitions.map(({ id, name }) => (
						<MenuItem key={id} value={id}>
							{name}
						</MenuItem>
					))}
				</TextField>
			)}
			{offered.includes("sizeAgainst") && (
				<TextField
					select
					label="Size against"
					value={
						settings.sizeAgainst ?? (hasEstimates ? "estimate" : "cycle-time")
					}
					disabled={disabled}
					onChange={(event) => set({ sizeAgainst: event.target.value })}
				>
					{["estimate", "cycle-time", "closed-date"]
						.filter(
							(axis) =>
								axis !== "estimate" ||
								hasEstimates ||
								settings.sizeAgainst === "estimate",
						)
						.map((axis) => (
							<MenuItem key={axis} value={axis}>
								{sizeAxisWords(axis, getTerm)}
							</MenuItem>
						))}
				</TextField>
			)}
		</>
	);
};

/** The title of one section of a metrics report, and what its chart shows. */
const ChartSettingsPanel: React.FC<
	Readonly<SectionSettingsProps<MetricsReportDraft>>
> = ({ sectionId, draft, onChange, context, disabled }) => {
	const section = draft.sections.find(({ id }) => id === sectionId);
	if (section === undefined) return null;

	const offered =
		context.templates.templates
			.find(({ templateKey }) => templateKey === "metrics")
			?.charts?.find(({ key }) => key === section.chart)?.settings ?? [];
	const settings = section.settings ?? {};
	const fields: Fields = {
		offered,
		settings,
		disabled,
		getTerm: context.getTerm,
		set: (change) =>
			onChange(
				withSection(draft, sectionId, {
					settings: { ...settings, ...change },
				}),
			),
	};
	const asksTheUnit =
		offered.includes("namedCycleTime") || offered.includes("sizeAgainst");

	return (
		<Stack spacing={2} sx={{ alignItems: "flex-start" }}>
			<TextField
				label="Title"
				fullWidth
				value={section.title ?? ""}
				disabled={disabled}
				slotProps={{ htmlInput: { maxLength: TITLE_MAX_LENGTH } }}
				onChange={(event) =>
					onChange(withSection(draft, sectionId, { title: event.target.value }))
				}
			/>
			<OwnChoices
				{...fields}
				isSleShownAtFirst={section.chart === "cycle-time-scatterplot"}
			/>
			{asksTheUnit && context.unit && (
				<ChoicesOfTheUnit
					{...fields}
					level={context.unit.level}
					number={context.unit.id}
				/>
			)}
		</Stack>
	);
};

export default ChartSettingsPanel;
