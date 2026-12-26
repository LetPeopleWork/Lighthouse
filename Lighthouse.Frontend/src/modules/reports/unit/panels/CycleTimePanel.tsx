import type React from "react";
import { ForecastLevel } from "../../../../components/Common/Forecasts/ForecastLevel";
import type { ReportPanelLine, ReportPanelProps } from "./reportPanelRegistry";
import {
	AbsenceNotes,
	LineChanges,
	type ThenNowSideProps,
	ValueLine,
} from "./ThenNowLineParts";
import ThenNowPanelFrame from "./ThenNowPanelFrame";
import {
	daysText,
	distinctAbsenceNotesOf,
	type ReportMetricSideKey,
	shownText,
} from "./thenNowComparison";

const DECIMALS = 0;

const percentileLine = (
	key: ReportMetricSideKey,
	percentile: number,
): ReportPanelLine => {
	const { IconComponent: Icon, color } = new ForecastLevel(percentile);
	return {
		key,
		label: `${percentile}th`,
		decimals: DECIMALS,
		icon: <Icon fontSize="small" sx={{ color }} />,
		colour: color,
	};
};

export const PERCENTILES: readonly ReportPanelLine[] = [
	percentileLine("p95", 95),
	percentileLine("p85", 85),
	percentileLine("p70", 70),
	percentileLine("p50", 50),
];

const PercentileLines: React.FC<
	Readonly<ThenNowSideProps & { lines: readonly ReportPanelLine[] }>
> = ({ lines, side, sideName, workItems }) => (
	<>
		{lines.map(({ key, label, decimals, icon, colour }) => (
			<ValueLine
				key={key}
				label={label}
				value={shownText(side[key], decimals, daysText)}
				icon={icon}
				color={colour}
			/>
		))}
		<AbsenceNotes
			notes={distinctAbsenceNotesOf(lines, side, sideName, workItems)}
		/>
	</>
);

/** Then's percentiles beside Now's, with the change on each. */
const CycleTimePanel: React.FC<Readonly<ReportPanelProps>> = ({
	title,
	metric,
	lines,
	workItems,
	directionOfGood,
}) => (
	<ThenNowPanelFrame
		title={title}
		then={
			<PercentileLines
				lines={lines}
				side={metric.atThen}
				sideName="Then"
				workItems={workItems}
			/>
		}
		now={
			<PercentileLines
				lines={lines}
				side={metric.atNow}
				sideName="Now"
				workItems={workItems}
			/>
		}
		change={
			<LineChanges
				metric={metric}
				lines={lines}
				directionOfGood={directionOfGood}
				magnitudeText={daysText}
			/>
		}
	/>
);

export default CycleTimePanel;
