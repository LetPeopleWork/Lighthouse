import {
	PORTFOLIO_LEVEL,
	TEAM_LEVEL,
	type UnitLevel,
	type UpperUnitLevel,
} from "../Mapping/UnitLevel";

const unitsOf = (level: number): string => `/levels/${level}/units`;

/** The page of a unit on any level; a tab and, on the reports tab, one report can be named. */
export const unitAddress = (
	level: UnitLevel,
	unit: number | string,
	tab?: string,
	reportId?: number | string,
): string =>
	[unitsOf(level), unit, tab, tab === undefined ? undefined : reportId]
		.filter((part) => part !== undefined)
		.join("/");

/** The page that creates a unit of a level, and the unit it starts as a copy of when there is one. */
export const newUnitAddress = (level: UnitLevel, cloneFrom?: number): string =>
	cloneFrom === undefined
		? `${unitsOf(level)}/new`
		: `${unitsOf(level)}/new?cloneFrom=${cloneFrom}`;

/**
 * Where an address of the old kind leads: the rest of it, after /teams or /portfolios, tells the page,
 * and what was asked for in the query stays.
 */
export const addressOfOldLink = (
	level: UnitLevel,
	rest: string,
	search = "",
): string => {
	const [first, second, third] = rest.split("/").filter((part) => part !== "");

	if (first === undefined) {
		return "/";
	}

	if (first === "new") {
		return `${newUnitAddress(level)}${search}`;
	}

	if (first === "edit" && second !== undefined) {
		return `${unitAddress(level, second, "settings")}${search}`;
	}

	return `${unitAddress(level, first, second, third)}${search}`;
};

/** The level a number in an address names, or nothing when the address names no level. */
export const levelOfAddress = (
	level: string | undefined,
): UnitLevel | undefined => {
	if (level === undefined || !/^\d+$/.test(level)) {
		return undefined;
	}

	const number = Number(level);
	return number >= TEAM_LEVEL ? number : undefined;
};

/** Whether units of the level sit above the Teams, and so are shown on the page of every upper unit. */
export const isUpperLevel = (level: UnitLevel): level is UpperUnitLevel =>
	level > TEAM_LEVEL;

/** The level above the Teams a number in an address names, or nothing when it names the Teams or no level. */
export const upperLevelOfAddress = (
	level: string | undefined,
): UpperUnitLevel | undefined => {
	const named = levelOfAddress(level);
	return named !== undefined && isUpperLevel(named) ? named : undefined;
};

/** The level a list of units on the overview belongs to. */
export const levelOfCollection = (api: "teams" | "portfolios"): UnitLevel =>
	api === "teams" ? TEAM_LEVEL : PORTFOLIO_LEVEL;
