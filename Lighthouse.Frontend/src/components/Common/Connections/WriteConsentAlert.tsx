import {
	type OAuthSignInCopy,
	useOAuthSignIn,
} from "../../../hooks/useOAuthSignIn";
import { nameOfTracker } from "../../../models/WorkTracking/nameOfTracker";
import type {
	IWorkTrackingSystemConnection,
	WorkTrackingSystemType,
} from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import SignInAlert from "./SignInAlert";

interface WriteConsentAlertProps {
	readonly connection: Pick<
		IWorkTrackingSystemConnection,
		| "id"
		| "workTrackingSystem"
		| "authenticationMethodKey"
		| "needsWriteConsent"
	>;
	readonly onSignedIn?: () => void;
}

const writeConsentCopy = (tracker: WorkTrackingSystemType) =>
	`Write-back needs more rights. Lighthouse can only read from ${nameOfTracker(tracker)} with this sign-in. Sign in again to allow Lighthouse to write the mapped fields.`;

const SIGN_IN_AGAIN_COPY: OAuthSignInCopy = {
	popupBlocked:
		"Your browser blocked the OAuth popup. Allow popups for this site and click Sign in again.",
	cancelled: "OAuth was cancelled. Click Sign in again to try again.",
	startFailed: "Failed to start the sign-in. Please try again.",
};

/**
 * Asks for write consent when write-back is set up on a sign-in that may only read. Unlike Reconnect it
 * keeps the current sign-in, so reads go on working if the admin cancels.
 */
const WriteConsentAlert = ({
	connection,
	onSignedIn,
}: WriteConsentAlertProps) => {
	const { signIn, isSigningIn, inlineMessage } = useOAuthSignIn(
		SIGN_IN_AGAIN_COPY,
		onSignedIn,
	);

	if (connection.needsWriteConsent !== true || connection.id === null) {
		return null;
	}

	const target = {
		providerKey: connection.authenticationMethodKey,
		connectionId: connection.id,
	};

	return (
		<SignInAlert
			message={writeConsentCopy(connection.workTrackingSystem)}
			actionLabel="Sign in again"
			onAction={() => signIn(target)}
			isSigningIn={isSigningIn}
			inlineMessage={inlineMessage}
			inlineMessageTestId="write-consent-alert-inline-message"
		/>
	);
};

export default WriteConsentAlert;
