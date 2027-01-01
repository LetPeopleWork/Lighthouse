import { graphql } from "../../../generated";
import type { IOptionalFeature } from "../../../models/OptionalFeatures/OptionalFeature";
import { askGraphQl } from "../../../services/Api/askGraphQl";
import { failWhenRefused } from "../refusedChange";

const optionalFeaturesQuery = graphql(`
	query OptionalFeatures {
		optionalFeatures {
			key
			name
			description
			enabled
			isPremium
			isPreview
		}
	}
`);

const setOptionalFeatureMutation = graphql(`
	mutation SetOptionalFeature($key: String!, $enabled: Boolean!) {
		setOptionalFeature(key: $key, enabled: $enabled) {
			refusal {
				reason
				message
			}
		}
	}
`);

export const readOptionalFeatures = async (): Promise<IOptionalFeature[]> => [
	...(await askGraphQl(optionalFeaturesQuery, {})).optionalFeatures,
];

export const setOptionalFeature = async (
	key: string,
	enabled: boolean,
): Promise<void> => {
	const { setOptionalFeature: answer } = await askGraphQl(
		setOptionalFeatureMutation,
		{ key, enabled },
	);
	failWhenRefused(answer.refusal);
};
