import { type ILevel, placeOfLevel } from "../../../models/Levels/Level";
import type { RefreshLog } from "../../../models/SystemInfo/RefreshLog";

export interface RefreshHistoryUnit {
	key: string;
	label: string;
	level: number;
}

interface NamedUnit extends RefreshHistoryUnit {
	name: string;
	isForecast: boolean;
}

const keyOf = (row: RefreshLog) => `${row.type}:${row.entityId}`;

// A level's number does not follow its place, so the number stands in only while the place is not known.
const lowestLevelFirst = (levels: readonly ILevel[] | undefined) => {
	const placeOf = (unit: NamedUnit) =>
		placeOfLevel(levels ?? [], unit.level) ?? unit.level;
	return (a: NamedUnit, b: NamedUnit) => {
		if (a.isForecast !== b.isForecast) {
			return a.isForecast ? 1 : -1;
		}
		const byLevel = a.isForecast ? 0 : placeOf(a) - placeOf(b);
		return byLevel || a.name.localeCompare(b.name);
	};
};

export const rowsOf = (
	rows: readonly RefreshLog[],
	unit: Pick<RefreshHistoryUnit, "key">,
) => rows.filter((row) => keyOf(row) === unit.key);

export const refreshHistoryUnits = (
	rows: readonly RefreshLog[],
	levels: readonly ILevel[] | undefined,
	unitWordOf: (level: number) => string | undefined,
): RefreshHistoryUnit[] => {
	const units = new Map<string, NamedUnit>();
	for (const row of rows) {
		const key = keyOf(row);
		if (!units.has(key)) {
			const isForecast = row.type === "Forecast";
			const word = isForecast ? "Forecast" : unitWordOf(row.level);
			units.set(key, {
				key,
				label: word ? `${word}: ${row.entityName}` : row.entityName,
				name: row.entityName,
				isForecast,
				level: row.level,
			});
		}
	}
	return [...units.values()]
		.sort(lowestLevelFirst(levels))
		.map(({ key, label, level }) => ({ key, label, level }));
};
