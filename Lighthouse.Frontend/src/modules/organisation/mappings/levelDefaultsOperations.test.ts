import type { InternalAxiosRequestConfig } from "axios";
import { expect, it, vi } from "vitest";
import type { ILevelDefaults } from "../../../models/Mapping/ConnectionMapping";
import { saveLevelDefaults } from "./levelDefaultsOperations";

// Stands in for the server at the last step before the network, so what is checked is what is really sent.
const server = await vi.hoisted(async () => {
	const { default: realAxios } = await import("axios");
	const answer = vi.fn();
	realAxios.defaults.adapter = answer;
	return answer;
});

const nothingEstimated = {
	additionalFieldDefinitionId: null,
	unit: "points",
	useNonNumericEstimation: false,
	estimationCategoryValues: [],
};

it.each<[string, ILevelDefaults, object]>([
	[
		"an estimation without a field as none",
		{ estimation: nothingEstimated },
		{ estimation: null },
	],
	[
		"an estimation that only names its field as numeric and without categories",
		{ estimation: { additionalFieldDefinitionId: 7, unit: null } },
		{
			estimation: {
				additionalFieldId: 7,
				unit: null,
				useNonNumericEstimation: false,
				estimationCategoryValues: [],
			},
		},
	],
	[
		"a cleared list of parent sources as none",
		{ parentSources: null },
		{ parentSources: null },
	],
	[
		"a chosen field by its id",
		{ dependencyField: 13 },
		{ dependencyField: 13 },
	],
])(
	"sends %s, and no version while nothing is stored for the level",
	async (_, edited, sent) => {
		let edit: unknown;
		server.mockImplementation((config: InternalAxiosRequestConfig) => {
			edit = JSON.parse(config.data).variables.edit;
			return Promise.resolve({
				status: 200,
				statusText: "",
				headers: { "content-type": "application/json" },
				config,
				data: JSON.stringify({
					data: { saveLevelDefaults: { refusal: null } },
				}),
			});
		});

		await saveLevelDefaults(4, 2, edited, undefined, true);

		expect(edit).toEqual({ ...sent, startUpdates: true });
	},
);
