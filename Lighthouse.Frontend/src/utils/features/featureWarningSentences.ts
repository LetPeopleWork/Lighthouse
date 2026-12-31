import {
	type IFeatureDependency,
	isWorthWarningAbout,
} from "../../models/FeatureDependency";
import {
	type DependencyTerms,
	positionedBelowSentence,
	reasonSentence,
	waitedOnName,
} from "../dependencies/dependencySentences";

export type FeatureWarningInput = {
	isDoneWithRemainingWork: boolean;
	isUsingDefaultFeatureSize: boolean;
	hasNoChildWorkItemsYet?: boolean;
	dependencies?: IFeatureDependency[];
};

export type FeatureWarningTerms = DependencyTerms & {
	/** The items one level below the warned item. */
	childItemsTerm: string;
	/** Whether the item's level has a default size a unit can switch off. */
	hasDefaultSize: boolean;
};

/**
 * Everything there is to say about why a Feature needs attention. The row's tooltip reads the list
 * and an export asks only whether it is empty, so neither can decide a row is clean while the other
 * shows it a reason.
 */
export function featureWarningSentences(
	{
		isDoneWithRemainingWork,
		isUsingDefaultFeatureSize,
		hasNoChildWorkItemsYet = false,
		dependencies = [],
	}: FeatureWarningInput,
	{
		childItemsTerm,
		featureTerm,
		portfolioTerm,
		hasDefaultSize,
	}: FeatureWarningTerms,
): string[] {
	const doneWithRemainingWorkWarning = `This ${featureTerm} is marked as done but still has remaining ${childItemsTerm}. Please verify if all work has been completed.`;
	const defaultSizeWarning = `No child ${childItemsTerm} were found for this ${featureTerm}. The remaining ${childItemsTerm} displayed are based on the default ${featureTerm} size specified in the advanced project settings.`;
	const whyItCountsAsNothing = hasDefaultSize
		? ` because default ${featureTerm} sizing is off in this ${portfolioTerm}'s settings`
		: "";
	const noChildWorkItemsNote = `No child ${childItemsTerm} yet for this ${featureTerm}. It counts as 0${whyItCountsAsNothing}.`;

	return [
		...(isDoneWithRemainingWork ? [doneWithRemainingWorkWarning] : []),
		...(isUsingDefaultFeatureSize ? [defaultSizeWarning] : []),
		...(hasNoChildWorkItemsYet ? [noChildWorkItemsNote] : []),
		// Having a dependency is not a warning; only one with something wrong with it is.
		...dependencies
			.filter(isWorthWarningAbout)
			.map((dependency) =>
				sentenceFor(dependency, { featureTerm, portfolioTerm }),
			),
	];
}

// The words themselves live beside the dialog's, so a row and the list opened from it say the same
// thing about the same dependency.
const sentenceFor = (
	dependency: IFeatureDependency,
	terms: DependencyTerms,
): string => {
	const waitedOn = waitedOnName(dependency, terms);

	if (dependency.notHonouredReason) {
		return reasonSentence(dependency.notHonouredReason, waitedOn, terms);
	}

	return positionedBelowSentence(waitedOn, terms);
};
