import { useContext } from "react";
import type { ILevelMappedOn } from "../models/Levels/LevelMappedOn";
import { ApiServiceContext } from "../services/Api/ApiServiceContext";
import type { PageFreshRead } from "./PageFreshRead";
import { usePageFreshQuery } from "./usePageFreshQuery";

const LEVELS_MAPPED_ON = ["levels-mapped-on"] as const;

/** Which connections map each level, a read of its own so the Levels table shows without waiting for it. */
export function useLevelsMappedOn(): PageFreshRead<ILevelMappedOn[]> {
	const { levelService } = useContext(ApiServiceContext);
	return usePageFreshQuery(LEVELS_MAPPED_ON, () =>
		levelService.getLevelsMappedOn(),
	);
}
