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
import InputGroup from "../../../components/Common/InputGroup/InputGroup";
import { useLevels } from "../../../hooks/useLevels";
import type { ILevel } from "../../../models/Levels/Level";
import { WidgetBody } from "../../Common/MetricsView/WidgetShell";

const HOW_MANY_LEVELS: Readonly<Record<number, string>> = {
	2: "Your organization has two levels.",
};

const COULD_NOT_LOAD_THE_LEVELS = "Could not load the levels.";

// The level where the work is done is always level 1; every level above it groups the one below.
const whatTheLevelDoes = (level: ILevel): string =>
	level.ordinal === 1 ? "Where the work is done" : "Groups the level below";

const LevelRow: React.FC<{ level: ILevel }> = ({ level }) => (
	<TableRow>
		<TableCell>{level.ordinal}</TableCell>
		<TableCell>{`${level.unitSingular} · ${level.unitPlural}`}</TableCell>
		<TableCell>{`${level.itemSingular} · ${level.itemPlural}`}</TableCell>
		<TableCell>
			<Typography variant="body2" color="text.secondary">
				{whatTheLevelDoes(level)}
			</Typography>
		</TableCell>
	</TableRow>
);

const LevelTable: React.FC<{ levels: readonly ILevel[] }> = ({ levels }) => (
	<Table size="small" aria-label="Levels">
		<TableHead>
			<TableRow>
				<TableCell>Level</TableCell>
				<TableCell>Unit</TableCell>
				<TableCell>Item</TableCell>
				<TableCell />
			</TableRow>
		</TableHead>
		<TableBody>
			{levels.map((level) => (
				<LevelRow key={level.level} level={level} />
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

/** The levels Lighthouse holds, read-only, in the words the organisation gave them. */
const LevelsBox: React.FC = () => {
	const levels = useLevels();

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
				<LevelTable levels={levels.answer ?? []} />
			</WidgetBody>
		</LevelsFrame>
	);
};

export default LevelsBox;
