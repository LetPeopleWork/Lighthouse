import { z } from "zod";

/** The Team level, where the work is done: levels are named by number, never by a word people can rename. */
export const TEAM_LEVEL = 1;

/** The level above the Teams, the one that holds Portfolios. */
export const PORTFOLIO_LEVEL = 2;

/** The number of a level, as every address and answer of the API names it. */
export type UnitLevel = typeof TEAM_LEVEL | typeof PORTFOLIO_LEVEL;

export const UnitLevelSchema = z.union([
	z.literal(TEAM_LEVEL),
	z.literal(PORTFOLIO_LEVEL),
]);
