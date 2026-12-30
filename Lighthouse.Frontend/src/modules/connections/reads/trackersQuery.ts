import { graphql } from "../../../generated";

export const trackersQuery = graphql(`
	query Trackers {
		trackers {
			tracker
			name
			highestPlace
			signInMethods {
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
			options {
				key
				value
				isSecret
				isOptional
			}
		}
	}
`);
