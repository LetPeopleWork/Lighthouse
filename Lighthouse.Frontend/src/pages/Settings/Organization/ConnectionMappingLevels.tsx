import WarningAmberIcon from "@mui/icons-material/WarningAmber";
import Box from "@mui/material/Box";
import Button from "@mui/material/Button";
import Paper from "@mui/material/Paper";
import Typography from "@mui/material/Typography";
import type React from "react";
import { typeOnBothLevelsLine } from "../../../components/Common/ConnectionMapping/connectionMappingWords";
import LevelRow from "../../../components/Common/ConnectionMapping/LevelRow";
import type { LevelWords } from "../../../models/Levels/LevelWords";
import {
	type IConnectionMapping,
	type IMappedLevel,
	itemTypeSpellingKey,
} from "../../../models/Mapping/ConnectionMapping";
import type { IAdditionalFieldDefinition } from "../../../models/WorkTracking/AdditionalFieldDefinition";
import type { WorkTrackingSystemType } from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import { LevelDefaultsBlock } from "./LevelDefaultsBlock";

interface ConnectionMappingLevelsProps {
	readonly mapping: IConnectionMapping;
	readonly wordsOf: (level: number) => LevelWords;
	readonly onAdd: (level: IMappedLevel) => void;
	readonly onRemove: (level: IMappedLevel, type: string) => void;
	/** Opens the copy dialog; absent when no other connection of the same tracker kind exists. */
	readonly onCopy?: () => void;
	/** Shows each level's defaults under its types; absent, the levels show their types alone. */
	readonly defaults?: {
		readonly fields: IAdditionalFieldDefinition[];
		readonly tracker?: WorkTrackingSystemType;
		readonly onSaved: () => void;
	};
	/** The write-back block of a level that writes back, shown under its defaults. */
	readonly renderWriteBack?: (
		scope: NonNullable<IMappedLevel["writeBackScope"]>,
	) => React.ReactNode;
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

/** A row of type chips per level of one connection, and a warning line per type both levels list. */
const ConnectionMappingLevels: React.FC<ConnectionMappingLevelsProps> = ({
	mapping,
	wordsOf,
	onAdd,
	onRemove,
	onCopy,
	defaults,
	renderWriteBack,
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
				<Paper key={level.level} variant="outlined" sx={{ p: 2, mb: 2 }}>
					<LevelRow
						level={level}
						words={wordsOf(level.level)}
						onAdd={() => onAdd(level)}
						onRemove={(type) => onRemove(level, type)}
					/>
					{defaults && level.defaults && (
						<LevelDefaultsBlock
							connectionId={mapping.connectionId}
							level={level}
							version={level.defaultsVersion}
							fields={defaults.fields}
							words={wordsOf(level.level)}
							tracker={defaults.tracker}
							onSaved={defaults.onSaved}
						/>
					)}
					{level.writeBackScope && renderWriteBack?.(level.writeBackScope)}
				</Paper>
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
