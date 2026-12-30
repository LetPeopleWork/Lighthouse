import { Stack, TextField } from "@mui/material";
import type React from "react";
import { sizedItemsWordOf } from "../../metricsReport/chartLabel";
import type { StoredChartSettings } from "../../metricsReport/reportChartSettings";
import type { SectionSettingsProps } from "../sections/reportTypeSections";
import ListChoices from "./listChoices";
import { type MetricsReportDraft, withSection } from "./metricsReportDraft";
import {
	AgeLinesFromChoice,
	BackgroundChoice,
	HideOutliersChoice,
	HorizonDaysChoice,
	PercentileLinesChoice,
	PercentilesOfChoice,
	SleLineChoice,
	StatesChoice,
	TrendLineChoice,
	WipLimitLineChoice,
} from "./ownChoices";
import type { SettingChoice } from "./settingChoice";
import {
	FilteredChoice,
	MeasureChoice,
	NamedCycleTimeChoice,
	SizeAgainstChoice,
} from "./unitChoices";

const TITLE_MAX_LENGTH = 200;

/** The control of every setting, in the order they stand in the panel. */
const choiceOf: Readonly<Record<keyof StoredChartSettings, SettingChoice>> = {
	sleLine: SleLineChoice,
	percentileLines: PercentileLinesChoice,
	hideOutliers: HideOutliersChoice,
	ageLinesFrom: AgeLinesFromChoice,
	background: BackgroundChoice,
	states: StatesChoice,
	namedCycleTime: NamedCycleTimeChoice,
	sizeAgainst: SizeAgainstChoice,
	filtered: FilteredChoice,
	wipLimitLine: WipLimitLineChoice,
	trendLine: TrendLineChoice,
	percentilesOf: PercentilesOfChoice,
	horizonDays: HorizonDaysChoice,
	metric: MeasureChoice,
};

/** The title of one section of a metrics report, and what its chart shows. */
const ChartSettingsPanel: React.FC<
	Readonly<SectionSettingsProps<MetricsReportDraft>>
> = ({ sectionId, draft, onChange, context, disabled }) => {
	const section = draft.sections.find(({ id }) => id === sectionId);
	if (section === undefined) return null;

	const chart = context.templates.templates
		.find(({ templateKey }) => templateKey === "metrics")
		?.charts?.find(({ key }) => key === section.chart);
	const offered = chart?.settings ?? [];
	const columns = chart?.columns ?? [];
	const settings = section.settings ?? {};
	const set = (change: StoredChartSettings) =>
		onChange(
			withSection(draft, sectionId, { settings: { ...settings, ...change } }),
		);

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
			{Object.entries(choiceOf)
				.filter(([setting]) => offered.includes(setting))
				.map(([setting, Choice]) => (
					<Choice
						key={setting}
						chart={section.chart}
						unit={context.unit}
						settings={settings}
						set={set}
						disabled={disabled}
						getTerm={context.getTerm}
						sizedItems={sizedItemsWordOf(context)}
					/>
				))}
			{columns.length > 0 && (
				<ListChoices
					key={section.id}
					chart={section.chart}
					offered={columns}
					unit={
						context.unit && {
							level: context.unit.level,
							number: context.unit.id,
						}
					}
					showChart={section.showChart ?? true}
					list={section.list ?? null}
					set={(change) => onChange(withSection(draft, sectionId, change))}
					disabled={disabled}
					getTerm={context.getTerm}
				/>
			)}
		</Stack>
	);
};

export default ChartSettingsPanel;
