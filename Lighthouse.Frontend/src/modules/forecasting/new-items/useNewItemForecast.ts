import dayjs from "dayjs";
import { useMemo, useState } from "react";
import type { HowManyForecast } from "../../../models/Forecasts/HowManyForecast";
import { formatLocalDate } from "../../../utils/date/localDate";
import type { ForecastedUnit } from "../reads/forecastedUnit";
import { askNewItemForecast } from "../reads/newItemForecastRead";
import { useForecastRun } from "../useForecastRun";

const FAILURE = "Failed to run new item forecast. Please try again.";

type PickedDays = {
	readonly startDate: dayjs.Dayjs;
	readonly endDate: dayjs.Dayjs;
	readonly targetDate: dayjs.Dayjs;
};
type NewItemInput = PickedDays & { readonly itemTypes: readonly string[] };

const dayOf = (picked: dayjs.Dayjs): string => {
	if (!picked.isValid()) throw new Error(FAILURE);
	return formatLocalDate(picked.toDate());
};

const askForPicked = async (
	unit: ForecastedUnit,
	{ startDate, endDate, targetDate, itemTypes }: NewItemInput,
): Promise<HowManyForecast[]> =>
	askNewItemForecast(unit, {
		historyFrom: dayOf(startDate),
		historyTo: dayOf(endDate),
		targetDate: dayOf(targetDate),
		itemTypes,
	});

/** The state behind the form of the new item forecast. What it returns is handed to the form. */
export function useNewItemForecast(unit: ForecastedUnit) {
	const [startDate, setStartDate] = useState<dayjs.Dayjs | null>(() =>
		dayjs().subtract(30, "day"),
	);
	const [endDate, setEndDate] = useState<dayjs.Dayjs | null>(() => dayjs());
	const [targetDate, setTargetDate] = useState<dayjs.Dayjs | null>(() =>
		dayjs().add(30, "day"),
	);
	const [itemTypes, setItemTypes] = useState<string[]>([]);

	const input = useMemo<NewItemInput | null>(
		() =>
			startDate && endDate && targetDate && itemTypes.length > 0
				? { startDate, endDate, targetDate, itemTypes }
				: null,
		[startDate, endDate, targetDate, itemTypes],
	);

	const { kept } = useForecastRun({
		unit,
		input,
		ask: askForPicked,
		failureMessage: FAILURE,
	});

	return {
		startDate,
		onStartDateChange: setStartDate,
		endDate,
		onEndDateChange: setEndDate,
		targetDate,
		onTargetDateChange: setTargetDate,
		selectedWorkItemTypes: itemTypes,
		onWorkItemTypesChange: setItemTypes,
		newItemForecastResult: kept && {
			itemTypes: kept.input.itemTypes,
			targetDay: dayOf(kept.input.targetDate),
			howManyForecasts: kept.result,
		},
	};
}
