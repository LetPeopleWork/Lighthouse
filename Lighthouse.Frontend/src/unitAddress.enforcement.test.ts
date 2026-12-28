import {
	mkdirSync,
	mkdtempSync,
	readdirSync,
	readFileSync,
	rmSync,
	writeFileSync,
} from "node:fs";
import { tmpdir } from "node:os";
import { dirname, join, relative, resolve } from "node:path";
import { fileURLToPath } from "node:url";
import { afterEach, describe, expect, it } from "vitest";

const frontendRoot = resolve(dirname(fileURLToPath(import.meta.url)), "..");

/** The one file that builds the address of a unit page. */
const ADDRESS_OWNER = "src/models/Units/unitAddress.ts";

/**
 * Where else an old address shape may be named, and only on the lines that need it: the router names
 * the old paths it redirects, and the usage-data files name the route patterns they count under.
 */
const ALLOWED_OLD_ADDRESS_LINES: Record<string, (line: string) => boolean> = {
	[ADDRESS_OWNER]: () => true,
	"src/App.tsx": (line) =>
		/\bpath=/.test(line) && !/navigate\(|<Navigate\b/i.test(line),
	"src/services/UsageData/usageDataRouteKeys.ts": (line) =>
		/\broute:/.test(line),
	"src/services/UsageData/usageDataFeaturesHeld.ts": (line) =>
		/\broute:/.test(line),
};

/** A string or template literal that starts with a unit page address of the old kind. */
const OLD_UNIT_PAGE_ADDRESS = /["'`]\/(teams|portfolios)(?=[/"'`?$]|\$\{)/;

const slashed = (path: string): string => path.replaceAll("\\", "/");

const isProductionSource = (path: string): boolean => {
	const name = path.split("/").pop() ?? "";

	return (
		/\.tsx?$/.test(name) &&
		!/\.test\.tsx?$/.test(name) &&
		!name.endsWith(".d.ts") &&
		!/TestKit|Fixture/.test(name) &&
		!path.startsWith("src/tests/")
	);
};

const productionFiles = (root: string): { path: string; text: string }[] => {
	const found: { path: string; text: string }[] = [];
	const walk = (folder: string): void => {
		for (const entry of readdirSync(folder, { withFileTypes: true })) {
			const full = join(folder, entry.name);
			if (entry.isDirectory()) {
				walk(full);
				continue;
			}
			const path = slashed(relative(root, full));
			if (entry.isFile() && isProductionSource(path)) {
				found.push({ path, text: readFileSync(full, "utf8") });
			}
		}
	};

	walk(join(root, "src"));
	return found;
};

/** Calls to the server keep the old routes and are not page addresses. */
const isServerCall = (path: string, line: string): boolean =>
	path.startsWith("src/services/Api/") || /\bapiService\b/.test(line);

const isCommentLine = (line: string): boolean => /^\s*(\/\/|\/?\*)/.test(line);

/** Every line outside the allowed ones that builds a unit page address of the old kind, with its lines. */
const offendersIn = (root: string): string[] =>
	productionFiles(root)
		.flatMap((file) =>
			file.text
				.split("\n")
				.map((line, index) => ({ line, number: index + 1 }))
				.filter(
					({ line }) =>
						!isCommentLine(line) &&
						!isServerCall(file.path, line) &&
						OLD_UNIT_PAGE_ADDRESS.test(line) &&
						!ALLOWED_OLD_ADDRESS_LINES[file.path]?.(line),
				)
				.map(({ line, number }) => `${file.path}:${number}: ${line.trim()}`),
		)
		.sort((a, b) => a.localeCompare(b));

const scratchRoots: string[] = [];

const sourceTreeWith = (files: Record<string, string>): string => {
	const root = mkdtempSync(join(tmpdir(), "unit-address-"));
	scratchRoots.push(root);
	for (const [path, text] of Object.entries(files)) {
		mkdirSync(dirname(join(root, path)), { recursive: true });
		writeFileSync(join(root, path), text);
	}
	return root;
};

afterEach(() => {
	for (const root of scratchRoots.splice(0)) {
		rmSync(root, { recursive: true, force: true });
	}
});

describe("The address of a unit page", () => {
	it("is built by one owner, and no other source builds an old team or portfolio page link", () => {
		expect(
			productionFiles(frontendRoot).length,
			"WHAT: the scan read no source files. WHY: a scan of nothing finds nothing. HOW: point it at the frontend src folder.",
		).toBeGreaterThan(100);
		const offenders = offendersIn(frontendRoot);

		expect(
			offenders,
			`WHAT: these sources build a /teams/... or /portfolios/... page address by hand:\n${offenders.join("\n")}\nWHY: every unit page lives at /levels/{level}/units/{unit}/..., and two builders drift apart.\nHOW: build the address with ${ADDRESS_OWNER}; only the router redirects and the usage-data keys name the old shapes.`,
		).toEqual([]);
	});

	it("catches a hand-built old address in a component, and lets the owner and the redirect routes name it", () => {
		const root = sourceTreeWith({
			"src/components/Link.tsx":
				"export const to = (id: number) => '/teams/' + id;\n",
			"src/pages/Go.tsx":
				'export const go = () => navigate("/portfolios/new");\n',
			[ADDRESS_OWNER]: "export const old = '/teams/1';\n",
			"src/App.tsx":
				'<Route path="/portfolios" />;\nexport const go = () => navigate("/teams/1");\n<Route path="/teams" element={<Navigate to="/teams/1" />} />;\n',
			"src/services/UsageData/usageDataRouteKeys.ts":
				'const page = { route: "/teams/:id/:tab?" };\n',
			"src/components/Note.tsx":
				"// see /teams/7 for the old shape\nexport const x = 1;\n",
			"src/services/Api/TeamService.ts":
				"const r = this.apiService.get<ITeam>('/teams/' + id);\n",
			"src/components/Fetch.tsx":
				"const r = await apiService.get('/portfolios/' + id);\n",
			"src/components/Api.tsx": 'export const url = "/api/latest/teams";\n',
			"src/components/Link.test.tsx": "export const t = '/teams/1';\n",
		});

		expect(offendersIn(root)).toEqual([
			'src/App.tsx:2: export const go = () => navigate("/teams/1");',
			'src/App.tsx:3: <Route path="/teams" element={<Navigate to="/teams/1" />} />;',
			"src/components/Link.tsx:1: export const to = (id: number) => '/teams/' + id;",
			'src/pages/Go.tsx:1: export const go = () => navigate("/portfolios/new");',
		]);
	});
});

/** A string that addresses one of the server's metrics, rather than the page that shows them. */
const REST_METRIC_ADDRESS =
	/(["'`](\/[^"'`]*)?|\$\{[^}]*\})\/metrics\/[a-zA-Z$]/;

const restMetricAsksIn = (root: string): string[] =>
	productionFiles(root).flatMap((file) =>
		file.text
			.split("\n")
			.map((line, index) => ({ line, number: index + 1 }))
			.filter(
				({ line }) => !isCommentLine(line) && REST_METRIC_ADDRESS.test(line),
			)
			.map(({ line, number }) => `${file.path}:${number}: ${line.trim()}`),
	);

describe("A flow metric", () => {
	it("is asked over GraphQL only, so no source builds a REST address of the metrics", () => {
		expect(
			productionFiles(frontendRoot).length,
			"WHAT: the scan read no source files. WHY: a scan of nothing finds nothing. HOW: point it at the frontend src folder.",
		).toBeGreaterThan(100);
		const asks = restMetricAsksIn(frontendRoot);

		expect(
			asks,
			`WHAT: these sources build a REST address of the metrics:\n${asks.join("\n")}\nWHY: the web app reads every flow metric over GraphQL, and the REST addresses are deprecated.\nHOW: add or reuse a read under src/modules/flow-metrics/reads.`,
		).toEqual([]);
	});
});
