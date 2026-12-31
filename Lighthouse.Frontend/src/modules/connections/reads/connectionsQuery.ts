import { graphql } from "../../../generated";

export const connectionsQuery = graphql(`
	query Connections {
		connections {
			id
			name
			tracker
			signIn {
				method
				needsReconnect
				needsConsent
			}
			usedBy {
				leafUnits
				upperUnits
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
