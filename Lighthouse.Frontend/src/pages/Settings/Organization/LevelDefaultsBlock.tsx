import type { LevelWords } from "../../../models/Levels/LevelWords";
import type { IMappedLevel } from "../../../models/Mapping/ConnectionMapping";
import type { IAdditionalFieldDefinition } from "../../../models/WorkTracking/AdditionalFieldDefinition";

interface LevelDefaultsBlockProps {
	connectionId: number;
	level: IMappedLevel;
	version: string;
	fields: IAdditionalFieldDefinition[];
	words: LevelWords;
}

export function LevelDefaultsBlock(_props: LevelDefaultsBlockProps) {
	return null;
}
