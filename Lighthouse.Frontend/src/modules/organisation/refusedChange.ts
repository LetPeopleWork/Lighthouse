import type { SetUpRefusalReason } from "../../generated/graphql";
import { ApiError } from "../../services/Api/ApiError";

// The status the rest of the app knows each reason by. A new reason does not compile until it has one.
const STATUS_OF_REFUSAL: Record<SetUpRefusalReason, number> = {
	NOT_PREMIUM: 403,
	NOT_FOUND: 404,
	NOT_ACCEPTED: 400,
	LEVEL_HOLDS_UNITS: 409,
	CHANGED_MEANWHILE: 409,
};

/** Fails with the server's sentence when nothing was changed, so a refusal cannot be taken for a success. */
export const failWhenRefused = (
	refusal:
		| { readonly reason: SetUpRefusalReason; readonly message: string }
		| null
		| undefined,
): void => {
	if (refusal) {
		throw new ApiError(
			STATUS_OF_REFUSAL[refusal.reason],
			refusal.message,
			undefined,
			undefined,
			refusal.reason,
		);
	}
};
