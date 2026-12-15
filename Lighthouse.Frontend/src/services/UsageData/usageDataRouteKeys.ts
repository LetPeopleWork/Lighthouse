import { matchPath } from "react-router";
import { isUpperLevel, levelOfAddress } from "../../models/Units/unitAddress";
import { UsageDataRouteKey } from "../../models/UsageData/UsageData";
import { UsageDataEventName } from "../Api/UsageDataEventName";

/**
 * The one place a page address is turned into something that may be sent, and the address is only
 * ever read to make that choice - nothing derived from it is kept or passed on.
 *
 * The caller hands in the path the router is currently showing. Asking the browser for it here
 * instead would be the same one line every time somebody is in a hurry, and it is the line that
 * turns this into a general-purpose tracker.
 */

const teamViews = new Map<string, UsageDataRouteKey>([
	["features", UsageDataRouteKey.TeamDetail_Features],
	["forecasts", UsageDataRouteKey.TeamDetail_Forecasts],
	["metrics", UsageDataRouteKey.TeamDetail_Metrics],
	["settings", UsageDataRouteKey.TeamDetail_Settings],
	["access", UsageDataRouteKey.TeamDetail_Access],
	["refinement", UsageDataRouteKey.TeamDetail_Refinement],
	["reports", UsageDataRouteKey.TeamDetail_Reports],
]);

const portfolioViews = new Map<string, UsageDataRouteKey>([
	["features", UsageDataRouteKey.PortfolioDetail_Features],
	["metrics", UsageDataRouteKey.PortfolioDetail_Metrics],
	["deliveries", UsageDataRouteKey.PortfolioDetail_Deliveries],
	["settings", UsageDataRouteKey.PortfolioDetail_Settings],
	["access", UsageDataRouteKey.PortfolioDetail_Access],
	["reports", UsageDataRouteKey.PortfolioDetail_Reports],
]);

const teamPage = {
	views: teamViews,
	shownWhenNoTabIsNamed: UsageDataRouteKey.TeamDetail_Features,
	opensAs: UsageDataEventName.TeamTabOpened,
} as const;

const portfolioPage = {
	views: portfolioViews,
	shownWhenNoTabIsNamed: UsageDataRouteKey.PortfolioDetail_Features,
	opensAs: UsageDataEventName.PortfolioTabOpened,
} as const;

type DetailPage = typeof teamPage | typeof portfolioPage;

/** A leaf unit's page, an upper unit's page on any level, or nothing for an address that names no level. */
const pageOnLevel = (level: string | undefined): DetailPage | undefined => {
	const named = levelOfAddress(level);
	if (named === undefined) {
		return undefined;
	}
	return isUpperLevel(named) ? portfolioPage : teamPage;
};

/** Each page is named twice: by its level, and by the older address that still reaches it before the redirect lands. */
const detailPages: readonly {
	route: string;
	pageOf: (level: string | undefined) => DetailPage | undefined;
}[] = [
	{ route: "/levels/:level/units/:id/:tab?", pageOf: pageOnLevel },
	{ route: "/teams/:id/:tab?", pageOf: () => teamPage },
	{ route: "/portfolios/:id/:tab?", pageOf: () => portfolioPage },
];

/**
 * A page somebody opened: which of the two openings it is, and which page.
 *
 * The two travel together because they are one fact read off one entry. Worked out apart - the key
 * from the address, the name from the shape of the key - they can disagree, and the server refuses
 * a message where they do. This is why it never has to.
 */
export interface UsageDataPageOpening {
	name: UsageDataEventName;
	route: UsageDataRouteKey;
}

/**
 * Whether what sits where a Team or Portfolio is named could be one, rather than a word.
 *
 * Asked only of an address that names no tab, and only there. The page for creating a Team is at
 * /teams/new, which is that exact shape, so without this, creating one would be counted as opening
 * the first tab of a Team nobody has. An address that does name a tab needs no such question: the
 * only other pages shaped like one are /teams/edit/:id and its Portfolio twin, where the tab
 * position holds a number that is on no list of tabs.
 */
const couldBeOneOfTheirs = (id: string | undefined): boolean =>
	id !== undefined && /^\d+$/.test(id);

/**
 * Which page this path is, or nothing at all.
 *
 * Nothing is the answer for every page that has no name on the list, and it has to stay that way: a
 * page answered with some stand-in member would be counted as a page somebody never opened.
 *
 * An address that names a Team or Portfolio and no tab is the first tab of it. Most links into
 * these pages are that shape - the Details button on the overview, and every place a Team's name is
 * a link - so reading it as no page at all would leave the tab people arrive on uncounted while
 * counting every tab they moved to afterwards.
 */
export function usageDataPageOpeningFor(
	pathname: string,
): UsageDataPageOpening | undefined {
	for (const address of detailPages) {
		const match = matchPath(address.route, pathname);
		const page =
			match === null ? undefined : address.pageOf(match.params.level);

		if (match === null || page === undefined) {
			continue;
		}

		const view = match.params.tab;

		if (view !== undefined) {
			const route = page.views.get(view);

			return route === undefined ? undefined : { name: page.opensAs, route };
		}

		if (couldBeOneOfTheirs(match.params.id)) {
			return { name: page.opensAs, route: page.shownWhenNoTabIsNamed };
		}
	}

	return undefined;
}

/** Which page this path is, for a caller that needs the page and not the opening. */
export function usageDataRouteKeyFor(
	pathname: string,
): UsageDataRouteKey | undefined {
	return usageDataPageOpeningFor(pathname)?.route;
}
