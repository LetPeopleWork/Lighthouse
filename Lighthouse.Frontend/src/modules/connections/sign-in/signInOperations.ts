import { graphql } from "../../../generated";
import { ApiError } from "../../../services/Api/ApiError";
import { askGraphQl } from "../../../services/Api/askGraphQl";

const startSignInMutation = graphql(`
	mutation StartTrackerSignIn($connectionId: Int!) {
		startTrackerSignIn(connectionId: $connectionId) {
			authorizationUrl
			refusal {
				reason
			}
		}
	}
`);

const endSignInMutation = graphql(`
	mutation EndTrackerSignIn($connectionId: Int!) {
		endTrackerSignIn(connectionId: $connectionId) {
			refusal {
				reason
			}
		}
	}
`);

const FORBIDDEN = 403;

// The create form shows this sentence, so it stays the one the server has always refused with.
const notPremium = () =>
	new ApiError(FORBIDDEN, "Access Denied: Premium Features Required");

/** The address at the provider to open for this connection. */
export const startSignIn = async (connectionId: number): Promise<string> => {
	const { authorizationUrl } = (
		await askGraphQl(startSignInMutation, { connectionId })
	).startTrackerSignIn;
	if (authorizationUrl === null) {
		throw notPremium();
	}
	return authorizationUrl;
};

export const endSignIn = async (connectionId: number): Promise<void> => {
	const { refusal } = (await askGraphQl(endSignInMutation, { connectionId }))
		.endTrackerSignIn;
	if (refusal !== null) {
		throw notPremium();
	}
};
