import type React from "react";
import type { ILevel } from "../../../models/Levels/Level";
import type { ILevelNames } from "../../../models/Levels/LevelNames";
import LevelNamesDialog from "./LevelNamesDialog";

interface RenameLevelDialogProps {
	readonly level: ILevel;
	readonly onSave: (names: ILevelNames) => Promise<void>;
	readonly onClose: () => void;
}

/** Renames a level's unit and item, singular and plural; it opens with the names the level holds. */
const RenameLevelDialog: React.FC<RenameLevelDialogProps> = ({
	level,
	onSave,
	onClose,
}) => (
	<LevelNamesDialog
		title={`Rename level ${level.ordinal}`}
		initialNames={{
			unitSingular: level.unitSingular,
			unitPlural: level.unitPlural,
			itemSingular: level.itemSingular,
			itemPlural: level.itemPlural,
		}}
		actionLabel="Save"
		onSave={onSave}
		onClose={onClose}
	/>
);

export default RenameLevelDialog;
