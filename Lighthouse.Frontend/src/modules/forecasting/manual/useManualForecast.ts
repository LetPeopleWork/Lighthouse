import type dayjs from "dayjs";
import { useCallback, useMemo, useState } from "react";
import type { ForecastFilterChoice } from "../../../generated/graphql";
import type { IFeatureCandidate } from "../../../models/Forecasts/ForecastInputCandidates";
import { UsageDataEventName } from "../../../services/Api/UsageDataEventName";
import { useUsageDataReporter } from "../../../services/UsageData/usageDataReporter";
import { formatLocalDate, parseLocalDate } from "../../../utils/date/localDate";
import type { ManualForecast } from "../ManualForecast";
import type { ForecastedUnit } from "../reads/forecastedUnit";
import {
	askManualForecast,
	type ManualForecastAsked,
} from "../reads/manualForecastRead";
import { useForecastRun } from "../useForecastRun";
import { workLeftIn } from "./workLeftIn";

export type ManualForecastMode = "manual" | "features";

/** A day that is only half typed is no target yet. */
const targetDayOf = (day: dayjs.Dayjs | null): string | null =>
	day?.isValid() ? formatLocalDate(day.toDate()) : null;

const filterChoiceOf = (
	hasForecastFilter: boolean,
	applyFilter: boolean,
): ForecastFilterChoice => {
	if (!hasForecastFilter) return "AS_CONFIGURED";
	return applyFilter ? "ON" : "OFF";
};

/** Nothing can be said without a number and without a day, and nothing about no items at all. */
const isWorthAsking = (
	remainingItems: number | null,
	targetDate: string | null,
): boolean =>
	remainingItems !== 0 && (remainingItems !== null || targetDate !== null);

/** The state behind the form of the manual forecast. What it returns is handed to the form. */
export function useManualForecast(
	unit: ForecastedUnit,
	hasForecastFilter: boolean,
) {
	const [mode, setMode] = useState<ManualForecastMode>("manual");
	const [typedItems, setTypedItems] = useState<number | null>(null);
	const [selectedFeatures, setSelectedFeatures] = useState<IFeatureCandidate[]>(
		[],
	);
	const [targetDate, setTargetDate] = useState<dayjs.Dayjs | null>(null);
	const [applyFilterOverride, setApplyFilterOverride] = useState(true);

	const remainingItems =
		mode === "features" ? workLeftIn(selectedFeatures) : typedItems;
	const targetDay = targetDayOf(targetDate);
	const filter = filterChoiceOf(hasForecastFilter, applyFilterOverride);

	const input = useMemo<ManualForecastAsked | null>(
		() =>
			isWorthAsking(remainingItems, targetDay)
				? { remainingItems, targetDate: targetDay, filter }
				: null,
		[remainingItems, targetDay, filter],
	);

	const reportUsage = useUsageDataReporter();
	// Asking alone is not reported: that would count somebody typing a number the same as somebody getting an answer.
	const reportAnswer = useCallback(
		() => reportUsage({ name: UsageDataEventName.TeamManualForecastRun }),
		[reportUsage],
	);

	const { kept, clear } = useForecastRun({
		unit,
		input,
		ask: askManualForecast,
		failureMessage: "Failed to run manual forecast. Please try again.",
		onAnswered: reportAnswer,
	});

	const manualForecastResult: ManualForecast | null = kept && {
		...kept.result,
		remainingItems: kept.input.remainingItems,
		targetDate: kept.input.targetDate
			? parseLocalDate(kept.input.targetDate)
			: null,
	};

	return {
		mode,
		onModeChange: (next: ManualForecastMode) => {
			setMode(next);
			clear();
		},
		remainingItems: typedItems,
		onRemainingItemsChange: setTypedItems,
		selectedFeatures,
		onFeatureSelectionChange: setSelectedFeatures,
		targetDate,
		onTargetDateChange: setTargetDate,
		hasForecastFilter,
		applyFilterOverride,
		onApplyFilterOverrideChange: setApplyFilterOverride,
		manualForecastResult,
	};
}
