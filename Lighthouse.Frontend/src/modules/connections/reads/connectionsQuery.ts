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
		}
	}
`);
