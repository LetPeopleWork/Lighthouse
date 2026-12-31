import { beforeEach, describe, expect, it, vi } from "vitest";
import {
	WriteBackAppliesTo,
	WriteBackTargetValueType,
	type WriteBackValueSource,
} from "../../../models/WorkTracking/WriteBackMappingDefinition";
import { askGraphQl } from "../../../services/Api/askGraphQl";
import {
	readWriteBackMappings,
	saveWriteBackMappings,
} from "./writeBackMappingsOperations";

vi.mock("../../../services/Api/askGraphQl");

describe("saving the write-back mappings of a level", () => {
	beforeEach(() => {
		vi.resetAllMocks();
	});

	it("sends nothing when a mapping holds a source this page does not know", async () => {
		await expect(
			saveWriteBackMappings(1, WriteBackAppliesTo.Portfolio, {
				concurrencyToken: "token-1",
				mappings: [
					{
						id: 5,
						// A member no released build has, standing in for one a later server added.
						valueSource: 99 as WriteBackValueSource,
						appliesTo: WriteBackAppliesTo.Portfolio,
						additionalFieldDefinitionId: 10,
						targetValueType: WriteBackTargetValueType.Date,
						dateFormat: null,
					},
				],
			}),
		).rejects.toThrow(
			"This page cannot save a write-back mapping it does not recognise. Reload the page to pick up the current version, then try again.",
		);

		expect(askGraphQl).not.toHaveBeenCalled();
	});
});

it("reads the mappings of the connection it is asked about", async () => {
	vi.mocked(askGraphQl).mockResolvedValue({
		connection: { id: 7, version: "v1", writeBackMappings: [] },
	});

	await readWriteBackMappings(7);

	expect(askGraphQl).toHaveBeenCalledWith(expect.anything(), { id: 7 });
});
