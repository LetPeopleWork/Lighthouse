import { expect, it, vi } from "vitest";
import { askGraphQl } from "../../../services/Api/askGraphQl";
import { setOptionalFeature } from "./optionalFeatureOperations";

vi.mock("../../../services/Api/askGraphQl", () => ({ askGraphQl: vi.fn() }));

it("fails a switch the server refused, with the server's sentence", async () => {
	vi.mocked(askGraphQl).mockResolvedValue({
		setOptionalFeature: {
			refusal: { reason: "NOT_PREMIUM", message: "Premium only." },
		},
	});

	await expect(setOptionalFeature("FeatureOrdering", true)).rejects.toThrow(
		"Premium only.",
	);
});
