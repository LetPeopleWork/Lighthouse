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
				parentSourcesForNonLeafUnits {
					kind
					additionalFieldId
				}
				dependencyFieldForNonLeafUnits
				sizeEstimateFieldForNonLeafUnits
				featureOwnerFieldForNonLeafUnits
				estimationForLeafUnits {
					additionalFieldId
					unit
					useNonNumericEstimation
					estimationCategoryValues
				}
				estimationForNonLeafUnits {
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
