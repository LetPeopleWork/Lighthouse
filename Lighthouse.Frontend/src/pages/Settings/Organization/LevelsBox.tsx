import WarningAmberIcon from "@mui/icons-material/WarningAmber";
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
import { LicenseTooltip } from "../../../components/App/License/LicenseToolTip";
import InputGroup from "../../../components/Common/InputGroup/InputGroup";
import { useLevels } from "../../../hooks/useLevels";
import { useLicenseRestrictions } from "../../../hooks/useLicenseRestrictions";
import { useRbac } from "../../../hooks/useRbac";
import type { ILevel } from "../../../models/Levels/Level";
import type { ILevelNames } from "../../../models/Levels/LevelNames";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import { UsageDataEventName } from "../../../services/Api/UsageDataEventName";
import { useTerminology } from "../../../services/TerminologyContext";
import { useUsageDataReporter } from "../../../services/UsageData/usageDataReporter";
import { WidgetBody } from "../../Common/MetricsView/WidgetShell";
import RenameLevelDialog from "./RenameLevelDialog";

const HOW_MANY_LEVELS: Readonly<Record<number, string>> = {
	2: "Your organization has two levels.",
};

const COULD_NOT_LOAD_THE_LEVELS = "Could not load the levels.";

// The level where the work is done is always level 1; every level above it groups the one below.
const whatTheLevelDoes = (level: ILevel): string =>
	level.ordinal === 1 ? "Where the work is done" : "Groups the level below";

// Naming the levels is Premium, as Terminology is, so the same explanation is shown.
const PREMIUM_EXPLANATION =
	"Please obtain a premium license to customize terminology.";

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
		premiumExtraInfo={PREMIUM_EXPLANATION}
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

const LevelRow: React.FC<{ level: ILevel; renaming?: LevelRenaming }> = ({
	level,
	renaming,
}) => (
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
			</TableCell>
		)}
	</TableRow>
);

const LevelTable: React.FC<{
	levels: readonly ILevel[];
	renaming?: LevelRenaming;
}> = ({ levels, renaming }) => (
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
				<LevelRow key={level.level} level={level} renaming={renaming} />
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

/** Lets a System Admin rename a level; every screen reads the new words once the rename is saved. */
/** Lets a System Admin rename a level; every screen reads the new words once the rename is saved. */
const useLevelRenaming = (askForTheLevelsAgain: () => void) => {
	const rbac = useRbac();
	const { licenseStatus } = useLicenseRestrictions();
	const { levelService } = useContext(ApiServiceContext);
	const { refetchTerminology } = useTerminology();
	const reportUsage = useUsageDataReporter();
	const [renamed, setRenamed] = useState<ILevel | undefined>(undefined);

	const isSystemAdmin =
		!rbac.isLoading && !rbac.loadFailed && rbac.isSystemAdmin;
	const renaming: LevelRenaming | undefined = isSystemAdmin
		? {
				isPremium: licenseStatus?.canUsePremiumFeatures ?? true,
				onEdit: setRenamed,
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
		renamed,
		saveTheRename,
		stopRenaming: () => setRenamed(undefined),
	};
};

/** The levels Lighthouse holds, in the words the organisation gave them; a System Admin renames them here. */
const LevelsBox: React.FC = () => {
	const levels = useLevels();
	const { renaming, renamed, saveTheRename, stopRenaming } = useLevelRenaming(
		levels.askAgain,
	);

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
				<LevelTable levels={levels.answer ?? []} renaming={renaming} />
			</WidgetBody>
			{renamed && (
				<RenameLevelDialog
					level={renamed}
					onSave={(names) => saveTheRename(renamed, names)}
					onClose={stopRenaming}
				/>
			)}
		</LevelsFrame>
	);
};

export default LevelsBox;
