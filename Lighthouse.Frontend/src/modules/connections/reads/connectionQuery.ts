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
				methods {
					key
					displayName
					isPremium
					options {
						key
						displayName
						isSecret
						isOptional
						isAddress
					}
				}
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
