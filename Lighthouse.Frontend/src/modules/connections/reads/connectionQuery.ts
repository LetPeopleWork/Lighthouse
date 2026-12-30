import { graphql } from "../../../generated";

export const connectionQuery = graphql(`
	query Connection($id: Int!) {
		connection(id: $id) {
			id
			name
			tracker
			version
			signIn {
				method
				grantedRights
				needsReconnect
				needsConsent
			}
			options {
				key
				value
				isOptional
				secretState
			}
		}
	}
`);
