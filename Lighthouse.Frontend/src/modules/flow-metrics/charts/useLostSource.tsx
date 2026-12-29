import { Typography } from "@mui/material";
import type React from "react";
import {
	unreadLicenseOf,
	useLicenseRestrictions,
	useLicenseStatusQuery,
} from "../../../hooks/useLicenseRestrictions";
import { TERMINOLOGY_KEYS } from "../../../models/TerminologyKeys";
import { useTerminology } from "../../../services/TerminologyContext";
import type { ChartUnit } from "./chartUnit";
import { lostCycleTimeNotice } from "./cycleTimes/lostCycleTimeNotice";
import type { ChartView } from "./standAloneChart";

/* A report cannot fall back to another picture by itself, so it says what it cannot show. */

const saying = (sentence: React.ReactNode): ChartView => ({
	status: "ready",
	hasContentToDim: false,
	isIncomplete: false,
	body: (
		<Typography variant="body2" color="text.secondary">
			{sentence}
		</Typography>
	),
});

const notShownYet = (status: "loading" | "error"): ChartView => ({
	status,
	hasContentToDim: false,
	body: null,
});

/** The Cycle Time of the unit's own a chart was asked for, and whether it can no longer be drawn. */
export const cycleTimeAskedFor = (unit: ChartUnit, askedFor: number | null) => {
	const chosen = unit.cycleTimeDefinitions?.find(({ id }) => id === askedFor);
	return {
		chosen,
		isLost:
			askedFor !== null && (chosen === undefined || chosen.isValid === false),
	};
};

/** The view of a chart that was asked for one Cycle Time of the unit's own, which may be gone. */
export function useCycleTimeStillThere(
	view: ChartView,
	askedFor: number | null,
	unit: ChartUnit,
): ChartView {
	const { getTerm } = useTerminology();
	// Asked only where there is something to say, so the Metrics tab reads no license for this.
	const license = useLicenseStatusQuery({ enabled: askedFor !== null });
	const { chosen, isLost } = cycleTimeAskedFor(unit, askedFor);
	if (!isLost) return view;
	if (unreadLicenseOf(license) === "loading") return notShownYet("loading");
	const cycleTime = getTerm(TERMINOLOGY_KEYS.CYCLE_TIME);
	return saying(lostCycleTimeNotice(cycleTime, chosen, license.data ?? null));
}

/** The view of a chart that was asked for filtered throughput, which needs a licence and a filter. */
export function useForecastFilterStillThere(
	view: ChartView,
	isAskedFor: boolean,
	unit: ChartUnit,
): ChartView {
	const { getTerm } = useTerminology();
	const license = useLicenseRestrictions();
	if (!isAskedFor) return view;
	if (license.status === "loading") return notShownYet("loading");
	if (license.licenseStatus === null) return notShownYet("error");
	const throughput = getTerm(TERMINOLOGY_KEYS.THROUGHPUT);
	if (!license.licenseStatus.canUsePremiumFeatures) {
		return saying(`Filtered ${throughput} needs a Premium licence.`);
	}
	if (!unit.hasThroughputFilter) {
		return saying(
			`There is no forecast filter any more, so filtered ${throughput} cannot be shown.`,
		);
	}
	return view;
}
