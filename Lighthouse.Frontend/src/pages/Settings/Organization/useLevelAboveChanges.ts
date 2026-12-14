import { useContext, useState } from "react";
import { useUnitListsChanged } from "../../../hooks/useUnitLists";
import type { ILevel } from "../../../models/Levels/Level";
import type { ILevelNames } from "../../../models/Levels/LevelNames";
import { usageDataLevelPlaceOf } from "../../../models/UsageData/UsageData";
import { ApiError } from "../../../services/Api/ApiError";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { UsageDataEventName } from "../../../services/Api/UsageDataEventName";
import { useTerminology } from "../../../services/TerminologyContext";
import { useUsageDataReporter } from "../../../services/UsageData/usageDataReporter";
import { fireAndForget } from "../../../utils/fireAndForget";

const LEVEL_HOLDS_UNITS = "level-holds-units";

const RIGHT_ABOVE_THE_TEAMS = 2;

/** How a System Admin removes the level above from its row; undefined for anybody else. */
export interface LevelRemoval {
	readonly isSaving: boolean;
	readonly onRemove: (level: ILevel) => void;
}

/**
 * Lets a System Admin remove the empty top level, add the level above the Teams back, and add a named level directly
 * above any level. Every screen reads the levels, the words and
 * the unit lists again after either, and a removal refused because the level holds units reads the levels again
 * so the count shown is current.
 */
export const useLevelAboveChanges = (
	isSystemAdmin: boolean,
	askForTheLevelsAgain: () => void,
) => {
	const { levelService } = useContext(ApiServiceContext);
	const { refetchTerminology } = useTerminology();
	const unitListsChanged = useUnitListsChanged();
	const reportUsage = useUsageDataReporter();
	const [levelBeingRemoved, setLevelBeingRemoved] = useState<
		ILevel | undefined
	>(undefined);
	const [levelBeingAddedAbove, setLevelBeingAddedAbove] = useState<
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

	// Without a row chosen, as on the first-run set-up of an organization with two levels, the level right above the
	// Teams is the one removed.
	const removeTheLevel = async () => {
		const removedPlace = levelBeingRemoved?.ordinal ?? RIGHT_ABOVE_THE_TEAMS;
		try {
			await (levelBeingRemoved === undefined
				? levelService.removeLevelAbove()
				: levelService.removeLevelAbove(levelBeingRemoved.level));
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
		fireAndForget(unitListsChanged());
		reportUsage({
			name: UsageDataEventName.LevelRemoved,
			levelPlace: usageDataLevelPlaceOf(removedPlace),
		});
	};

	const addTheLevel = async () => {
		setIsAdding(true);
		setAddFailed(false);
		try {
			await levelService.addLevelAbove();
			refetchTerminology();
			askForTheLevelsAgain();
			fireAndForget(unitListsChanged());
		} catch {
			setAddFailed(true);
		} finally {
			setIsAdding(false);
		}
	};

	// A refusal reads the levels again, so what is shown is current, and reaches the dialog, which shows its text.
	const addANamedLevel = async (below: ILevel, names: ILevelNames) => {
		try {
			await levelService.addLevelAbove(below.level, names);
		} catch (error) {
			askForTheLevelsAgain();
			throw error;
		}
		refetchTerminology();
		askForTheLevelsAgain();
		fireAndForget(unitListsChanged());
		reportUsage({
			name: UsageDataEventName.LevelAdded,
			levelPlace: usageDataLevelPlaceOf(below.ordinal + 1),
		});
	};

	return {
		removal,
		levelBeingAddedAbove,
		addANamedLevel,
		startAddingAbove: isSystemAdmin ? setLevelBeingAddedAbove : undefined,
		stopAdding: () => setLevelBeingAddedAbove(undefined),
		levelBeingRemoved,
		removeTheLevel,
		stopRemoving: () => setLevelBeingRemoved(undefined),
		adding: isSystemAdmin
			? { isAdding, addFailed, add: () => fireAndForget(addTheLevel()) }
			: undefined,
	};
};
