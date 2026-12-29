import { beforeEach, describe, expect, it, vi } from "vitest";
import { ApiError } from "../../../services/Api/ApiError";
import * as forecasting from "..";

const server = vi.hoisted(() => ({
	ask: vi.fn<(document: unknown, variables: object) => Promise<unknown>>(),
}));

vi.mock("../../../services/Api/askGraphQl", () => ({ askGraphQl: server.ask }));

type Unit = { level: number; number: number };
const { askForForecasts } = forecasting as unknown as {
	askForForecasts?: (unit: Unit) => Promise<unknown>;
};

const askFor = (unit: Unit) => {
	expect(
		askForForecasts,
		"WHAT: the forecasting module offers no askForForecasts. WHY: the pages ask for a new forecast through the module. HOW: export askForForecasts from its index.",
	).toBeTypeOf("function");
	return askForForecasts?.(unit);
};

beforeEach(() => {
	server.ask.mockReset();
	server.ask.mockResolvedValue({ updateForecasts: { requested: 1 } });
});

describe("Asking for a new forecast", () => {
	it.each([
		["a leaf unit", { level: 1, number: 7 }],
		["an upper unit", { level: 2, number: 12 }],
	])(
		"sends one change that names %s by level and number",
		async (_of, unit) => {
			await askFor(unit);

			expect(
				server.ask.mock.calls.map(([document, variables]) => ({
					sent: String(document).replace(/\s+/g, ""),
					variables,
				})),
				"WHAT: the server was not asked once for a new forecast of this unit. WHY: one change serves every level. HOW: send the mutation updateForecasts with the unit.",
			).toEqual([
				{
					sent: expect.stringMatching(
						/^mutation\w*\(\$unit:UnitKey!\)\{updateForecasts\(unit:\$unit\)\{requested\}\}$/,
					),
					variables: { unit },
				},
			]);
		},
	);

	it("hands a failure on to the page that asked", async () => {
		const refusal = new ApiError(403, "You may not change this unit.");
		server.ask.mockRejectedValue(refusal);

		await expect(
			askFor({ level: 1, number: 7 }),
			"WHAT: a refused request looks like a success. WHY: the page shows a failure the way it did before. HOW: let the error reach the caller.",
		).rejects.toBe(refusal);
	});
});
