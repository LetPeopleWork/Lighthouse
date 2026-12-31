import { graphql } from "../../../generated";

export const connectionChoicesQuery = graphql(`
	query ConnectionChoices {
		connectionChoices {
			id
			name
			tracker
			additionalFields {
				id
				displayName
				reference
				isPredefined
			}
			highestPlace
			defaults {
				parentSourcesForLeafUnits {
					kind
					additionalFieldId
				}
				parentSourcesForUpperUnits {
					kind
					additionalFieldId
				}
				dependencyFieldForUpperUnits
				sizeEstimateFieldForUpperUnits
				featureOwnerFieldForUpperUnits
				estimationForLeafUnits {
					additionalFieldId
					unit
					useNonNumericEstimation
					estimationCategoryValues
				}
				estimationForUpperUnits {
					additionalFieldId
					unit
					useNonNumericEstimation
					estimationCategoryValues
				}
			}
			supportedDefaults
		}
	}
`);
