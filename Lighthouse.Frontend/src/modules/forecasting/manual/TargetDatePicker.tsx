import { Chip, Stack } from "@mui/material";
import { AdapterDayjs } from "@mui/x-date-pickers/AdapterDayjs";
import { DatePicker } from "@mui/x-date-pickers/DatePicker";
import { LocalizationProvider } from "@mui/x-date-pickers/LocalizationProvider";
import dayjs from "dayjs";
import type React from "react";
import { localeDateFormat } from "../localeDateFormat";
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
			<LocalizationProvider dateAdapter={AdapterDayjs}>
				<DatePicker
					label="Target Date"
					value={targetDate}
					onChange={(value) => onTargetDateChange(value as dayjs.Dayjs | null)}
					minDate={dayjs()}
					format={localeDateFormat()}
					sx={{ width: "100%" }}
					slotProps={{
						field: { clearable: true },
					}}
				/>
			</LocalizationProvider>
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
