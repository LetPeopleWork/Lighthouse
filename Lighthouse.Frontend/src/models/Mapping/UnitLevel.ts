import { z } from "zod";

/** The Team level, where the work is done: levels are named by number, never by a word people can rename. */
export const TEAM_LEVEL = 1;

/** The level right above the leaf units; only a rule tied to that place names it. */
export const LEVEL_ABOVE_THE_LEAF_UNITS = 2;

/** Whether a level is the one right above the Teams, the only one with the size, ownership, estimation and dependency settings. */
export const isRightAboveTheLeafUnits = (level: number): boolean =>
	level === LEVEL_ABOVE_THE_LEAF_UNITS;

/** The number of a level above the Teams, whose units are upper units; built only by checking the number. */
export type UpperUnitLevel = number & { readonly isAboveTheTeams: true };

/** A level whose units are listed as upper units: the level above the Teams, or any level checked to be above them. */
export type UpperLevelOfList =
	| UpperUnitLevel
	| typeof LEVEL_ABOVE_THE_LEAF_UNITS;

export const UnitLevelSchema = z.number().int().min(TEAM_LEVEL);
