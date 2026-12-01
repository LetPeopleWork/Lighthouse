import type { ILevel } from "./Level";

/** The four names a level is renamed to: its unit and its item, singular and plural. */
export type ILevelNames = Omit<ILevel, "level" | "ordinal" | "unitCount">;
