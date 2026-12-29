import { useTheme } from "@mui/material";
import { LineChart } from "@mui/x-charts";
import type React from "react";
import { useMemo, useState } from "react";
import type { RunChartData } from "../../../models/Metrics/RunChartData";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import type { IWorkItem } from "../../../models/WorkItem";
import { useTerminology } from "../../../services/TerminologyContext";
import { labelledNowAndThen } from "../../../utils/charts/chartAxisUtils";
import { totalAgeTitleOf } from "../../../utils/charts/chartWords";
import { dayOfRun } from "../../../utils/date/dayOfRun";
import WorkItemsDialog from "../WorkItemsDialog/WorkItemsDialog";
import type { WorkItemsDialogOwnerKind } from "../WorkItemsDialog/workItemsDialogContexts";
import BaseRunChart from "./BaseRunChart";
import BlackoutOverlay from "./BlackoutOverlay";
import { totalAgeOfStartedItems } from "./totalAgeOfStartedItems";

interface TotalWorkItemAgeRunChartProps {
	wipOverTimeData: RunChartData;
	startDate: Date;
	title?: string;
	ownerKind: WorkItemsDialogOwnerKind;
}

const TotalWorkItemAgeRunChart: React.FC<TotalWorkItemAgeRunChartProps> = ({
	wipOverTimeData,
	startDate,
	title,
	ownerKind,
}) => {
	const theme = useTheme();
	const [selectedItems, setSelectedItems] = useState<IWorkItem[]>([]);
	const [dialogOpen, setDialogOpen] = useState(false);
	const [dialogTitle, setDialogTitle] = useState<string>("");
	const [selectedDate, setSelectedDate] = useState<Date | null>(null);

	const { getTerm } = useTerminology();
	const workItemsTerm = getTerm(TERMINOLOGY_KEYS.WORK_ITEMS);
	const totalAgeTitle = totalAgeTitleOf(
		getTerm(TERMINOLOGY_KEYS.WORK_ITEM_AGE),
	);

	// Calculate total age for each day
	const chartData = useMemo(() => {
		const data: Array<{ day: string; value: number; itemCount: number }> = [];

		for (let dayIndex = 0; dayIndex < wipOverTimeData.history; dayIndex++) {
			const items = wipOverTimeData.workItemsPerUnitOfTime[dayIndex] || [];

			const historicalDate = dayOfRun(startDate, dayIndex);

			const { totalAge, itemCount } = totalAgeOfStartedItems(
				items,
				historicalDate,
			);

			// Format date for display
			const dayLabel = historicalDate.toLocaleDateString(undefined, {
				month: "short",
				day: "numeric",
			});

			data.push({
				day: dayLabel,
				value: totalAge,
				itemCount,
			});
		}

		return data;
	}, [wipOverTimeData, startDate]);

	const handleLineClick = (dataIndex: number) => {
		const items = wipOverTimeData.workItemsPerUnitOfTime[dataIndex] || [];
		if (items.length > 0) {
			const day = dayOfRun(startDate, dataIndex);
			setSelectedDate(day);
			const formattedDate = day.toLocaleDateString();
			setDialogTitle(
				`${workItemsTerm} Contributing to Total Age on ${formattedDate}`,
			);
			setSelectedItems(items);
			setDialogOpen(true);
		}
	};

	const handleCloseDialog = () => {
		setDialogOpen(false);
		setSelectedDate(null);
	};

	return (
		<>
			<BaseRunChart
				chartData={wipOverTimeData}
				startDate={startDate}
				title={title ?? `${totalAgeTitle} Over Time`}
				displayTotal={false}
			>
				{() => {
					const xLabels = chartData.map((item) => item.day);
					const yValues = chartData.map((item) => item.value);
					const blackoutSet = new Set(wipOverTimeData.blackoutDayIndices ?? []);
					const blackoutLabels = chartData
						.filter((_, index) => blackoutSet.has(index))
						.map((item) => item.day);

					return (
						<LineChart
							onAxisClick={(_event, params) =>
								handleLineClick(params?.dataIndex ?? -1)
							}
							onLineClick={(_event, params) =>
								handleLineClick(params?.dataIndex ?? -1)
							}
							yAxis={[
								{
									min: 0,
									label: `${totalAgeTitle} (days)`,
									valueFormatter: (value: number) => {
										return Number.isInteger(value) ? value.toString() : "";
									},
								},
							]}
							xAxis={[
								{
									data: xLabels,
									scaleType: "point",
									valueFormatter: labelledNowAndThen(xLabels),
								},
							]}
							series={[
								{
									data: yValues,
									color: theme.palette.primary.main,
									showMark: true,
									valueFormatter: (
										value: number | null,
										params: { dataIndex: number },
									) => {
										const index = params?.dataIndex ?? 0;
										const dataPoint = chartData[index];

										if (!dataPoint || value === null) {
											return "No data";
										}

										const { value: totalAge, itemCount } = dataPoint;

										if (itemCount === 0) {
											return "No items in progress";
										}

										if (itemCount === 1) {
											return `${totalAge} days total (1 item) - Click for details`;
										}

										return `${totalAge} days total (${itemCount} items) - Click for details`;
									},
								},
							]}
						>
							<BlackoutOverlay blackoutDayLabels={blackoutLabels} />
						</LineChart>
					);
				}}
			</BaseRunChart>

			<WorkItemsDialog
				title={dialogTitle}
				items={selectedItems}
				open={dialogOpen}
				onClose={handleCloseDialog}
				context="inProgress"
				ownerKind={ownerKind}
				ageOn={selectedDate ?? undefined}
			/>
		</>
	);
};

export default TotalWorkItemAgeRunChart;
