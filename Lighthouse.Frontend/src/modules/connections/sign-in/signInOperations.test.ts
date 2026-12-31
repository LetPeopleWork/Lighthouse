import { expect, it, vi } from "vitest";
import { askGraphQl } from "../../../services/Api/askGraphQl";
import { startSignIn } from "./signInOperations";

vi.mock("../../../services/Api/askGraphQl");

it("says in the words the create form has always shown that a sign-in needs Premium", async () => {
	vi.mocked(askGraphQl).mockResolvedValue({
		startTrackerSignIn: {
			authorizationUrl: null,
			refusal: { reason: "NOT_PREMIUM" },
		},
	});

	await expect(startSignIn(7)).rejects.toThrow(
		/^Access Denied: Premium Features Required$/,
	);
});
