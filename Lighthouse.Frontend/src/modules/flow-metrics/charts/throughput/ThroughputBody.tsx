import { Box } from "@mui/material";
import type { ReactNode } from "react";
import BarRunChart from "../../../../components/Common/Charts/BarRunChart";
import type { WorkItemsDialogOwnerKind } from "../../../../components/Common/WorkItemsDialog/workItemsDialogContexts";
import type { RunChartData } from "../../../../models/Metrics/RunChartData";

interface ThroughputBodyProps {
	readonly title: string;
	readonly startDate: Date;
	readonly data: RunChartData;
	readonly ownerKind: WorkItemsDialogOwnerKind;
	readonly filterToggle: ReactNode;
}

const ThroughputBody = ({
	title,
	startDate,
	data,
	ownerKind,
	filterToggle,
}: ThroughputBodyProps) => (
	<Box sx={{ height: "100%", position: "relative" }}>
		<BarRunChart
			title={title}
			startDate={startDate}
			chartData={data}
			displayTotal={true}
			dialogContext="closedItems"
			ownerKind={ownerKind}
			filterToggle={filterToggle}
		/>
	</Box>
);

export default ThroughputBody;
