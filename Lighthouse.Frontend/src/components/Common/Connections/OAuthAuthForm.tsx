import { Alert, Box, Button, Stack, TextField } from "@mui/material";
import {
	type OAuthSignInCopy,
	useOAuthSignIn,
} from "../../../hooks/useOAuthSignIn";

interface OAuthAuthFormProps {
	connectionId: number;
	providerKey: string;
	baseUrl: string | null;
	onConnect?: () => void;
}

// No sentence for a failed start: the form has never shown one.
const CONNECT_SIGN_IN_COPY: OAuthSignInCopy = {
	popupBlocked:
		"Your browser blocked the OAuth popup. Allow popups for this site and click Connect/Reconnect again.",
	cancelled: "OAuth was cancelled. Click Connect to try again.",
};

const buildCallbackUrl = (baseUrl: string | null): string => {
	const root =
		baseUrl && baseUrl.length > 0 ? baseUrl : globalThis.location.origin;
	return `${root}/api/oauth/callback`;
};

const isAdoOauthOverHttp = (
	providerKey: string,
	baseUrl: string | null,
): boolean =>
	providerKey === "ado.oauth" && (baseUrl?.startsWith("http://") ?? false);

const OAuthAuthForm = ({
	connectionId,
	providerKey,
	baseUrl,
	onConnect,
}: OAuthAuthFormProps) => {
	const { signIn, isSigningIn, inlineMessage } = useOAuthSignIn(
		CONNECT_SIGN_IN_COPY,
		onConnect,
	);

	const callbackUrl = buildCallbackUrl(baseUrl);
	const hasBaseUrl = Boolean(baseUrl && baseUrl.length > 0);
	const showAdoHttpsWarning = isAdoOauthOverHttp(providerKey, baseUrl);

	return (
		<Stack spacing={2}>
			{!hasBaseUrl && (
				<Alert severity="warning">
					Your callback URL may be incorrect. Set Lighthouse:BaseUrl in your
					server configuration to guarantee OAuth registration works.
				</Alert>
			)}

			{showAdoHttpsWarning && (
				<Alert severity="warning">
					Azure DevOps requires HTTPS callback URLs in production. Configure
					Lighthouse:BaseUrl with https:// before registering the OAuth app.
				</Alert>
			)}

			<TextField
				label="Callback URL"
				value={callbackUrl}
				slotProps={{ input: { readOnly: true } }}
				fullWidth
			/>

			{inlineMessage !== null && (
				<Alert
					severity={inlineMessage.severity}
					data-testid="oauth-auth-form-inline-message"
				>
					{inlineMessage.text}
				</Alert>
			)}

			<Box>
				<Button
					variant="contained"
					onClick={() => signIn(connectionId)}
					disabled={isSigningIn}
				>
					Connect
				</Button>
			</Box>
		</Stack>
	);
};

export default OAuthAuthForm;
