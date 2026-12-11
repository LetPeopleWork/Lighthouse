import WarningAmberIcon from "@mui/icons-material/WarningAmber";
import Box from "@mui/material/Box";
import Button from "@mui/material/Button";
import Chip from "@mui/material/Chip";
import Stack from "@mui/material/Stack";
import Typography from "@mui/material/Typography";
import type React from "react";
import {
	type IConnectionMapping,
	type IMappedLevel,
	itemTypeSpellingKey,
} from "../../../models/Mapping/ConnectionMapping";
import type { UnitLevel } from "../../../models/Mapping/UnitLevel";
import { typeOnBothLevelsLine } from "./connectionMappingWords";

/** The words a level's units go by, as the organisation named them. */
export interface LevelWords {
	readonly unitSingular: string;
	readonly unitPlural: string;
}

interface ConnectionMappingLevelsProps {
	readonly mapping: IConnectionMapping;
	readonly wordsOf: (level: UnitLevel) => LevelWords;
	readonly onAdd: (level: IMappedLevel) => void;
	readonly onRemove: (level: IMappedLevel, type: string) => void;
	/** Opens the copy dialog; absent when no other connection of the same tracker kind exists. */
	readonly onCopy?: () => void;
}

/** Each type on both levels once, in the spelling of the first level that lists it. */
export const typesOnBothLevels = (
	mapping: Pick<IConnectionMapping, "levels">,
): string[] => {
	const seen = new Set<string>();
	return mapping.levels
		.flatMap((level) => level.types)
		.filter((type) => type.onBothLevels)
		.map((type) => type.name)
		.filter((name) => {
			const key = itemTypeSpellingKey(name);
			if (seen.has(key)) {
				return false;
			}
			seen.add(key);
			return true;
		});
};

const LevelRow: React.FC<{
	level: IMappedLevel;
	words: LevelWords;
	onAdd: () => void;
	onRemove: (type: string) => void;
}> = ({ level, words, onAdd, onRemove }) => (
	<Box sx={{ mb: 2 }}>
		<Typography variant="subtitle2" sx={{ mb: 1 }}>
			{`${words.unitSingular} level`}
		</Typography>
		<Stack direction="row" spacing={1} useFlexGap sx={{ flexWrap: "wrap" }}>
			{level.types.map((type) => (
				<Chip
					key={type.name}
					label={type.name}
					icon={type.onBothLevels ? <WarningAmberIcon /> : undefined}
					color={type.onBothLevels ? "warning" : "default"}
					onDelete={() => onRemove(type.name)}
				/>
			))}
			<Button size="small" onClick={onAdd}>
				+ Add type
			</Button>
		</Stack>
	</Box>
);

/** A row of type chips per level of one connection, and a warning line per type both levels list. */
const ConnectionMappingLevels: React.FC<ConnectionMappingLevelsProps> = ({
	mapping,
	wordsOf,
	onAdd,
	onRemove,
	onCopy,
}) => {
	const unitSingulars = mapping.levels.map(
		(level) => wordsOf(level.level).unitSingular,
	);
	return (
		<Box>
			{onCopy && (
				<Button size="small" onClick={onCopy} sx={{ mb: 2 }}>
					Copy mapping from…
				</Button>
			)}
			{mapping.levels.map((level) => (
				<LevelRow
					key={level.level}
					level={level}
					words={wordsOf(level.level)}
					onAdd={() => onAdd(level)}
					onRemove={(type) => onRemove(level, type)}
				/>
			))}
			{typesOnBothLevels(mapping).map((type) => (
				<Box
					key={type}
					sx={{ display: "flex", alignItems: "center", gap: 1, mt: 1 }}
				>
					<WarningAmberIcon color="warning" fontSize="small" />
					<Typography variant="body2" color="text.secondary">
						{typeOnBothLevelsLine(type, unitSingulars)}
					</Typography>
				</Box>
			))}
		</Box>
	);
};

export default ConnectionMappingLevels;
