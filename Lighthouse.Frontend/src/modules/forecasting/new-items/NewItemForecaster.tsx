import Grid from "@mui/material/Grid";
import Typography from "@mui/material/Typography";
import dayjs from "dayjs";
import type React from "react";
import ForecastInfoList from "../../../components/Common/Forecasts/ForecastInfoList";
import ItemListManager from "../../../components/Common/ItemListManager/ItemListManager";
import type { IHowManyForecast } from "../../../models/Forecasts/HowManyForecast";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import { useTerminology } from "../../../services/TerminologyContext";
import DayPicker from "../DayPicker";

/** The figures together with the types and the day they were asked for. */
type NewItemForecastResult = {
	readonly itemTypes: readonly string[];
	/** As yyyy-MM-dd. */
	readonly targetDay: string;
	readonly howManyForecasts: IHowManyForecast[];
};

interface NewItemForecasterProps {
	newItemForecastResult: NewItemForecastResult | null;
	startDate: dayjs.Dayjs | null;
	endDate: dayjs.Dayjs | null;
	targetDate: dayjs.Dayjs | null;
	selectedWorkItemTypes: string[];
	onStartDateChange: (value: dayjs.Dayjs | null) => void;
	onEndDateChange: (value: dayjs.Dayjs | null) => void;
	onTargetDateChange: (value: dayjs.Dayjs | null) => void;
	onWorkItemTypesChange: (types: string[]) => void;
	workItemTypes: string[];
}

const NewItemForecaster: React.FC<NewItemForecasterProps> = ({
	newItemForecastResult,
	startDate,
	endDate,
	targetDate,
	selectedWorkItemTypes,
	onStartDateChange,
	onEndDateChange,
	onTargetDateChange,
	onWorkItemTypesChange,
	workItemTypes,
}) => {
	const { getTerm } = useTerminology();
	const workItemsTerm = getTerm(TERMINOLOGY_KEYS.WORK_ITEMS);

	const handleAddWorkItemType = (type: string) => {
		if (!selectedWorkItemTypes.includes(type)) {
			onWorkItemTypesChange([...selectedWorkItemTypes, type]);
		}
	};

	const handleRemoveWorkItemType = (type: string) => {
		onWorkItemTypesChange(selectedWorkItemTypes.filter((t) => t !== type));
	};

	return (
		<Grid container spacing={3}>
			<Grid size={{ xs: 12 }}>
				<Grid container spacing={3}>
					<Grid size={{ xs: 6 }}>
						<Typography variant="h6" gutterBottom>
							Historical Data
						</Typography>
						<Typography variant="body2" color="text.secondary" sx={{ mb: 2 }}>
							Historical data that should be used for the forecast
						</Typography>
						<Grid container spacing={2}>
							<Grid size={{ xs: 12 }}>
								<DayPicker
									label="From"
									day={startDate}
									onDayChange={onStartDateChange}
									maxDate={endDate || undefined}
								/>
							</Grid>
							<Grid size={{ xs: 12 }}>
								<DayPicker
									label="To"
									day={endDate}
									onDayChange={onEndDateChange}
									minDate={startDate || undefined}
									maxDate={targetDate || undefined}
								/>
							</Grid>
						</Grid>

						<Typography variant="h6" gutterBottom sx={{ mt: 3 }}>
							Target Date
						</Typography>
						<Typography variant="body2" color="text.secondary" sx={{ mb: 2 }}>
							How far into the future do you want to forecast
						</Typography>
						<DayPicker
							label="Target Date"
							day={targetDate}
							onDayChange={onTargetDateChange}
							minDate={endDate || dayjs()}
						/>
					</Grid>

					<Grid size={{ xs: 6 }}>
						<Typography variant="h6" gutterBottom>
							Work Item Types
						</Typography>
						<Typography variant="body2" color="text.secondary" sx={{ mb: 2 }}>
							Select the work item types to include in the forecast. At least
							one type must be selected.
						</Typography>
						<ItemListManager
							title="Work Item Type"
							items={selectedWorkItemTypes}
							onAddItem={handleAddWorkItemType}
							onRemoveItem={handleRemoveWorkItemType}
							suggestions={workItemTypes}
							isLoading={false}
						/>

						<Grid container spacing={2} sx={{ mt: 1 }}>
							<Grid size={{ xs: 12 }}>
								{newItemForecastResult && (
									<ForecastInfoList
										title={`How many ${newItemForecastResult.itemTypes.join(", ")} ${workItemsTerm} will you add until ${newItemForecastResult.targetDay}?`}
										forecasts={newItemForecastResult.howManyForecasts}
									/>
								)}
							</Grid>
						</Grid>
					</Grid>
				</Grid>
			</Grid>
		</Grid>
	);
};

export default NewItemForecaster;
