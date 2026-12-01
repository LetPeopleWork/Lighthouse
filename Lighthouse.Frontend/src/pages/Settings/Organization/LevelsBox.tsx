import WarningAmberIcon from "@mui/icons-material/WarningAmber";
import Box from "@mui/material/Box";
import Button from "@mui/material/Button";
import Table from "@mui/material/Table";
import TableBody from "@mui/material/TableBody";
import TableCell from "@mui/material/TableCell";
import TableHead from "@mui/material/TableHead";
import TableRow from "@mui/material/TableRow";
import Tooltip from "@mui/material/Tooltip";
import Typography from "@mui/material/Typography";
import type React from "react";
import { useContext, useState } from "react";
import { LicenseTooltip } from "../../../components/App/License/LicenseToolTip";
import InputGroup from "../../../components/Common/InputGroup/InputGroup";
import { TERMINOLOGY_PREMIUM_EXPLANATION } from "../../../components/TerminologyConfiguration";
import { useLevels } from "../../../hooks/useLevels";
import { useLicenseRestrictions } from "../../../hooks/useLicenseRestrictions";
import { useRbac } from "../../../hooks/useRbac";
import type { ILevel } from "../../../models/Levels/Level";
import type { ILevelNames } from "../../../models/Levels/LevelNames";
import { ApiError } from "../../../services/Api/ApiError";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { UsageDataEventName } from "../../../services/Api/UsageDataEventName";
import { useTerminology } from "../../../services/TerminologyContext";
import { useUsageDataReporter } from "../../../services/UsageData/usageDataReporter";
import { fireAndForget } from "../../../utils/fireAndForget";
import { WidgetBody } from "../../Common/MetricsView/WidgetShell";
import RemoveLevelDialog from "./RemoveLevelDialog";
import RenameLevelDialog from "./RenameLevelDialog";

const HOW_MANY_LEVELS: Readonly<Record<number, string>> = {
	1: "Your organization has one level.",
	2: "Your organization has two levels.",
};

const COULD_NOT_LOAD_THE_LEVELS = "Could not load the levels.";

const COULD_NOT_SAVE = "Could not save. Try again.";

const LEVEL_HOLDS_UNITS = "level-holds-units";

// A count the levels read did not give is not taken for an empty level: the server stays the judge.
const whyItCannotBeRemoved = (level: ILevel): string | undefined => {
	if (level.unitCount === undefined) {
		return "";
	}
	return level.unitCount > 0
		? `Delete the ${level.unitCount} ${level.unitPlural} first to remove this level.`
		: undefined;
};

// The level where the work is done is always level 1; every level above it groups the one below.
const whatTheLevelDoes = (level: ILevel): string =>
	level.ordinal === 1 ? "Where the work is done" : "Groups the level below";

/** How a System Admin renames a level from its row; undefined for anybody else. */
interface LevelRenaming {
	readonly isPremium: boolean;
	readonly onEdit: (level: ILevel) => void;
}

/** How a System Admin removes the level above from its row; undefined for anybody else. */
interface LevelRemoval {
	readonly isSaving: boolean;
	readonly onRemove: (level: ILevel) => void;
}

const RemoveLevel: React.FC<{ level: ILevel; removal: LevelRemoval }> = ({
	level,
	removal,
}) => {
	const reason = whyItCannotBeRemoved(level);
	return (
		<Tooltip title={reason ?? ""}>
			<span>
				<Button
					size="small"
					color="error"
					disabled={reason !== undefined || removal.isSaving}
					onClick={() => removal.onRemove(level)}
				>
					Remove
				</Button>
			</span>
		</Tooltip>
	);
};

const EditLevel: React.FC<{
	level: ILevel;
	renaming: LevelRenaming;
}> = ({ level, renaming }) => (
	<LicenseTooltip
		canUseFeature={renaming.isPremium}
		defaultTooltip=""
		premiumExtraInfo={TERMINOLOGY_PREMIUM_EXPLANATION}
	>
		<span>
			<Button
				size="small"
				disabled={!renaming.isPremium}
				onClick={() => renaming.onEdit(level)}
			>
				Edit
			</Button>
		</span>
	</LicenseTooltip>
);

const LevelRow: React.FC<{
	level: ILevel;
	renaming?: LevelRenaming;
	removal?: LevelRemoval;
}> = ({ level, renaming, removal }) => (
	<TableRow>
		<TableCell>{level.ordinal}</TableCell>
		<TableCell>{`${level.unitSingular} · ${level.unitPlural}`}</TableCell>
		<TableCell>{`${level.itemSingular} · ${level.itemPlural}`}</TableCell>
		<TableCell>
			<Typography variant="body2" color="text.secondary">
				{whatTheLevelDoes(level)}
			</Typography>
		</TableCell>
		{renaming && (
			<TableCell align="right">
				<EditLevel level={level} renaming={renaming} />
				{removal && level.ordinal > 1 && (
					<RemoveLevel level={level} removal={removal} />
				)}
			</TableCell>
		)}
	</TableRow>
);

const LevelTable: React.FC<{
	levels: readonly ILevel[];
	renaming?: LevelRenaming;
	removal?: LevelRemoval;
}> = ({ levels, renaming, removal }) => (
	<Table size="small" aria-label="Levels">
		<TableHead>
			<TableRow>
				<TableCell>Level</TableCell>
				<TableCell>Unit</TableCell>
				<TableCell>Item</TableCell>
				<TableCell />
				{renaming && <TableCell />}
			</TableRow>
		</TableHead>
		<TableBody>
			{levels.map((level) => (
				<LevelRow
					key={level.level}
					level={level}
					renaming={renaming}
					removal={removal}
				/>
			))}
		</TableBody>
	</Table>
);

const CouldNotLoadTheLevels: React.FC<{ onTryAgain: () => void }> = ({
	onTryAgain,
}) => (
	<Box sx={{ display: "flex", alignItems: "center", gap: 1, p: 2 }}>
		<WarningAmberIcon color="warning" fontSize="small" />
		<Typography variant="body2" color="text.secondary">
			{COULD_NOT_LOAD_THE_LEVELS}
		</Typography>
		<Button size="small" onClick={onTryAgain}>
			Try again
		</Button>
	</Box>
);

const LevelsFrame: React.FC<
	Readonly<{
		status: "loading" | "ready" | "error";
		children: React.ReactNode;
	}>
> = ({ status, children }) => (
	<InputGroup title="Levels" initiallyExpanded={true}>
		<Box data-widget-status={status} sx={{ width: "100%" }}>
			{children}
		</Box>
	</InputGroup>
);

const useIsSystemAdmin = (): boolean => {
	const rbac = useRbac();
	return !rbac.isLoading && !rbac.loadFailed && rbac.isSystemAdmin;
};

/** Lets a System Admin rename a level; every screen reads the new words once the rename is saved. */
const useLevelRenaming = (
	isSystemAdmin: boolean,
	askForTheLevelsAgain: () => void,
) => {
	const { licenseStatus } = useLicenseRestrictions();
	const { levelService } = useContext(ApiServiceContext);
	const { refetchTerminology } = useTerminology();
	const reportUsage = useUsageDataReporter();
	const [levelBeingRenamed, setLevelBeingRenamed] = useState<
		ILevel | undefined
	>(undefined);

	const renaming: LevelRenaming | undefined = isSystemAdmin
		? {
				isPremium: licenseStatus?.canUsePremiumFeatures ?? true,
				onEdit: setLevelBeingRenamed,
			}
		: undefined;

	const saveTheRename = async (level: ILevel, names: ILevelNames) => {
		await levelService.renameLevel(level.level, names);
		refetchTerminology();
		askForTheLevelsAgain();
		reportUsage({ name: UsageDataEventName.LevelRenamed });
	};

	return {
		renaming,
		levelBeingRenamed,
		saveTheRename,
		stopRenaming: () => setLevelBeingRenamed(undefined),
	};
};

/**
 * Lets a System Admin remove the empty level above and add it back. Every screen reads the levels again after
 * either, and a removal refused because the level holds units reads them again so the count shown is current.
 */
const useLevelAboveChanges = (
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

const AddLevelAbove: React.FC<{
	leaf: ILevel;
	isAdding: boolean;
	addFailed: boolean;
	onAdd: () => void;
}> = ({ leaf, isAdding, addFailed, onAdd }) => (
	<Box sx={{ mt: 1 }}>
		<Button size="small" disabled={isAdding} onClick={onAdd}>
			{`+ Add a level above ${leaf.unitPlural}`}
		</Button>
		{addFailed && (
			<Typography variant="body2" color="error">
				{COULD_NOT_SAVE}
			</Typography>
		)}
	</Box>
);

/** The levels Lighthouse holds, in the words the organisation gave them; a System Admin renames and removes them here. */
const LevelsBox: React.FC = () => {
	const levels = useLevels();
	const isSystemAdmin = useIsSystemAdmin();
	const { renaming, levelBeingRenamed, saveTheRename, stopRenaming } =
		useLevelRenaming(isSystemAdmin, levels.askAgain);
	const { removal, levelBeingRemoved, removeTheLevel, stopRemoving, adding } =
		useLevelAboveChanges(isSystemAdmin, levels.askAgain);
	const leaf = levels.answer?.find((level) => level.ordinal === 1);

	if (levels.isFailed) {
		return (
			<LevelsFrame status="error">
				<CouldNotLoadTheLevels onTryAgain={levels.askAgain} />
			</LevelsFrame>
		);
	}

	const status = levels.answer === undefined ? "loading" : "ready";
	return (
		<LevelsFrame status={status}>
			<WidgetBody widgetKey="levels" status={status} hasContentToDim={true}>
				{levels.answer !== undefined && (
					<Typography variant="body1" sx={{ mb: 1 }}>
						{HOW_MANY_LEVELS[levels.answer.length]}
					</Typography>
				)}
				<LevelTable
					levels={levels.answer ?? []}
					renaming={renaming}
					removal={removal}
				/>
				{adding && leaf && levels.answer?.length === 1 && (
					<AddLevelAbove
						leaf={leaf}
						isAdding={adding.isAdding}
						addFailed={adding.addFailed}
						onAdd={adding.add}
					/>
				)}
			</WidgetBody>
			{levelBeingRenamed && (
				<RenameLevelDialog
					level={levelBeingRenamed}
					onSave={(names) => saveTheRename(levelBeingRenamed, names)}
					onClose={stopRenaming}
				/>
			)}
			{levelBeingRemoved && leaf && (
				<RemoveLevelDialog
					level={levelBeingRemoved}
					remainingUnitPlural={leaf.unitPlural}
					onRemove={removeTheLevel}
					onClose={stopRemoving}
				/>
			)}
		</LevelsFrame>
	);
};

export default LevelsBox;
