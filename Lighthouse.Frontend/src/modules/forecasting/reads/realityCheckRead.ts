import { graphql } from "../../../generated";
import type {
	Determination as AnsweredDetermination,
	NotTestedReason as AnsweredNotTested,
	CellOutcome as AnsweredOutcome,
	LevelReading as AnsweredReading,
	CurrentSettingStanding as AnsweredStanding,
	SufficiencyReason as AnsweredSufficiency,
	ForecastFilterChoice,
} from "../../../generated/graphql";
import { askGraphQl } from "../../../services/Api/askGraphQl";
import type {
	CellOutcome,
	Determination,
	LevelReading,
	NotTestedReason,
	RealityCheckResult,
	Standing,
	SufficiencyReason,
} from "../reality-check/RealityCheckResult";
import { answeredBy, type ForecastedUnit } from "./forecastedUnit";

const document = graphql(`
	query RealityCheck(
		$level: Int!
		$number: Int!
		$filter: ForecastFilterChoice!
	) {
		unit(level: $level, number: $number) {
			realityCheck(filter: $filter) {
				anchorDate
				standardWindowDays
				sampledWindowDays
				sampledHorizonDays
				confidenceLevels
				minimumActiveDays
				filterApplied
				excludedSummary
				denominator {
					runsAttempted
					runsEvaluated
					levelsPerRun
					scoresEvaluated
				}
				soundWindow {
					soundWindowDays
					unevaluatedWindowDays
					determination
					currentSettingDays
					currentSettingWasTested
					currentSettingStanding
					currentSettingNotTestedReason
				}
				levelCoverage {
					confidenceLevel
					heldCount
					expectedHeldCount
					reading
				}
				scoredPeriods {
					horizonDays
					scoredPeriodStart
					scoredPeriodEnd
					actualCompleted
				}
				cells {
					horizonDays
					samplingWindowDays
					scoredPeriodStart
					scoredPeriodEnd
					historyWindowStart
					historyWindowEnd
					sufficiency {
						isSufficient
						reason
						daysWithCompletedWork
					}
					forecast {
						probability
						value
					}
					actualCompleted
					outcome
					levelOutcomes {
						confidenceLevel
						forecastValue
						held
					}
				}
			}
		}
	}
`);

const DETERMINATIONS: Record<AnsweredDetermination, Determination> = {
	ALL_WINDOWS_ALIKE: "AllWindowsAlike",
	SOME_WINDOWS_SOUND: "SomeWindowsSound",
	NO_WINDOW_SOUND: "NoWindowSound",
	NOT_ENOUGH_EVIDENCE: "NotEnoughEvidence",
};

const STANDINGS: Record<AnsweredStanding, Standing> = {
	INSIDE: "Inside",
	OUTSIDE: "Outside",
	NOT_DETERMINED: "NotDetermined",
	NOT_TESTED: "NotTested",
};

const NOT_TESTED_REASONS: Record<AnsweredNotTested, NotTestedReason> = {
	USES_FIXED_DATES: "UsesFixedDates",
	NOT_A_POSITIVE_LENGTH: "NotAPositiveLength",
};

const SUFFICIENCIES: Record<AnsweredSufficiency, SufficiencyReason> = {
	SUFFICIENT: "Sufficient",
	TOO_FEW_ACTIVE_DAYS: "TooFewActiveDays",
	DEGENERATE_FORECAST: "DegenerateForecast",
};

const OUTCOMES: Record<AnsweredOutcome, CellOutcome> = {
	OVER_FORECAST: "OverForecast",
	WITHIN_BAND: "WithinBand",
	UNDER_FORECAST: "UnderForecast",
};

const READINGS: Record<AnsweredReading, LevelReading> = {
	SOMETIMES_HELD: "SometimesHeld",
	NEVER_HELD: "NeverHeld",
	ALWAYS_HELD: "AlwaysHeld",
	NOT_EVALUATED: "NotEvaluated",
};

export async function askRealityCheck(
	{ level, number }: ForecastedUnit,
	filter: ForecastFilterChoice,
): Promise<RealityCheckResult> {
	const { unit } = await askGraphQl(document, { level, number, filter });
	const check = answeredBy({ level, number }, unit?.realityCheck);
	const { currentSettingNotTestedReason: notTested, ...soundWindow } =
		check.soundWindow;
	return {
		...check,
		excludedSummary: check.excludedSummary ?? null,
		soundWindow: {
			...soundWindow,
			determination: DETERMINATIONS[soundWindow.determination],
			currentSettingStanding: STANDINGS[soundWindow.currentSettingStanding],
			currentSettingNotTestedReason: notTested
				? NOT_TESTED_REASONS[notTested]
				: null,
		},
		levelCoverage: check.levelCoverage.map((line) => ({
			...line,
			reading: READINGS[line.reading],
		})),
		cells: check.cells.map((cell) => ({
			...cell,
			sufficiency: {
				...cell.sufficiency,
				reason: SUFFICIENCIES[cell.sufficiency.reason],
			},
			forecast: cell.forecast ?? null,
			actualCompleted: cell.actualCompleted ?? null,
			outcome: cell.outcome ? OUTCOMES[cell.outcome] : null,
			levelOutcomes: cell.levelOutcomes ?? null,
		})),
	};
}
