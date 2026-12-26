import DragHandleIcon from "@mui/icons-material/DragHandle";
import VerticalAlignBottomIcon from "@mui/icons-material/VerticalAlignBottom";
import VerticalAlignCenterIcon from "@mui/icons-material/VerticalAlignCenter";
import VerticalAlignTopIcon from "@mui/icons-material/VerticalAlignTop";
import type React from "react";
import type { ReportPanelLine, ReportPanelProps } from "./reportPanelRegistry";
import {
	AbsenceNotes,
	LineChanges,
	NeutralLineIcon,
	type ThenNowSideProps,
	ValueLine,
} from "./ThenNowLineParts";
import ThenNowPanelFrame from "./ThenNowPanelFrame";
import { distinctAbsenceNotesOf, shownText } from "./thenNowComparison";

const DECIMALS = 0;

export const SPREAD_LINES = [
	{
		key: "average",
		label: "Average",
		icon: <NeutralLineIcon Icon={DragHandleIcon} />,
		decimals: DECIMALS,
	},
	{
		key: "median",
		label: "Median",
		icon: <NeutralLineIcon Icon={VerticalAlignCenterIcon} />,
		decimals: DECIMALS,
	},
	{
		key: "min",
		label: "Min",
		icon: <NeutralLineIcon Icon={VerticalAlignBottomIcon} />,
		decimals: DECIMALS,
	},
	{
		key: "max",
		label: "Max",
		icon: <NeutralLineIcon Icon={VerticalAlignTopIcon} />,
		decimals: DECIMALS,
	},
] as const;

type ValueText = (value: number) => string;

const SpreadLines: React.FC<
	Readonly<
		ThenNowSideProps & {
			lines: readonly ReportPanelLine[];
			valueText: ValueText;
		}
	>
> = ({ lines, side, sideName, workItems, valueText }) => (
	<>
		{lines.map(({ key, label, icon, decimals }) => (
			<ValueLine
				key={key}
				label={label}
				value={shownText(side[key], decimals, valueText)}
				icon={icon}
			/>
		))}
		<AbsenceNotes
			notes={distinctAbsenceNotesOf(lines, side, sideName, workItems)}
		/>
	</>
);

/** The average, median, min and max of a window's daily values, Then beside Now, with the change on each. */
const DailySpreadPanel: React.FC<
	Readonly<ReportPanelProps & { valueText: ValueText }>
> = ({ title, metric, lines, workItems, directionOfGood, valueText }) => (
	<ThenNowPanelFrame
		title={title}
		then={
			<SpreadLines
				lines={lines}
				side={metric.atThen}
				sideName="Then"
				workItems={workItems}
				valueText={valueText}
			/>
		}
		now={
			<SpreadLines
				lines={lines}
				side={metric.atNow}
				sideName="Now"
				workItems={workItems}
				valueText={valueText}
			/>
		}
		change={
			<LineChanges
				metric={metric}
				lines={lines}
				directionOfGood={directionOfGood}
				magnitudeText={valueText}
			/>
		}
	/>
);

export default DailySpreadPanel;
