import type { WizardFrameAction } from "../../../components/Common/CreateWizards/WizardStepperFrame";
import type { ILevel } from "../../../models/Levels/Level";
import type { IReportTemplates, ReportOwnerRole } from "../models/Report";
import type { IReportCreationOwner } from "../models/ReportsAcrossOwners";
import { ownerOfReport, roleOfOwner } from "../unit/reportOwner";
import type { ReportInTheMaking } from "../unit/wizard/reportInTheMaking";
import { type BulkRun, reportsWord } from "./BulkResult";
import {
	isOverTheCeiling,
	OVER_THE_CEILING_ID,
	type OwnersOnLevel,
	type OwnersStatus,
} from "./OwnerStep";
import type { useBulkReportCreation } from "./useBulkReportCreation";

export const TYPE_STEP = 0;

/** Type, then the type's own steps, then who gets the report. */
export const stepLabelsOf = (report: ReportInTheMaking): string[] => [
	"Type",
	...report.stepLabels,
	"Owners",
];
export const ownerStepOf = (report: ReportInTheMaking): number =>
	stepLabelsOf(report).length - 1;

export const createLabelOf = (count: number): string =>
	`Create ${count} ${reportsWord(count)}`;

export const nextActionOf = (
	activeStep: number,
	report: ReportInTheMaking,
	templates: IReportTemplates,
	onNext: () => void,
): WizardFrameAction | undefined => {
	if (activeStep === ownerStepOf(report)) return undefined;
	const step = report.stepAt(activeStep - 1);
	return {
		label: "Next",
		onClick: onNext,
		disabled: step !== undefined && !step.canMoveOn(false, templates),
	};
};

export const createActionOf = (
	isOwnerStep: boolean,
	pickedCount: number,
	ownersStatus: OwnersStatus,
	onCreate: () => void,
): WizardFrameAction | undefined =>
	isOwnerStep
		? {
				label: createLabelOf(pickedCount),
				onClick: onCreate,
				disabled:
					ownersStatus !== "ready" ||
					pickedCount === 0 ||
					isOverTheCeiling(pickedCount),
				describedBy: isOverTheCeiling(pickedCount)
					? OVER_THE_CEILING_ID
					: undefined,
			}
		: undefined;

export const runOf = (
	creation: ReturnType<typeof useBulkReportCreation>,
): BulkRun | null => {
	if (creation.isPending) return { status: "pending" };
	if (creation.isError) return { status: "error" };
	if (creation.isSuccess) return { status: "success", outcomes: creation.data };
	return null;
};

const byName = (left: IReportCreationOwner, right: IReportCreationOwner) =>
	left.ownerName.localeCompare(right.ownerName);

/**
 * The units the reader may create on, one group per level that holds any, the top level first, as the last step
 * lists them. Only the structure's levels are listed: a unit on a level the structure does not name has no place
 * to be shown at.
 */
export const unitsToCreateOn = (
	units: readonly IReportCreationOwner[],
	levels: readonly ILevel[],
	isAdminOf: (unit: IReportCreationOwner) => boolean,
): OwnersOnLevel[] => {
	const mine = units.filter(isAdminOf).sort(byName);
	return [...levels]
		.sort((upper, lower) => lower.ordinal - upper.ordinal)
		.map(({ level }) => ({
			level,
			owners: mine.filter((unit) => unit.ownerLevel === level),
		}))
		.filter((group) => group.owners.length > 0);
};

/**
 * The levels whose charts the wizard offers: those of the units the reader may create on. While that is not known,
 * or there is none, those of every listed unit, which offers less and never more, so nothing picked is lost later.
 */
export const rolesToOfferFor = (
	listed: readonly IReportCreationOwner[],
	groups: readonly OwnersOnLevel[],
	status: OwnersStatus,
): ReportOwnerRole[] => {
	const mayCreateOn = groups.flatMap(({ owners }) => owners);
	const units =
		status === "ready" && mayCreateOn.length > 0 ? mayCreateOn : listed;
	return units.map((unit) => roleOfOwner(ownerOfReport(unit)));
};

export const withToggled = (
	picked: ReadonlySet<string>,
	key: string,
): ReadonlySet<string> => {
	const next = new Set(picked);
	if (!next.delete(key)) next.add(key);
	return next;
};
