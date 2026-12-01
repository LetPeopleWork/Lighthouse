import { useContext, useState } from "react";
import type { ILevel } from "../../../models/Levels/Level";
import { ApiError } from "../../../services/Api/ApiError";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { UsageDataEventName } from "../../../services/Api/UsageDataEventName";
import { useTerminology } from "../../../services/TerminologyContext";
import { useUsageDataReporter } from "../../../services/UsageData/usageDataReporter";
import { fireAndForget } from "../../../utils/fireAndForget";

const LEVEL_HOLDS_UNITS = "level-holds-units";

/** How a System Admin removes the level above from its row; undefined for anybody else. */
export interface LevelRemoval {
	readonly isSaving: boolean;
	readonly onRemove: (level: ILevel) => void;
}

/**
 * Lets a System Admin remove the empty level above and add it back. Every screen reads the levels again after
 * either, and a removal refused because the level holds units reads them again so the count shown is current.
 */
export const useLevelAboveChanges = (
	isSystemAdmin: boolean,
	askForTheLevelsAgain: () => void,
) => {
	const { levelService } = useContext(ApiServiceContext);
	const { refetchTerminology } = useTerminology();
	const reportUsage = useUsageDataReporter();
	const [levelBeingRemoved, setLevelBeingRemoved] = useState<
		ILevel | undefined
	>(undefined);
	const [isAdding, setIsAdding] = useState(false);
	const [addFailed, setAddFailed] = useState(false);

	const removal: LevelRemoval | undefined = isSystemAdmin
		? {
				isSaving: levelBeingRemoved !== undefined,
				onRemove: setLevelBeingRemoved,
			}
		: undefined;

	const removeTheLevel = async () => {
		try {
			await levelService.removeLevelAbove();
		} catch (error) {
			if (
				error instanceof ApiError &&
				error.problemCode === LEVEL_HOLDS_UNITS
			) {
				askForTheLevelsAgain();
			}
			throw error;
		}
		refetchTerminology();
		askForTheLevelsAgain();
		reportUsage({ name: UsageDataEventName.LevelRemoved });
	};

	const addTheLevel = async () => {
		setIsAdding(true);
		setAddFailed(false);
		try {
			await levelService.addLevelAbove();
			refetchTerminology();
			askForTheLevelsAgain();
		} catch {
			setAddFailed(true);
		} finally {
			setIsAdding(false);
		}
	};

	return {
		removal,
		levelBeingRemoved,
		removeTheLevel,
		stopRemoving: () => setLevelBeingRemoved(undefined),
		adding: isSystemAdmin
			? { isAdding, addFailed, add: () => fireAndForget(addTheLevel()) }
			: undefined,
	};
};
