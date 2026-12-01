import { useContext } from "react";
import type { ILevel } from "../models/Levels/Level";
import { ApiServiceContext } from "../services/Api/ApiServiceContext";
import type { PageFreshRead } from "./PageFreshRead";
import { usePageFreshQuery } from "./usePageFreshQuery";

const LEVELS = ["levels"] as const;

/** The levels of the organisation's structure, the one read every component that shows them shares. */
export function useLevels(): PageFreshRead<ILevel[]> {
	const { levelService } = useContext(ApiServiceContext);
	return usePageFreshQuery(LEVELS, () => levelService.getLevels());
}
