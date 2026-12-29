import { Box, TextField, ToggleButton, ToggleButtonGroup } from "@mui/material";
import Grid from "@mui/material/Grid";
import { AdapterDayjs } from "@mui/x-date-pickers/AdapterDayjs";
import { DatePicker } from "@mui/x-date-pickers/DatePicker";
import { LocalizationProvider } from "@mui/x-date-pickers/LocalizationProvider";
import dayjs from "dayjs";
import type React from "react";
import { localeDateFormat } from "../localeDateFormat";
import {
	dateLimitsOf,
	type HistoricalMode,
	windowDaysInRange,
} from "./backtestFormRules";

interface HistoricalWindowPickerProps {
	startDate: dayjs.Dayjs | null;
	historicalMode: HistoricalMode;
	historicalWindowDays: number | "";
	historicalFixedStartDate: dayjs.Dayjs | null;
	historicalFixedEndDate: dayjs.Dayjs | null;
	onHistoricalModeChange: (mode: HistoricalMode) => void;
	onHistoricalWindowDaysChange: (value: number | "") => void;
	onHistoricalFixedStartDateChange: (value: dayjs.Dayjs | null) => void;
	onHistoricalFixedEndDateChange: (value: dayjs.Dayjs | null) => void;
}

const HistoricalWindowPicker: React.FC<HistoricalWindowPickerProps> = ({
	startDate,
	historicalMode,
	historicalWindowDays,
	historicalFixedStartDate,
	historicalFixedEndDate,
	onHistoricalModeChange,
	onHistoricalWindowDaysChange,
	onHistoricalFixedStartDateChange,
	onHistoricalFixedEndDateChange,
}) => {
	const limits = dateLimitsOf(dayjs(), {
		startDate,
		endDate: null,
		historicalFixedStartDate,
		historicalFixedEndDate,
	});

	return (
		<Grid size={{ xs: 3 }}>
			<Box sx={{ display: "flex", flexDirection: "column", gap: 1 }}>
				<ToggleButtonGroup
					value={historicalMode}
					exclusive
					onChange={(_event, newMode: HistoricalMode | null) => {
						if (newMode !== null) {
							onHistoricalModeChange(newMode);
						}
					}}
					size="small"
					aria-label="Historical window mode"
					sx={{ width: "100%" }}
				>
					<ToggleButton
						value="rolling"
						aria-label="Rolling Period"
						data-testid="toggle-rolling"
						sx={{ flex: 1 }}
					>
						Rolling Period
					</ToggleButton>
					<ToggleButton
						value="dateRange"
						aria-label="Date Range"
						data-testid="toggle-date-range"
						sx={{ flex: 1 }}
					>
						Date Range
					</ToggleButton>
				</ToggleButtonGroup>
				{historicalMode === "rolling" ? (
					<TextField
						label="Historical Window (Days)"
						type="number"
						fullWidth
						value={historicalWindowDays}
						onChange={(e) => {
							const raw = e.target.value;
							onHistoricalWindowDaysChange(raw === "" ? "" : Number(raw));
						}}
						onBlur={() => {
							const inRange = windowDaysInRange(historicalWindowDays);
							if (inRange !== null) {
								onHistoricalWindowDaysChange(inRange);
							}
						}}
						slotProps={{
							htmlInput: { min: 1, max: 365 },
						}}
					/>
				) : (
					<LocalizationProvider dateAdapter={AdapterDayjs}>
						<Box sx={{ display: "flex", flexDirection: "row", gap: 1 }}>
							<DatePicker
								label="Historical Start Date"
								value={historicalFixedStartDate}
								onChange={(value) =>
									onHistoricalFixedStartDateChange(value as dayjs.Dayjs | null)
								}
								maxDate={limits.historyStartAtMost}
								format={localeDateFormat()}
								sx={{ width: "100%" }}
							/>
							<DatePicker
								label="Historical End Date"
								value={historicalFixedEndDate}
								onChange={(value) =>
									onHistoricalFixedEndDateChange(value as dayjs.Dayjs | null)
								}
								minDate={limits.historyEndAtLeast}
								maxDate={limits.historyEndAtMost}
								format={localeDateFormat()}
								sx={{ width: "100%" }}
							/>
						</Box>
					</LocalizationProvider>
				)}
			</Box>
		</Grid>
	);
};

export default HistoricalWindowPicker;
