import { expect, it } from "vitest";
import { itemWarningTermsOf, termsWithoutALevel } from "./useItemWarningTerms";

const words = {
	getTerm: (key: string) => `term:${key}`,
	itemWordsOf: (level: number) => ({
		itemSingular: `item of ${level}`,
		itemPlural: `items of ${level}`,
		childItemPlural: `items below ${level}`,
		hasDefaultSize: level === 2,
		sizedBy: null,
	}),
	unitWordsOf: (level: number) => ({
		unitSingular: `unit of ${level}`,
		unitPlural: `units of ${level}`,
	}),
};

it.each([
	{ level: 2, hasDefaultSize: true },
	{ level: 7, hasDefaultSize: false },
])(
	"an item of level $level is warned about in the words of that level",
	({ level, hasDefaultSize }) => {
		expect(itemWarningTermsOf(level, words)).toEqual({
			featureTerm: `item of ${level}`,
			childItemsTerm: `items below ${level}`,
			portfolioTerm: `unit of ${level}`,
			hasDefaultSize,
		});
	},
);

it("an item without a level is warned about in the organisation's terms", () => {
	expect(itemWarningTermsOf(undefined, words)).toEqual(
		termsWithoutALevel(words.getTerm),
	);
});

it("a list of no upper unit speaks the organisation's terms, and of the default size its items can have", () => {
	expect(termsWithoutALevel((key) => `term:${key}`)).toEqual({
		featureTerm: "term:feature",
		childItemsTerm: "term:workItems",
		portfolioTerm: "term:portfolio",
		hasDefaultSize: true,
	});
});
