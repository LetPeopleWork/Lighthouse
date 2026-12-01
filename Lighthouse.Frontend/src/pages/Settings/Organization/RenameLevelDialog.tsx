import type React from "react";
import type { ILevel } from "../../../models/Levels/Level";
import type { ILevelService } from "../../../services/Api/LevelService";

interface RenameLevelDialogProps {
	readonly level: ILevel;
	readonly onSave: (
		names: Parameters<ILevelService["renameLevel"]>[1],
	) => Promise<void>;
	readonly onClose: () => void;
}

const RenameLevelDialog: React.FC<RenameLevelDialogProps> = () => null;

export default RenameLevelDialog;
