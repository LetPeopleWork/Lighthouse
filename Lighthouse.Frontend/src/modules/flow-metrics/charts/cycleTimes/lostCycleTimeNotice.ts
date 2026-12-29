import { LICENSE_UNREADABLE_MESSAGE } from "../../../../hooks/useLicenseRestrictions";
import type { ILicenseStatus } from "../../../../models/ILicenseStatus";
import type { INamedCycleTimeDefinition } from "../../../../models/Metrics/NamedCycleTime";

/**
 * Why a report cannot draw the Cycle Time it names. Without Premium none is offered, so a definition that is
 * not found says nothing about whether it still exists.
 */
export const lostCycleTimeNotice = (
	cycleTime: string,
	chosen: INamedCycleTimeDefinition | null | undefined,
	license: ILicenseStatus | null,
): string => {
	if (chosen) {
		return `The ${cycleTime} "${chosen.name}" cannot be worked out until its states are fixed.`;
	}
	if (license === null) return LICENSE_UNREADABLE_MESSAGE;
	return license.canUsePremiumFeatures
		? `The ${cycleTime} chosen for this section no longer exists.`
		: `The ${cycleTime} chosen for this section needs a Premium licence.`;
};
