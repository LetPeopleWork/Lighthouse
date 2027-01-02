import type { InternalAxiosRequestConfig } from "axios";
import { expect, it, vi } from "vitest";
import { readMapping } from "./connectionMappingOperations";

// Stands in for the server at the last step before the network, so what is checked is what is really asked.
const server = await vi.hoisted(async () => {
	const { default: realAxios } = await import("axios");
	const answer = vi.fn();
	realAxios.defaults.adapter = answer;
	return answer;
});

const levelThatWritesBack = (level: number) => ({
	level,
	unitCount: 1,
	writesBack: true,
	types: [],
	defaultsVersion: null,
	offeredDefaults: [],
	defaults: null,
});

it("reads the connection asked for, with the write-back of the leaf level apart from that of every level above, and no defaults where none are answered", async () => {
	let asked: unknown;
	server.mockImplementation((config: InternalAxiosRequestConfig) => {
		asked = JSON.parse(config.data).variables;
		return Promise.resolve({
			status: 200,
			statusText: "",
			headers: { "content-type": "application/json" },
			config,
			data: JSON.stringify({
				data: {
					connectionMapping: {
						connectionId: 4,
						usesItemTypes: true,
						version: "v1",
						levels: [1, 2, 3].map(levelThatWritesBack),
					},
				},
			}),
		});
	});

	const { levels } = await readMapping(4);

	expect(asked).toEqual({ connectionId: 4 });
	expect(levels.map(({ writeBackScope }) => writeBackScope)).toEqual([
		"Team",
		"Portfolio",
		"Portfolio",
	]);
	expect(levels[0].defaults).toBeUndefined();
});
