import {
	PORTFOLIO_LEVEL,
	TEAM_LEVEL,
	type UnitLevel,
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

/** The level a number in an address names, or nothing when no unit lives on that level. */
export const levelOfAddress = (
	level: string | undefined,
): UnitLevel | undefined => {
	switch (level) {
		case String(TEAM_LEVEL):
			return TEAM_LEVEL;
		case String(PORTFOLIO_LEVEL):
			return PORTFOLIO_LEVEL;
		default:
			return undefined;
	}
};

/** The level a list of units on the overview belongs to. */
export const levelOfCollection = (api: "teams" | "portfolios"): UnitLevel =>
	api === "teams" ? TEAM_LEVEL : PORTFOLIO_LEVEL;
