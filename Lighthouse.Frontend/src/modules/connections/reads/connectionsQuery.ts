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
