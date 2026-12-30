import { FormGroup, FormLabel, MenuItem, TextField } from "@mui/material";
import { AT_FIRST } from "../../../../../components/Common/Charts/chartSettings";
import { WITHIN_SLE_HORIZONS } from "../../../../../models/Metrics/WithinSleOverTime";
import { TERMINOLOGY_KEYS } from "../../../../../models/TerminologyKeys";
import {
	PERCENTILES_OFFERED,
	percentileSubjects,
	statesByName,
} from "../../metricsReport/reportChartSettings";
import {
	ageSourceWords,
	percentilesOfWords,
	STATE_WORDS,
} from "../../metricsReport/sectionName";
import type { SettingChoice } from "./settingChoice";
import Ticked from "./Ticked";

/* The choices that need nothing from the unit. Each shows what the chart starts with until the section says otherwise. */

export const SleLineChoice: SettingChoice = ({
	chart,
	settings,
	set,
	disabled,
	getTerm,
}) => (
	<Ticked
		label={`${getTerm(TERMINOLOGY_KEYS.SLE)} line`}
		checked={
			settings.sleLine ??
			(chart === "cycle-time-scatterplot"
				? AT_FIRST.sleLineOnScatterplot
				: AT_FIRST.sleLineOnAging)
		}
		disabled={disabled}
		onChange={(sleLine) => set({ sleLine })}
	/>
);

export const PercentileLinesChoice: SettingChoice = ({
	settings,
	set,
	disabled,
}) => {
	const lines: readonly number[] =
		settings.percentileLines ?? PERCENTILES_OFFERED;
	return (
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
	);
};

export const HideOutliersChoice: SettingChoice = ({
	settings,
	set,
	disabled,
}) => (
	<Ticked
		label="Hide outliers"
		checked={settings.hideOutliers ?? AT_FIRST.hideOutliers}
		disabled={disabled}
		onChange={(hideOutliers) => set({ hideOutliers })}
	/>
);

export const AgeLinesFromChoice: SettingChoice = ({
	settings,
	set,
	disabled,
	getTerm,
}) => (
	<TextField
		select
		label="Percentile lines from"
		// Wide enough for the label, which is longer than what is chosen.
		sx={{ minWidth: 200 }}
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
);

export const BackgroundChoice: SettingChoice = ({
	settings,
	set,
	disabled,
}) => (
	<Ticked
		label="Pace percentiles"
		checked={settings.background === "pace-percentiles"}
		disabled={disabled}
		onChange={(isOn) => set({ background: isOn ? "pace-percentiles" : "off" })}
	/>
);

const STATES_AT_FIRST = Object.keys(statesByName).filter(
	(name) => AT_FIRST.states[statesByName[name]],
);

export const StatesChoice: SettingChoice = ({ settings, set, disabled }) => {
	const states: readonly string[] = settings.states ?? STATES_AT_FIRST;
	return (
		<FormGroup row aria-label="States" sx={{ alignItems: "center" }}>
			<FormLabel sx={{ mr: 2 }}>States</FormLabel>
			{Object.entries(STATE_WORDS).map(([state, words]) => (
				<Ticked
					key={state}
					label={words}
					checked={states.includes(state)}
					// A chart of no state would show nothing, so the last one stays.
					disabled={disabled || (states.length === 1 && states[0] === state)}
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
	);
};

export const WipLimitLineChoice: SettingChoice = ({
	settings,
	set,
	disabled,
	getTerm,
}) => (
	<Ticked
		label={`${getTerm(TERMINOLOGY_KEYS.WIP)} limit line`}
		checked={settings.wipLimitLine ?? true}
		disabled={disabled}
		onChange={(wipLimitLine) => set({ wipLimitLine })}
	/>
);

export const TrendLineChoice: SettingChoice = ({ settings, set, disabled }) => (
	<Ticked
		label="Trend line"
		checked={settings.trendLine ?? true}
		disabled={disabled}
		onChange={(trendLine) => set({ trendLine })}
	/>
);

export const PercentilesOfChoice: SettingChoice = ({
	settings,
	set,
	disabled,
	getTerm,
}) => (
	<TextField
		select
		label="Percentiles of"
		value={settings.percentilesOf ?? "cycle-time-30"}
		disabled={disabled}
		onChange={(event) => set({ percentilesOf: event.target.value })}
	>
		{Object.keys(percentileSubjects).map((subject) => (
			<MenuItem key={subject} value={subject}>
				{percentilesOfWords(subject, getTerm)}
			</MenuItem>
		))}
	</TextField>
);

export const HorizonDaysChoice: SettingChoice = ({
	settings,
	set,
	disabled,
}) => (
	<TextField
		select
		label="Horizon"
		value={settings.horizonDays ?? 30}
		disabled={disabled}
		onChange={(event) => set({ horizonDays: Number(event.target.value) })}
	>
		{WITHIN_SLE_HORIZONS.map((days) => (
			<MenuItem key={days} value={days}>
				{days} days
			</MenuItem>
		))}
	</TextField>
);
