import { AdapterDayjs } from "@mui/x-date-pickers/AdapterDayjs";
import { DatePicker } from "@mui/x-date-pickers/DatePicker";
import { LocalizationProvider } from "@mui/x-date-pickers/LocalizationProvider";
import type dayjs from "dayjs";
import type React from "react";
import { localeDateFormat } from "./localeDateFormat";

interface DayPickerProps {
	label: string;
	day: dayjs.Dayjs | null;
	onDayChange: (day: dayjs.Dayjs | null) => void;
	minDate?: dayjs.Dayjs;
	maxDate?: dayjs.Dayjs;
	clearable?: boolean;
}

/** A calendar field that writes days the way the reader does. */
const DayPicker: React.FC<DayPickerProps> = ({
	label,
	day,
	onDayChange,
	minDate,
	maxDate,
	clearable = false,
}) => (
	<LocalizationProvider dateAdapter={AdapterDayjs}>
		<DatePicker
			label={label}
			value={day}
			onChange={(value) => onDayChange(value as dayjs.Dayjs | null)}
			minDate={minDate}
			maxDate={maxDate}
			format={localeDateFormat()}
			sx={{ width: "100%" }}
			slotProps={{ field: { clearable } }}
		/>
	</LocalizationProvider>
);

export default DayPicker;
