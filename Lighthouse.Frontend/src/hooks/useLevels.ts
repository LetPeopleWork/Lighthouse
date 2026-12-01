import { useContext } from "react";
import type { ILevel } from "../models/Levels/Level";
import { ApiServiceContext } from "../services/Api/ApiServiceContext";
import type { PageFreshRead } from "./PageFreshRead";
import { usePageFreshQuery } from "./usePageFreshQuery";

const LEVELS = ["levels"] as const;

export interface LevelsRead extends PageFreshRead<ILevel[]> {
	/**
	 * False only once the levels are known to hold the level where the work is done alone. While they are on their
	 * way, or could not be read, it stays true, so an installation with two levels never flashes a one-level screen.
	 */
	hasLevelAbove: boolean;
}

/** The levels of the organisation's structure, the one read every component that shows them shares. */
export function useLevels(): LevelsRead {
	const { levelService } = useContext(ApiServiceContext);
	const read = usePageFreshQuery(LEVELS, () => levelService.getLevels());
	return { ...read, hasLevelAbove: read.answer?.length !== 1 };
}
