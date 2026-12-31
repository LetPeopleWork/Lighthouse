import type {
	IAuthenticationMethod,
	IWorkTrackingSystemConnection,
	WorkItemRights,
	WorkTrackingSystemType,
} from "../../../models/WorkTracking/WorkTrackingSystemConnection";
import {
	type IWorkTrackingSystemOption,
	SecretStates,
} from "../../../models/WorkTracking/WorkTrackingSystemOption";

const OAUTH_KEY_SUFFIX = ".oauth";

export const CONNECTION_COPY = {
	formNotLoaded: "The connection form couldn't be loaded.",
	concurrencyConflict:
		"This connection was changed by someone else since you opened it. Reload to get the latest values, then re-apply your change.",
	oauthLocked: "Locked after the OAuth connect handshake. Reconnect to rotate.",
	unreadableSecret:
		"This secret cannot be read with the current encryption key. Enter it again to store it under the key this instance uses now.",
	signsOut: "Saving signs this connection out. Sign in again after saving.",
} as const;

const secretAskedAgainCopy = (fieldName: string): string =>
	`The address changed. Enter the ${fieldName} again.`;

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
	addressNote?: string,
): string | undefined => {
	if (addressNote !== undefined) {
		return addressNote;
	}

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

/** What the page calls a field of the sign-in, at the field and in every text about it. */
export const nameOfField = (
	method: IAuthenticationMethod | null,
	key: string,
): string =>
	method?.options.find((option) => option.key === key)?.displayName ?? key;

export const isAddressField = (
	method: IAuthenticationMethod | null,
	key: string,
): boolean =>
	method?.options.some((option) => option.isAddress && option.key === key) ??
	false;

/** What the form calls the choice of how to sign in, and the section with the fields of that choice. */
export interface SignInWords {
	choice: string;
	fields: string;
}

const USUAL_SIGN_IN_WORDS: SignInWords = {
	choice: "Authentication Method",
	fields: "Authentication",
};

/** A repository that is open to everyone needs no sign-in, so the choice is about access there. */
export const signInWordsOf = (
	tracker: WorkTrackingSystemType | undefined,
): SignInWords =>
	tracker === "KanbanAsCode"
		? { choice: "Access", fields: "Access" }
		: USUAL_SIGN_IN_WORDS;

/** What an empty field stands for, where that is not plain from its name. */
export const placeholderOf = (optionKey: string): string =>
	optionKey === "Branch" ? "default branch" : "";

export type ConnectionStage = "choose" | "configuration" | "itemTypes" | "name";

/** These trackers read no item types the admin could choose, so the step is not shown for them. */
const TRACKERS_WITHOUT_ITEM_TYPES: ReadonlySet<string> = new Set([
	"Linear",
	"Csv",
	"KanbanAsCode",
]);

export const hasItemTypesStage = (tracker: string | undefined): boolean =>
	tracker !== undefined && !TRACKERS_WITHOUT_ITEM_TYPES.has(tracker);

/** A field added to any other tracker would never be filled, so the page offers none there. */
const TRACKERS_WITH_ADDITIONAL_FIELDS: ReadonlySet<WorkTrackingSystemType> =
	new Set(["AzureDevOps", "Jira"]);

export const hasAdditionalFields = (
	tracker: WorkTrackingSystemType | null,
): boolean => tracker !== null && TRACKERS_WITH_ADDITIONAL_FIELDS.has(tracker);

/** The steps of creating a connection, which depend on the tracker once one is picked. */
export const stagesFor = (tracker: string | undefined): ConnectionStage[] =>
	hasItemTypesStage(tracker)
		? ["choose", "configuration", "itemTypes", "name"]
		: ["choose", "configuration", "name"];

/** Where the tracker sends the person back to; the page's own origin when the server names no address. */
export const oauthCallbackUrl = (
	baseUrl: string | null,
	origin: string,
): string => `${baseUrl || origin}/api/oauth/callback`;

/** What the form shows of a connection: the way to sign in with its fields, and the fields that belong to none. */
export interface ConnectionFields {
	method: IAuthenticationMethod | null;
	authOptions: IWorkTrackingSystemOption[];
	otherOptions: IWorkTrackingSystemOption[];
}

type ConnectionWithMethods = Pick<
	IWorkTrackingSystemConnection,
	"options" | "availableAuthenticationMethods"
>;

export const emptyOptionsOf = (
	method: IAuthenticationMethod | null,
): IWorkTrackingSystemOption[] =>
	(method?.options ?? []).map(({ key, isSecret, isOptional }) => ({
		key,
		value: "",
		isSecret,
		isOptional,
	}));

const optionsOfNoMethod = ({
	options,
	availableAuthenticationMethods = [],
}: ConnectionWithMethods): IWorkTrackingSystemOption[] => {
	const keysOfAnyMethod = new Set(
		availableAuthenticationMethods.flatMap((method) =>
			method.options.map((option) => option.key),
		),
	);
	return options.filter((option) => !keysOfAnyMethod.has(option.key));
};

/** The form of a connection being created: the tracker's first way to sign in, with nothing entered yet. */
export const fieldsOfNewConnection = (
	system: ConnectionWithMethods,
): ConnectionFields => {
	const method = system.availableAuthenticationMethods?.[0] ?? null;
	return {
		method,
		authOptions: emptyOptionsOf(method),
		otherOptions: optionsOfNoMethod(system).map(
			({ key, value, isSecret, isOptional }) => ({
				key,
				value,
				isSecret,
				isOptional,
			}),
		),
	};
};

const withoutItsSecret = ({
	key,
	value,
	isSecret,
	isOptional,
	secretState,
}: IWorkTrackingSystemOption): IWorkTrackingSystemOption => ({
	key,
	value: isSecret ? "" : value,
	isSecret,
	isOptional,
	secretState,
});

/** The form of a stored connection. A field left over from another way to sign in is not shown. */
export const fieldsOfStoredConnection = (
	connection: ConnectionWithMethods & { authenticationMethodKey: string },
): ConnectionFields => {
	const methods = connection.availableAuthenticationMethods ?? [];
	const method =
		methods.find(({ key }) => key === connection.authenticationMethodKey) ??
		methods[0] ??
		null;
	return {
		method,
		authOptions: connection.options
			.filter(({ key }) => method?.options.some((option) => option.key === key))
			.map(withoutItsSecret),
		otherOptions: optionsOfNoMethod(connection).map(withoutItsSecret),
	};
};

export const withValue = (
	options: IWorkTrackingSystemOption[],
	key: string,
	value: string,
): IWorkTrackingSystemOption[] =>
	options.map((option) => (option.key === key ? { ...option, value } : option));

/** Whether nothing the tracker requires is still empty. */
export const isFilledIn = (options: IWorkTrackingSystemOption[]): boolean =>
	options.every((option) => option.isOptional || option.value !== "");

const addressFieldOf = (
	method: IAuthenticationMethod | null,
	options: IWorkTrackingSystemOption[],
): IWorkTrackingSystemOption | undefined =>
	options.find((option) => isAddressField(method, option.key));

/** The address this method signs in at; undefined for a tracker that has none. */
export const addressOf = (
	method: IAuthenticationMethod | null,
	options: IWorkTrackingSystemOption[],
): string | undefined => addressFieldOf(method, options)?.value;

export interface LoadedSignIn {
	methodKey: string;
	address: string | undefined;
	/** The version the form was filled from, so that a change by someone else since then is a conflict. */
	concurrencyToken?: string;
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

type SignInForm = Omit<ConnectionForm, "name">;

const addressDiffers = ({ method, options, loaded }: SignInForm): boolean =>
	loaded !== undefined && addressOf(method, options) !== loaded.address;

/** Such a save drops the stored sign-in, so nothing is left to check the connection with first. */
export const savingSignsOut = (form: SignInForm): boolean =>
	isOAuthMethod(form.method) && addressDiffers(form);

const ADDRESS_CHANGED_CODES: ReadonlySet<string | undefined> = new Set([
	"secret_required",
	"sign_in_required",
]);

/** The server saw another address than the one it stores, and it was not this form that changed it. */
export const addressChangedElsewhere = (
	form: SignInForm,
	refusalCode: string | undefined,
): boolean => !addressDiffers(form) && ADDRESS_CHANGED_CODES.has(refusalCode);

/** Whether a secret left empty keeps the stored one, which was entered for the loaded method and address. */
export const keepsStoredSecrets = (form: SignInForm): boolean =>
	form.loaded !== undefined &&
	form.loaded.methodKey === form.method?.key &&
	(isOAuthMethod(form.method) || !addressDiffers(form));

/** The field a note about another address stands at: the secret to type, or the address when OAuth asks for none. */
export const fieldOfAddressNote = (
	method: IAuthenticationMethod | null,
	options: IWorkTrackingSystemOption[],
): IWorkTrackingSystemOption | undefined =>
	isOAuthMethod(method)
		? addressFieldOf(method, options)
		: options.find((option) => option.isSecret && option.value === "");

const addressNoteOf = (form: SignInForm): string | undefined => {
	const { method, options } = form;
	// Picking another method empties the address, and an empty address is not another one yet.
	if (!addressDiffers(form) || addressOf(method, options) === "") {
		return undefined;
	}

	if (isOAuthMethod(method)) {
		return CONNECTION_COPY.signsOut;
	}

	const secret = fieldOfAddressNote(method, options);
	return secret && secretAskedAgainCopy(nameOfField(method, secret.key));
};

export const judgeConnectionForm = ({
	name,
	...signIn
}: ConnectionForm): ConnectionFormVerdict => {
	const storedSecretsStay = keepsStoredSecrets(signIn);
	const optionsValid = isFilledIn(
		signIn.options.filter((option) => !(storedSecretsStay && option.isSecret)),
	);

	return {
		canSave: optionsValid && name !== "",
		addressNote: addressNoteOf(signIn),
	};
};
