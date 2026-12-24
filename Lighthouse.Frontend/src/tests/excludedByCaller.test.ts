import { afterEach, describe, expect, it, vi } from "vitest";

const COMPONENT_TESTS = "**/*.test.tsx";
// Kept in a constant, because the config belongs to another TypeScript project than the tests.
const CONFIG_FILE = "../../vitest.config.ts";
const realArguments = process.argv;

const whatEachProjectLeavesOut = async (...switches: string[]) => {
	process.argv = ["node", "vitest", "run", ...switches];
	vi.resetModules();
	const { default: config } = await import(/* @vite-ignore */ CONFIG_FILE);
	const projects: { test: { exclude: string[] } }[] = config.test.projects;
	return projects.map((project) => project.test.exclude);
};

describe("Leaving files out of a test run", () => {
	afterEach(() => {
		process.argv = realArguments;
	});

	it.each([
		[["--exclude", COMPONENT_TESTS]],
		[[`--exclude=${COMPONENT_TESTS}`]],
	])("holds for every project of the config with %j", async (switches) => {
		const leftOut = await whatEachProjectLeavesOut(...switches);

		expect(leftOut).toHaveLength(2);
		for (const patterns of leftOut) {
			expect(patterns).toContain(COMPONENT_TESTS);
		}
	});

	it("leaves no component test out unless the command says so", async () => {
		const leftOut = await whatEachProjectLeavesOut();

		expect(leftOut.flat()).not.toContain(COMPONENT_TESTS);
	});
});
