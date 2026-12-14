import { z } from "zod";

/** The Team level, where the work is done: levels are named by number, never by a word people can rename. */
export const TEAM_LEVEL = 1;

/** The level above the Teams, the one that holds Portfolios. */
export const PORTFOLIO_LEVEL = 2;

/** The number of a level, as every address and answer of the API names it: the Teams are 1, every level above a higher number. */
export type UnitLevel = number;

/** The number of a level above the Teams, whose units are upper units; built only by checking the number. */
export type UpperUnitLevel = number & { readonly isAboveTheTeams: true };

/** A level whose units are listed as upper units: the level above the Teams, or any level checked to be above them. */
export type UpperLevelOfList = UpperUnitLevel | typeof PORTFOLIO_LEVEL;

export const UnitLevelSchema = z.number().int().min(TEAM_LEVEL);
