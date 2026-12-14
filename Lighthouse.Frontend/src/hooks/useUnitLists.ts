import { useQueryClient } from "@tanstack/react-query";
import { useCallback, useContext } from "react";
import {
	PORTFOLIO_LEVEL,
	TEAM_LEVEL,
	type UpperLevelOfList,
} from "../models/Mapping/UnitLevel";
import type { Portfolio } from "../models/Portfolio/Portfolio";
import type { Team } from "../models/Team/Team";
import { ApiError } from "../services/Api/ApiError";
import { ApiServiceContext } from "../services/Api/ApiServiceContext";
import type { PageFreshRead } from "./PageFreshRead";
import { pageFreshQueryKey } from "./pageFreshQueryKey";
import { usePageFreshLoader, usePageFreshQuery } from "./usePageFreshQuery";

const TEAMS = ["teams"] as const;
const PORTFOLIOS = ["portfolios"] as const;
const UNITS_OF_LEVEL = ["units-of-level"] as const;

interface UnitListOptions {
	/** False keeps the list from being asked for while the component does not need it. */
	enabled?: boolean;
}

const useAskTeams = (): (() => Promise<Team[]>) => {
	const { unitService } = useContext(ApiServiceContext);
	return useCallback(() => unitService.listUnits(TEAM_LEVEL), [unitService]);
};

/** The Teams every component on the page shares, asked once per page and once per own change. */
export function useTeamsQuery(
	options?: UnitListOptions,
): PageFreshRead<Team[]> {
	return usePageFreshQuery(TEAMS, useAskTeams(), options);
}

/** The Portfolios every component on the page shares, asked once per page and once per own change. */
export function usePortfoliosQuery(
	options?: UnitListOptions,
): PageFreshRead<Portfolio[]> {
	return useUnitsOfLevelQuery(PORTFOLIO_LEVEL, options);
}

/**
 * The units of one level above the Teams, asked once per page and once per own change. The level right above the
 * Teams keeps the key every older reader of the Portfolios shares, so the list is asked once.
 */
export function useUnitsOfLevelQuery(
	level: UpperLevelOfList,
	options?: UnitListOptions,
): PageFreshRead<Portfolio[]> {
	const { unitService } = useContext(ApiServiceContext);
	const ask = useCallback(
		() => unitService.listUnits(level),
		[unitService, level],
	);
	const key =
		level === PORTFOLIO_LEVEL ? PORTFOLIOS : [...UNITS_OF_LEVEL, level];
	return usePageFreshQuery(key, ask, options);
}

/** The shared Teams for a caller that needs them as a promise, such as a settings editor's callback. */
export function useTeamsLoader(): () => Promise<Team[]> {
	return usePageFreshLoader(TEAMS, useAskTeams());
}

/**
 * Asks the units of every level again at once, for every component; call it after the user's own create,
 * rename or delete of a unit, so the lists show it without a page move.
 */
export function useUnitListsChanged(): () => Promise<void> {
	const queryClient = useQueryClient();
	return useCallback(async () => {
		await Promise.all(
			[TEAMS, PORTFOLIOS, UNITS_OF_LEVEL].map((list) =>
				queryClient.invalidateQueries({
					queryKey: pageFreshQueryKey(list),
					refetchType: "all",
				}),
			),
		);
	}, [queryClient]);
}

const isRefusal = (failure: unknown): boolean =>
	failure instanceof ApiError && failure.code === 403;

/**
 * The list a reader may count or show: the shared answer, or an empty list when the user may not read the list
 * at all. Undefined means there is nothing to go on yet, or the list could not be loaded.
 */
export const listOf = <T>(read: PageFreshRead<T[]>): T[] | undefined =>
	read.answer ?? (read.isFailed && isRefusal(read.failure) ? [] : undefined);

/** True when the list could not be loaded for a reason other than the user not being allowed to read it. */
export const listCouldNotBeLoaded = <T>(read: PageFreshRead<T[]>): boolean =>
	read.isFailed && !isRefusal(read.failure);
