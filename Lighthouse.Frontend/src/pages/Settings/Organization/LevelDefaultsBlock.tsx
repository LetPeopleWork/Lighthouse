import type { IMappedLevel } from "../../../models/Mapping/ConnectionMapping";

interface LevelDefaultsBlockProps {
	connectionId: number;
	level: IMappedLevel;
	version: string;
}

export function LevelDefaultsBlock(_props: LevelDefaultsBlockProps) {
	return null;
}
