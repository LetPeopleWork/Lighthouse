import { useEffect } from "react";
import { matchPath } from "react-router";
import { isUpperLevel, levelOfAddress } from "../../models/Units/unitAddress";
import { featuresHeldOf } from "../../models/UsageData/featuresHeldOf";
import type { UsageDataFeaturesHeld } from "../../models/UsageData/UsageData";

type OwnerKind = "Team" | "Portfolio";

/**
 * The band of Features each detail page currently on screen holds, for the tab opening the
 * detector counts on that page.
 *
 * The page's id is only the key that matches a page to its opening, inside this browser. What a
 * page hands in is already a band: the count stays on the page, and neither the count nor the id
 * is ever part of an opening.
 */
const held = new Map<string, UsageDataFeaturesHeld>();
const listeners = new Set<() => void>();

const keyOf = (kind: OwnerKind, id: string): string => `${kind}:${id}`;

/** A leaf unit's page is a Team's, an upper unit's page on any level a Portfolio's; an address naming no level is no one's. */
const kindOnLevel = (level: string | undefined): OwnerKind | undefined => {
	const named = levelOfAddress(level);
	if (named === undefined) {
		return undefined;
	}
	return isUpperLevel(named) ? "Portfolio" : "Team";
};

const owners: readonly {
	route: string;
	kindOf: (level: string | undefined) => OwnerKind | undefined;
}[] = [
	{ route: "/levels/:level/units/:id/*", kindOf: kindOnLevel },
	{ route: "/teams/:id/*", kindOf: () => "Team" },
	{ route: "/portfolios/:id/*", kindOf: () => "Portfolio" },
];

const ownerKeyFor = (pathname: string): string | undefined => {
	for (const owner of owners) {
		const params = matchPath(owner.route, pathname)?.params;
		const kind = params === undefined ? undefined : owner.kindOf(params.level);

		if (params?.id !== undefined && kind !== undefined) {
			return keyOf(kind, params.id);
		}
	}

	return undefined;
};

/** The band the page at this path has handed in, or nothing while it has not. */
export const featuresHeldOnPage = (
	pathname: string,
): UsageDataFeaturesHeld | undefined => {
	const key = ownerKeyFor(pathname);
	return key === undefined ? undefined : held.get(key);
};

/** Calls back each time a page hands in a band, until the returned function is called. */
export const whenAPageHandsInFeaturesHeld = (
	listener: () => void,
): (() => void) => {
	listeners.add(listener);
	return () => {
		listeners.delete(listener);
	};
};

/**
 * Hands the band of the Features a detail page holds to the tab openings counted on it.
 *
 * Nothing is handed while the owner is still loading. Once loading is over, an owner that did not
 * arrive is handed as Unknown, so an opening waiting on it does not wait for ever.
 *
 * A detail page stays mounted when only its id changes, so for a moment it can still hold the
 * owner it showed before. That owner counts as still loading, never as the new one's band.
 */
export const useFeaturesHeldForUsageData = (
	kind: OwnerKind,
	id: number,
	isLoading: boolean,
	loadedOwner: { id: number; featuresCount: number } | undefined,
): void => {
	const loadedId = loadedOwner?.id;
	const featuresCount = loadedOwner?.featuresCount;

	useEffect(() => {
		if (isLoading || (loadedId !== undefined && loadedId !== id)) {
			return;
		}

		const key = keyOf(kind, String(id));
		held.set(key, featuresHeldOf(featuresCount));

		for (const listener of listeners) {
			listener();
		}

		return () => {
			held.delete(key);
		};
	}, [kind, id, isLoading, loadedId, featuresCount]);
};
