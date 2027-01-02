import { graphql } from "../../../generated";

export const connectionsQuery = graphql(`
	query Connections {
		connections {
			id
			name
			tracker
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
			signIn {
				method
				needsReconnect
				needsConsent
			}
			usedBy {
				levels {
					level
					unitCount
				}
			}
			additionalFields {
				id
				displayName
				reference
				isPredefined
			}
			writeBackMappings {
				id
				level
				valueSource
				additionalFieldId
				targetValueType
				dateFormat
			}
		}
	}
`);
