import { ApiError } from "../../services/Api/ApiError";

const FORBIDDEN = 403;

/** Fails with the server's sentence when nothing was changed, so a refusal cannot be taken for a success. */
export const failWhenRefused = (
	refusal:
		| { readonly reason: string; readonly message: string }
		| null
		| undefined,
): void => {
	if (refusal) {
		throw new ApiError(
			FORBIDDEN,
			refusal.message,
			undefined,
			undefined,
			refusal.reason,
		);
	}
};
