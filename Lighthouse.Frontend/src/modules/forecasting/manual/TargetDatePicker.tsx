import { Chip, Stack } from "@mui/material";
import dayjs from "dayjs";
import type React from "react";
import DayPicker from "../DayPicker";
import { endOfMonth, endOfWeek } from "./quickPickDays";

interface TargetDatePickerProps {
	targetDate: dayjs.Dayjs | null;
	onTargetDateChange: (date: dayjs.Dayjs | null) => void;
}

const TargetDatePicker: React.FC<TargetDatePickerProps> = ({
	targetDate,
	onTargetDateChange,
}) => {
	const quickPicks = [
		{ label: "End of week", pick: endOfWeek },
		{ label: "End of month", pick: endOfMonth },
		{
			label: "+1 week",
			pick: () => (targetDate ?? dayjs()).add(1, "week"),
		},
		{
			label: "+2 weeks",
			pick: () => (targetDate ?? dayjs()).add(2, "weeks"),
		},
	];

	return (
		<>
			<DayPicker
				label="Target Date"
				day={targetDate}
				onDayChange={onTargetDateChange}
				minDate={dayjs()}
				clearable
			/>
			<Stack
				direction="row"
				spacing={1}
				sx={{ mt: 1, flexWrap: "wrap", gap: 0.5 }}
			>
				{quickPicks.map(({ label, pick }) => (
					<Chip
						key={label}
						label={label}
						size="small"
						onClick={() => onTargetDateChange(pick())}
						variant="outlined"
					/>
				))}
			</Stack>
		</>
	);
};

export default TargetDatePicker;
