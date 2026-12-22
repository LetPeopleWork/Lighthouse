import type {
	IAuthenticationMethod,
	WorkItemRights,
} from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import {
	type IWorkTrackingSystemOption,
	SecretStates,
} from "../../../models/WorkTracking/WorkTrackingSystemOption";

const OAUTH_KEY_SUFFIX = ".oauth";

export const CONNECTION_COPY = {
	concurrencyConflict:
		"This connection was changed by someone else since you opened it. Reload to get the latest values, then re-apply your change.",
	oauthLocked: "Locked after the OAuth connect handshake. Reconnect to rotate.",
	unreadableSecret:
		"This secret cannot be read with the current encryption key. Enter it again to store it under the key this instance uses now.",
} as const;

/** Said only when the refusal arrived without a word of its own to say. */
export const unexplainedRefusalCopy = (
	workTrackingSystemTerm: string,
): string =>
	`Could not connect to the ${workTrackingSystemTerm} with the provided settings. Please review and try again.`;

export const isOAuthMethod = (method: IAuthenticationMethod | null): boolean =>
	Boolean(method?.key.endsWith(OAUTH_KEY_SUFFIX));

export const secretCannotBeRead = (
	option: IWorkTrackingSystemOption,
): boolean => option.secretState === SecretStates.Unreadable;

export const resolveAuthOptionHelperText = (
	option: IWorkTrackingSystemOption,
	lockOAuthField: boolean,
): string | undefined => {
	if (secretCannotBeRead(option)) {
		return CONNECTION_COPY.unreadableSecret;
	}

	if (lockOAuthField) {
		return CONNECTION_COPY.oauthLocked;
	}

	return undefined;
};

const WORK_ITEM_RIGHTS_WORDING: Record<WorkItemRights, string> = {
	Read: "Read work items",
	ReadAndWrite: "Read and write work items",
};

/** The one line that says what the connection's sign-in may do with work items. */
export const describeGrantedRights = (rights: WorkItemRights): string =>
	`Rights: ${WORK_ITEM_RIGHTS_WORDING[rights]}`;

/** The address this method signs in at; undefined for a tracker that has none. */
export const addressOf = (
	method: IAuthenticationMethod | null,
	options: IWorkTrackingSystemOption[],
): string | undefined => {
	const addressKey = method?.options.find((option) => option.isAddress)?.key;
	return options.find((option) => option.key === addressKey)?.value;
};

export interface LoadedSignIn {
	methodKey: string;
	address: string | undefined;
}

export interface ConnectionForm {
	name: string;
	method: IAuthenticationMethod | null;
	options: IWorkTrackingSystemOption[];
	/** What the form was first filled from; absent while a connection is being created. */
	loaded?: LoadedSignIn;
}

export interface ConnectionFormVerdict {
	canSave: boolean;
	/** What an address other than the loaded one asks of the person or does to the sign-in. */
	addressNote?: string;
}

export const judgeConnectionForm = ({
	name,
	method,
	options,
	loaded,
}: ConnectionForm): ConnectionFormVerdict => {
	const keepsStoredSecrets =
		loaded !== undefined && loaded.methodKey === method?.key;
	const optionsValid = options.every(
		(option) =>
			option.isOptional ||
			option.value !== "" ||
			(keepsStoredSecrets && option.isSecret),
	);

	return { canSave: optionsValid && name !== "" };
};
