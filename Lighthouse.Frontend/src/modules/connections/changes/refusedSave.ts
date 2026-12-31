import { ApiError } from "../../../services/Api/ApiError";

const STATUS_OF_REFUSAL = new Map([
	["CHANGED_MEANWHILE", 409],
	["NOT_PREMIUM", 403],
]);

/** A refused save fails as a refused request does, so it cannot be taken for a success. */
export const refusedSave = (
	refusal: { reason: string; message: string } | null,
): ApiError =>
	new ApiError(
		STATUS_OF_REFUSAL.get(refusal?.reason ?? "") ?? 400,
		refusal?.message ?? "",
		undefined,
		undefined,
		refusal?.reason,
	);
