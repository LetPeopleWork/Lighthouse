import ChevronRightIcon from "@mui/icons-material/ChevronRight";
import WarningAmberIcon from "@mui/icons-material/WarningAmber";
import Alert from "@mui/material/Alert";
import Box from "@mui/material/Box";
import Button from "@mui/material/Button";
import Table from "@mui/material/Table";
import TableBody from "@mui/material/TableBody";
import TableCell from "@mui/material/TableCell";
import TableHead from "@mui/material/TableHead";
import TableRow from "@mui/material/TableRow";
import Typography from "@mui/material/Typography";
import type React from "react";
import { useContext, useState } from "react";
import { Link as RouterLink } from "react-router";
import { LicenseTooltip } from "../../../components/App/License/LicenseToolTip";
import { COULD_NOT_SAVE } from "../../../components/Common/ConnectionMapping/couldNotSave";
import InputGroup from "../../../components/Common/InputGroup/InputGroup";
import { TERMINOLOGY_PREMIUM_EXPLANATION } from "../../../components/TerminologyConfiguration";
import { useLevels } from "../../../hooks/useLevels";
import { useLevelsMappedOn } from "../../../hooks/useLevelsMappedOn";
import { useLicenseRestrictions } from "../../../hooks/useLicenseRestrictions";
import { useRbac } from "../../../hooks/useRbac";
import {
	type ILevel,
	inOrdinalOrder,
	LEAF_UNITS_PLACE,
	PLACE_RIGHT_ABOVE_THE_LEAF_UNITS,
} from "../../../models/Levels/Level";
import type { ILevelNames } from "../../../models/Levels/LevelNames";
import { settingsTabPath } from "../../../models/Settings/settingsAreas";
import { ApiError } from "../../../services/Api/ApiError";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { UsageDataEventName } from "../../../services/Api/UsageDataEventName";
import { useTerminology } from "../../../services/TerminologyContext";
import { useUsageDataReporter } from "../../../services/UsageData/usageDataReporter";
import { WidgetBody } from "../../Common/MetricsView/WidgetShell";
import AddLevelOnTopButton from "./AddLevelOnTopButton";
import LevelNamesDialog from "./LevelNamesDialog";
import LevelNameTipButton from "./LevelNameTipButton";
import { ITEM_NAME_TIP, NAME_TIP } from "./levelNameTips";
import RemoveLevelButton from "./RemoveLevelButton";
import RemoveLevelDialog from "./RemoveLevelDialog";
import RenameLevelDialog from "./RenameLevelDialog";
import { type LevelRemoval, useTopLevelChanges } from "./useTopLevelChanges";

const HOW_MANY_LEVELS: Readonly<Record<number, string>> = {
	1: "Your organization has one level",
	2: "Your organization has two levels",
	3: "Your organization has three levels",
	4: "Your organization has four levels",
};

const howManyLevels = (count: number): string =>
	HOW_MANY_LEVELS[count] ?? `Your organization has ${count} levels`;

const joinedWithAnd = (words: readonly string[]): string => {
	if (words.length <= 2) {
		return words.join(" and ");
	}
	return `${words.slice(0, -1).join(", ")}, and ${words.at(-1)}`;
};

// The sentence reads from the top level down, in the words of the levels.
const describeTheLevels = (levels: readonly ILevel[]): string => {
	const holds = inOrdinalOrder(levels)
		.reverse()
		.map((level) => `${level.unitPlural} hold ${level.itemPlural}`);
	const list =
		holds.length <= 2
			? holds.join(", and ")
			: `${holds.slice(0, -1).join(", ")}, and ${holds.at(-1)}`;
	return `${howManyLevels(levels.length)}: ${list}.`;
};

const frozenNotice = (frozen: readonly ILevel[]): string =>
	`Without Premium, ${joinedWithAnd(frozen.map((level) => level.unitPlural))} are frozen: you can open and delete them, but they are not refreshed and cannot be changed. Renew Premium to use them again.`;

const EMPTY_NAMES: ILevelNames = {
	unitSingular: "",
	unitPlural: "",
	itemSingular: "",
	itemPlural: "",
};

// A refusal carries its own text, such as the one naming Premium; anything else is the general could-not-save line.
const textOfTheRefusal = (error: unknown): string =>
	error instanceof ApiError && error.message ? error.message : COULD_NOT_SAVE;

const COULD_NOT_LOAD_THE_LEVELS = "Could not load the levels.";

// Every level above the one where the work is done groups the one below.
const isWhereTheWorkIsDone = (level: ILevel): boolean =>
	level.ordinal === LEAF_UNITS_PLACE;

/** How a System Admin renames a level from its row; undefined for anybody else. */
interface LevelRenaming {
	readonly isPremium: boolean;
	readonly onEdit: (level: ILevel) => void;
}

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

const CONNECTION_MAPPING_PATH = settingsTabPath(
	"organization",
	"connection-mapping",
);

const NotSetUpYet: React.FC = () => (
	<Box sx={{ display: "flex", alignItems: "center", gap: 1, flexWrap: "wrap" }}>
		<Typography variant="body2" color="text.secondary">
			not set up yet
		</Typography>
		<Button
			size="small"
			component={RouterLink}
			to={CONNECTION_MAPPING_PATH}
			endIcon={<ChevronRightIcon />}
		>
			Set up in Connection mapping
		</Button>
	</Box>
);

// Nothing is said while the mapping is on its way, and a level the answer does not list is not marked either:
// only an answer that names the level with no connection tells the admin it needs setting up.
const MappedCell: React.FC<{ level: ILevel }> = ({ level }) => {
	const mappedOn = useLevelsMappedOn();
	if (mappedOn.isFailed) {
		return (
			<Box sx={{ display: "flex", alignItems: "center", gap: 1 }}>
				<Typography variant="body2" color="text.secondary">
					Could not read
				</Typography>
				<Button size="small" onClick={mappedOn.askAgain}>
					Try again
				</Button>
			</Box>
		);
	}
	const names = mappedOn.answer?.find(
		(entry) => entry.level === level.level,
	)?.mappedOn;
	if (names === undefined) {
		return null;
	}
	return names.length === 0 ? (
		<NotSetUpYet />
	) : (
		<Typography variant="body2">{names.join(", ")}</Typography>
	);
};

const LevelRow: React.FC<{
	level: ILevel;
	isTop: boolean;
	renaming?: LevelRenaming;
	removal?: LevelRemoval;
}> = ({ level, isTop, renaming, removal }) => (
	<TableRow>
		<TableCell>{level.ordinal}</TableCell>
		<TableCell>{`${level.unitSingular} · ${level.unitPlural}`}</TableCell>
		<TableCell>{`${level.itemSingular} · ${level.itemPlural}`}</TableCell>
		<TableCell>
			<MappedCell level={level} />
		</TableCell>
		{renaming && (
			<TableCell align="right">
				<EditLevel level={level} renaming={renaming} />
				{removal && isTop && !isWhereTheWorkIsDone(level) && (
					<RemoveLevelButton level={level} removal={removal} />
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
				<TableCell>
					Name
					<LevelNameTipButton column="Name" tip={NAME_TIP} />
				</TableCell>
				<TableCell>
					Item name
					<LevelNameTipButton column="Item name" tip={ITEM_NAME_TIP} />
				</TableCell>
				<TableCell>{levels.length > 0 ? "Mapped" : null}</TableCell>
				{renaming && <TableCell />}
			</TableRow>
		</TableHead>
		<TableBody>
			{inOrdinalOrder(levels)
				.reverse()
				.map((level, index) => (
					<LevelRow
						key={level.level}
						level={level}
						isTop={index === 0}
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

/** The levels Lighthouse holds, in the words the organisation gave them; a System Admin renames and removes them here. */
const LevelsBox: React.FC = () => {
	const levels = useLevels();
	const isSystemAdmin = useIsSystemAdmin();
	const { renaming, levelBeingRenamed, saveTheRename, stopRenaming } =
		useLevelRenaming(isSystemAdmin, levels.askAgain);
	const {
		removal,
		levelBeingRemoved,
		removeTheLevel,
		stopRemoving,
		addingOnTopOf,
		addANamedLevel,
		startAddingOnTop,
		stopAdding,
	} = useTopLevelChanges(isSystemAdmin, levels.askAgain);
	const { licenseStatus } = useLicenseRestrictions();
	const frozenLevels = (levels.answer ?? []).filter(
		(level) => level.ordinal > PLACE_RIGHT_ABOVE_THE_LEAF_UNITS,
	);
	const leaf = levels.answer?.find(isWhereTheWorkIsDone);
	const topLevel = levels.answer
		? inOrdinalOrder(levels.answer).at(-1)
		: undefined;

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
						{describeTheLevels(levels.answer)}
					</Typography>
				)}
				{licenseStatus?.canUsePremiumFeatures === false &&
					frozenLevels.length > 0 && (
						<Alert severity="info" sx={{ mb: 1 }}>
							{frozenNotice(inOrdinalOrder(frozenLevels))}
						</Alert>
					)}
				{startAddingOnTop && renaming && topLevel && (
					<AddLevelOnTopButton
						topLevel={topLevel}
						canAdd={renaming.isPremium || levels.answer?.length === 1}
						onAdd={startAddingOnTop}
					/>
				)}
				<LevelTable
					levels={levels.answer ?? []}
					renaming={renaming}
					removal={removal}
				/>
			</WidgetBody>
			{levelBeingRenamed && (
				<RenameLevelDialog
					level={levelBeingRenamed}
					onSave={(names) => saveTheRename(levelBeingRenamed, names)}
					onClose={stopRenaming}
				/>
			)}
			{addingOnTopOf && (
				<LevelNamesDialog
					title={`New level above ${addingOnTopOf.unitPlural}`}
					initialNames={EMPTY_NAMES}
					actionLabel="Add"
					onSave={addANamedLevel}
					onClose={stopAdding}
					describeFailure={textOfTheRefusal}
				/>
			)}
			{levelBeingRemoved && leaf && levels.answer && (
				<RemoveLevelDialog
					level={levelBeingRemoved}
					levels={levels.answer}
					onRemove={removeTheLevel}
					onClose={stopRemoving}
				/>
			)}
		</LevelsFrame>
	);
};

export default LevelsBox;
