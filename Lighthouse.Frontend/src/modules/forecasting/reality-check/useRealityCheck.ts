import { useCallback, useEffect, useRef, useState } from "react";
import { TEAM_LEVEL } from "../../../models/Mapping/UnitLevel";
import { UsageDataEventName } from "../../../services/Api/UsageDataEventName";
import { useUsageDataReporter } from "../../../services/UsageData/usageDataReporter";
import { filterChoiceOf } from "../reads/filterChoice";
import { askRealityCheck } from "../reads/realityCheckRead";
import type { RealityCheckRun } from "./RealityCheckDialog";
import type { RealityCheckResult } from "./RealityCheckResult";

const RUNNING: RealityCheckRun = { state: "running" };

const FALLBACK_FAILURE_MESSAGE =
	"The reality check could not be run. Please try again.";

const failedRun = (error: unknown): RealityCheckRun => ({
	state: "failed",
	message: error instanceof Error ? error.message : FALLBACK_FAILURE_MESSAGE,
});

/** The dialog of the reality check and its run. One run at a time, and it starts the moment it is asked for. */
export function useRealityCheck(
	leafUnitNumber: number,
	applyFilterOverride: boolean | undefined,
) {
	const reportUsage = useUsageDataReporter();
	const [isOpen, setIsOpen] = useState(false);
	const [run, setRun] = useState<RealityCheckRun>(RUNNING);
	// State updates land a render late, so a quick second press would still see the old values.
	const isRunningRef = useRef(false);
	const isOpenRef = useRef(false);

	// Leaving the tab mid-run closes the dialog as surely as closing it does.
	useEffect(
		() => () => {
			isOpenRef.current = false;
		},
		[],
	);

	const settleAnswer = useCallback(
		(result: RealityCheckResult) => {
			setRun({ state: "answered", result });
			reportUsage({ name: UsageDataEventName.TeamForecastRealityCheckRun });
		},
		[reportUsage],
	);

	const runCheck = useCallback(async () => {
		if (isRunningRef.current) {
			return;
		}

		isRunningRef.current = true;
		setRun(RUNNING);

		try {
			const result = await askRealityCheck(
				{ level: TEAM_LEVEL, number: leafUnitNumber },
				filterChoiceOf(applyFilterOverride),
			);
			// Nobody is looking at an answer that lands after the dialog closed; the next open asks afresh.
			if (isOpenRef.current) {
				settleAnswer(result);
			}
		} catch (error) {
			setRun(failedRun(error));
		} finally {
			isRunningRef.current = false;
		}
	}, [leafUnitNumber, applyFilterOverride, settleAnswer]);

	// runCheck settles every failure itself, so the launched promise has nothing left to report.
	const startCheck = () => {
		runCheck().catch(() => undefined);
	};

	const openAndRun = () => {
		isOpenRef.current = true;
		setIsOpen(true);
		startCheck();
	};

	const close = () => {
		isOpenRef.current = false;
		setIsOpen(false);
	};

	return { isOpen, run, openAndRun, startCheck, close };
}
