import CalendarTodayIcon from "@mui/icons-material/CalendarToday";
import FunctionsIcon from "@mui/icons-material/Functions";
import { Typography } from "@mui/material";
import type React from "react";
import type { ReportPanelLine, ReportPanelProps } from "./reportPanelRegistry";
import {
	AbsenceNotes,
	LineChanges,
	NeutralLineIcon,
	type ThenNowSideProps,
} from "./ThenNowLineParts";
import ThenNowPanelFrame, { PanelLine } from "./ThenNowPanelFrame";
import {
	absenceTextOf,
	shownText,
	shownValue,
	throughputTotalText,
} from "./thenNowComparison";

export const TOTAL_DECIMALS = 0;
export const PER_DAY_DECIMALS = 2;

const totalChangeText = (value: number) => `${value}`;

const perDayText = (value: number) =>
	`${value.toFixed(PER_DAY_DECIMALS)} per day`;

export const CHANGE_LINES = [
	{
		key: "total",
		label: "total",
		icon: <NeutralLineIcon Icon={FunctionsIcon} />,
		decimals: TOTAL_DECIMALS,
		magnitudeText: totalChangeText,
		readsBothZero: true,
	},
	{
		key: "perDay",
		label: "per day",
		icon: <NeutralLineIcon Icon={CalendarTodayIcon} />,
		decimals: PER_DAY_DECIMALS,
		magnitudeText: perDayText,
		readsBothZero: true,
	},
] as const;

/** One note for the side however many of its values are dashes, preferring one the server gave a reason for. */
const absenceNotesOf = (
	lines: readonly ReportPanelLine[],
	{ side, sideName, workItems }: ThenNowSideProps,
): string[] => {
	const absent = lines
		.filter(({ key, decimals }) => shownValue(side[key], decimals) === null)
		.map(({ key }) => side[key]);
	if (absent.length === 0) return [];
	const explained = absent.find((value) => value?.absentReason) ?? absent[0];
	return [absenceTextOf(explained, sideName, workItems)];
};

const ThroughputLines: React.FC<
	Readonly<
		ThenNowSideProps & {
			lines: readonly ReportPanelLine[];
			workItem: string;
		}
	>
> = ({ lines, workItem, ...sideProps }) => {
	const { side, workItems } = sideProps;
	return (
		<>
			{lines.map(({ key, decimals, icon }) => (
				<PanelLine key={key}>
					{icon}
					{key === "total" ? (
						<Typography component="span">
							{throughputTotalText(
								shownValue(side[key], decimals),
								workItem,
								workItems,
							)}
						</Typography>
					) : (
						<Typography component="span" sx={{ fontWeight: "bold" }}>
							{shownText(side[key], decimals, perDayText)}
						</Typography>
					)}
				</PanelLine>
			))}
			<AbsenceNotes notes={absenceNotesOf(lines, sideProps)} />
		</>
	);
};

/** The Work Items finished in each window and their average per day, compared on the average. */
const ThroughputPanel: React.FC<Readonly<ReportPanelProps>> = ({
	title,
	metric,
	lines,
	workItem,
	workItems,
	directionOfGood,
}) => (
	<ThenNowPanelFrame
		title={title}
		then={
			<ThroughputLines
				lines={lines}
				side={metric.atThen}
				sideName="Then"
				workItem={workItem}
				workItems={workItems}
			/>
		}
		now={
			<ThroughputLines
				lines={lines}
				side={metric.atNow}
				sideName="Now"
				workItem={workItem}
				workItems={workItems}
			/>
		}
		change={
			<LineChanges
				metric={metric}
				lines={lines}
				directionOfGood={directionOfGood}
				magnitudeText={perDayText}
			/>
		}
	/>
);

export default ThroughputPanel;
