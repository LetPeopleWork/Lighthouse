import { spawnSync } from "node:child_process";
import {
	mkdirSync,
	mkdtempSync,
	readFileSync,
	rmSync,
	writeFileSync,
} from "node:fs";
import { createRequire } from "node:module";
import { tmpdir } from "node:os";
import { dirname, join, posix, resolve } from "node:path";
import { fileURLToPath } from "node:url";
import { afterEach, beforeAll, describe, expect, it } from "vitest";

const frontendRoot = resolve(dirname(fileURLToPath(import.meta.url)), "..");
const nodeRequire = createRequire(import.meta.url);

/**
 * Every import that crosses a layer in a direction the layers do not allow, as it stands today.
 *
 * The list only ever shrinks. A new leak is not added here to make the build pass — it is fixed.
 * A leak that has been fixed is deleted from here in the same change, so the list can never
 * promise a leak the code no longer has.
 */
const ALLOWED_LEAKS = [
	"src/components/Common/DataOverviewTable/ReportsChips.tsx → src/modules/reports/index.ts",
	"src/components/Common/DateRangeSelector/DateRangePresets.tsx → src/pages/Common/MetricsView/dateWindow.ts",
	"src/components/Common/DateRangeSelector/DateRangeSelector.tsx → src/pages/Common/MetricsView/dateWindow.ts",
	"src/components/Common/FeatureListDataGrid/FeatureListDataGrid.tsx → src/pages/Common/MetricsView/WidgetShell.tsx",
	"src/components/Common/ProjectSettings/ModifyUpperUnitSettings.tsx → src/pages/Common/AdvancedInputs/AdvancedInputs.tsx",
	"src/components/Common/Team/ModifyTeamSettings.tsx → src/pages/Common/AdvancedInputs/AdvancedInputs.tsx",
	"src/components/Common/Team/ModifyTeamSettings.tsx → src/pages/Teams/Edit/ForecastSettingsComponent.tsx",
	"src/components/Common/Team/RefinementBandSettings.tsx → src/pages/Teams/Detail/Refinement/InfoTooltip.tsx",
	"src/components/Common/Team/RefinementBandSettings.tsx → src/pages/Teams/Detail/Refinement/needWording.ts",
	"src/hooks/useCreateWizard.ts → src/components/DataRetrievalWizards/index.ts",
	"src/hooks/useRuleRowDraft.ts → src/components/Common/DeliveryRuleBuilder/types.ts",
	"src/hooks/useUsageDataConsent.tsx → src/components/UsageData/UsageDataIndicator.tsx",
	"src/models/Metrics/InfoWidgetData.ts → src/pages/Common/MetricsView/trendTypes.ts",
	"src/services/UsageData/usageDataEvents.ts → src/hooks/useUsageDataConsent.tsx",
	"src/services/UsageData/usageDataReporter.ts → src/hooks/useUsageDataConsent.tsx",
	"src/utils/deliveries/deliveryArchivedRefusal.ts → src/services/Api/ApiError.ts",
];

/**
 * Every import from a test, or from a kit in `src/tests`, that reaches past a module's public
 * entries, as it stands today. It shrinks the same way as the list above.
 */
const ALLOWED_DEEP_TEST_IMPORTS = [
	"src/modules/flow-metrics/LeafUnitMetricsOutsideTheTab.test.tsx → src/modules/forecasting/backtest/BacktestForecaster.tsx",
	"src/modules/flow-metrics/LeafUnitMetricsOutsideTheTab.test.tsx → src/modules/forecasting/backtest/BacktestResultDisplay.tsx",
	"src/modules/flow-metrics/LeafUnitMetricsOutsideTheTab.test.tsx → src/modules/forecasting/manual/ManualForecaster.tsx",
	"src/modules/flow-metrics/LeafUnitMetricsOutsideTheTab.test.tsx → src/modules/forecasting/new-items/NewItemForecaster.tsx",
	"src/modules/flow-metrics/LeafUnitMetricsOutsideTheTab.test.tsx → src/modules/forecasting/reality-check/ForecastRealityCheck.tsx",
	"src/modules/flow-metrics/charts/forecast/useForecastReads.test.ts → src/modules/forecasting/backtest/BacktestResult.ts",
	"src/modules/reports/unit/print/PrintedMetricsReport.lost.test.tsx → src/modules/flow-metrics/charts/useChartUnit.ts",
	"src/pages/Common/MetricsView/BaseMetricsView.test.tsx → src/modules/flow-metrics/charts/predictability/PredictabilityBody.tsx",
	"src/pages/Portfolios/Detail/PortfolioDetail.reportsTab.test.tsx → src/modules/reports/unit/ReportView.tsx",
	"src/pages/Portfolios/Detail/PortfolioDetail.reportsTab.test.tsx → src/modules/reports/unit/ReportsTab.tsx",
	"src/pages/Teams/Detail/TeamDetail.reportsTab.test.tsx → src/modules/reports/unit/ReportView.tsx",
	"src/pages/Teams/Detail/TeamDetail.reportsTab.test.tsx → src/modules/reports/unit/ReportsTab.tsx",
	"src/pages/Units/Detail/UnitAddress.test.tsx → src/modules/reports/unit/ReportView.tsx",
	"src/pages/Units/Detail/UnitAddress.test.tsx → src/modules/reports/unit/ReportsTab.tsx",
	"src/pages/Units/Detail/UnitDetail.anyLevel.test.tsx → src/modules/reports/unit/ReportsTab.tsx",
	"src/tests/BulkReportsTestKit.tsx → src/modules/reports/all/ReportsPage.tsx",
	"src/tests/BulkReportsTestKit.tsx → src/modules/reports/models/ReportsAcrossOwners.ts",
	"src/tests/ChangedMetricsReportKit.tsx → src/modules/reports/models/Report.ts",
	"src/tests/ChangedMetricsReportKit.tsx → src/modules/reports/unit/ReportView.tsx",
	"src/tests/ChangedMetricsReportKit.tsx → src/modules/reports/unit/ReportsTab.tsx",
	"src/tests/MetricsReportKit.tsx → src/modules/reports/all/ReportsPage.tsx",
	"src/tests/MetricsReportKit.tsx → src/modules/reports/models/Report.ts",
	"src/tests/MetricsReportKit.tsx → src/modules/reports/unit/ReportView.tsx",
	"src/tests/MetricsReportKit.tsx → src/modules/reports/unit/ReportsTab.tsx",
	"src/tests/PrintedMetricsReportKit.tsx → src/modules/reports/all/ReportsPage.tsx",
	"src/tests/PrintedMetricsReportKit.tsx → src/modules/reports/unit/ReportView.tsx",
	"src/tests/PrintedMetricsReportKit.tsx → src/modules/reports/unit/ReportsTab.tsx",
	"src/tests/PrintedMetricsReportKit.tsx → src/modules/reports/unit/print/reportPrintRoutes.tsx",
	"src/tests/RealityCheckFixture.tsx → src/modules/forecasting/reality-check/ForecastRealityCheck.tsx",
	"src/tests/ReportPrintTestKit.tsx → src/modules/reports/models/Report.ts",
	"src/tests/ReportPrintTestKit.tsx → src/modules/reports/unit/ReportView.tsx",
	"src/tests/ReportPrintTestKit.tsx → src/modules/reports/unit/ReportsTab.tsx",
	"src/tests/ReportPrintTestKit.tsx → src/modules/reports/unit/print/ReportPrintPage.tsx",
	"src/tests/ReportPrintTestKit.tsx → src/modules/reports/unit/print/ReportsPrintPage.tsx",
	"src/tests/ReportPrintTestKit.tsx → src/modules/reports/unit/print/reportPrintRoutes.tsx",
	"src/tests/ReportPrintTestKit.tsx → src/modules/reports/unit/reportOwner.ts",
	"src/tests/ReportSectionsTestKit.tsx → src/modules/reports/models/Report.ts",
	"src/tests/ReportSectionsTestKit.tsx → src/modules/reports/reportAnswers.ts",
	"src/tests/ReportSectionsTestKit.tsx → src/modules/reports/unit/print/ReportPrintDocument.tsx",
	"src/tests/ReportSectionsTestKit.tsx → src/modules/reports/unit/wizard/reportTypes.ts",
	"src/tests/ReportSectionsTestKit.tsx → src/modules/reports/unit/wizard/thenAndNow/thenAndNowDraft.ts",
	"src/tests/ReportSectionsTestKit.tsx → src/modules/reports/unit/wizard/useNotesInPdf.ts",
	"src/tests/ReportsTestKit.tsx → src/modules/reports/models/Report.ts",
	"src/tests/ReportsTestKit.tsx → src/modules/reports/models/thenAndNowReport.ts",
	"src/tests/ReportsTestKit.tsx → src/modules/reports/unit/reportOwner.ts",
	"src/tests/SectionsOfAMadeUpType.tsx → src/modules/reports/models/Report.ts",
	"src/tests/SectionsOfAMadeUpType.tsx → src/modules/reports/unit/wizard/notesInPdf.ts",
	"src/tests/SectionsOfAMadeUpType.tsx → src/modules/reports/unit/wizard/sections/newSectionId.ts",
	"src/tests/SectionsOfAMadeUpType.tsx → src/modules/reports/unit/wizard/sections/reportTypeSections.ts",
	"src/tests/SectionsOfAMadeUpType.tsx → src/modules/reports/unit/wizard/sections/sectionOrder.ts",
	"src/tests/SectionsOfAMadeUpType.tsx → src/modules/reports/unit/wizard/sections/sectionsStepOf.ts",
	"src/tests/SectionsOfAMadeUpType.tsx → src/modules/reports/unit/wizard/useNotesInPdf.ts",
	"src/tests/flowMetricsFromService.ts → src/modules/flow-metrics/reads/flowItemFields.ts",
	"src/tests/flowMetricsFromService.ts → src/modules/flow-metrics/reads/metricTotal.ts",
	"src/tests/flowMetricsHarness.ts → src/modules/flow-metrics/charts/chartUnit.ts",
	"src/tests/flowMetricsHarness.ts → src/modules/flow-metrics/reads/metricRead.ts",
	"src/tests/overTimeWidgetsOnService.tsx → src/modules/flow-metrics/charts/chartUnit.ts",
	"src/tests/overTimeWidgetsOnService.tsx → src/modules/flow-metrics/charts/overTime/usePercentilesOverTimeChart.tsx",
	"src/tests/overTimeWidgetsOnService.tsx → src/modules/flow-metrics/charts/overTime/useProcessBehaviourOverTimeChart.tsx",
	"src/tests/overTimeWidgetsOnService.tsx → src/modules/flow-metrics/charts/overTime/useWithinSleOverTimeChart.tsx",
	"src/tests/overTimeWidgetsOnService.tsx → src/modules/flow-metrics/charts/standAloneChart.ts",
	"src/tests/overTimeWidgetsOnService.tsx → src/modules/flow-metrics/reads/metricRead.ts",
];

/** The one file that creates the modules' API ports, and so names each by its own file. */
const API_PORT_WIRING = "src/services/Api/ApiServiceContext.ts";

const MODULE_API_PORT = /^src\/modules\/[^/]+\/[^/]+Api\.ts$/;

/** The entries tests may use beside `index.ts`: samples and helpers, and the API port. */
const TEST_ENTRIES = ["testing.ts", "*Api.ts"];

const TEST_IMPORTER = /(\.(test|spec)\.[tj]sx?$|^src\/tests\/)/;

interface Finding {
	rule: string;
	details: {
		from_path?: string;
		to_path?: string;
		path?: string;
		reason?: string;
	};
}

const bySortOrder = (a: string, b: string): number => a.localeCompare(b);

const slashed = (path: string): string => path.replaceAll("\\", "/");

/** An import is named by both ends; a file no zone holds is named by itself. */
const toEntry = ({ rule, details }: Finding): string => {
	if (details.from_path && details.to_path) {
		return `${slashed(details.from_path)} → ${slashed(details.to_path)}`;
	}
	if (details.path) {
		return slashed(details.path);
	}
	throw new Error(
		`The boundary check reported a finding with no file: ${rule}`,
	);
};

const entriesOf = (findings: Finding[]): string[] =>
	findings.map(toEntry).sort(bySortOrder);

const reachesPastAnEntry = ({ details }: Finding): boolean =>
	details.reason === "internal_file";

const isApiPortWiring = (finding: Finding): boolean =>
	reachesPastAnEntry(finding) &&
	slashed(finding.details.from_path ?? "") === API_PORT_WIRING &&
	MODULE_API_PORT.test(slashed(finding.details.to_path ?? ""));

const realConfig = join(frontendRoot, ".fallowrc.json");

/**
 * Runs the boundary check over a project root.
 * Anything but "no violations" (0) or "violations found" (1) is a failed run, never an empty result.
 */
const runCheck = (root: string, config: string, scope: string[]): Finding[] => {
	const launcher = nodeRequire.resolve("fallow/bin/fallow");
	const run = spawnSync(
		process.execPath,
		[
			launcher,
			"architecture",
			"--only-rules",
			"boundaries",
			...scope,
			"-r",
			root,
			"-c",
			config,
			"-f",
			"json",
		],
		{
			encoding: "utf8",
			maxBuffer: 64 * 1024 * 1024,
			timeout: 60_000,
			cwd: root,
		},
	);

	if (run.error) {
		throw new Error(`The boundary check could not start: ${run.error.message}`);
	}

	if (run.status !== 0 && run.status !== 1) {
		throw new Error(
			`The boundary check failed with status ${run.status}.\nstderr: ${run.stderr}\nstdout: ${run.stdout}`,
		);
	}

	let report: { findings?: Finding[] };
	try {
		report = JSON.parse(run.stdout);
	} catch {
		throw new Error(
			`The boundary check printed something other than JSON.\nstderr: ${run.stderr}\nstdout: ${run.stdout}`,
		);
	}

	if (!Array.isArray(report.findings)) {
		throw new Error(
			`The boundary check printed no list of violations.\nstdout: ${run.stdout}`,
		);
	}

	const reportedAny = report.findings.length > 0;
	if (reportedAny !== (run.status === 1)) {
		throw new Error(
			`The boundary check exited with status ${run.status} but its violations disagree.\nstdout: ${run.stdout}`,
		);
	}

	return report.findings;
};

/** One entry per leak in the production files: a leaking file pair, or a file no zone holds. */
const findLeaks = (root: string, config: string = realConfig): string[] =>
	entriesOf(
		runCheck(root, config, ["--production"]).filter(
			(finding) => !isApiPortWiring(finding),
		),
	);

/**
 * The real configuration with the test entries opened and the layer rules taken out. A layer
 * rule would otherwise report a test's import in place of the entry it reaches past.
 */
const configForTests = (): string => {
	const config = JSON.parse(readFileSync(realConfig, "utf8"));
	const modules = config.boundaries.zones.find(
		(zone: { name: string }) => zone.name === "modules",
	);
	modules.publicFiles = [...(modules.publicFiles ?? []), ...TEST_ENTRIES];
	config.boundaries.rules = [];
	delete config.$schema;

	const path = join(temporaryFolder(), ".fallowrc.json");
	writeFileSync(path, JSON.stringify(config));

	return path;
};

/** One entry per import from a test or a kit that reaches past a module's entries. */
const findDeepTestImports = (root: string): string[] =>
	entriesOf(
		runCheck(root, configForTests(), []).filter(
			(finding) =>
				reachesPastAnEntry(finding) &&
				TEST_IMPORTER.test(slashed(finding.details.from_path ?? "")),
		),
	);

/** What is left of `entries` after taking away one match for each item of `removed`. */
const without = (entries: string[], removed: string[]): string[] => {
	const toRemove = [...removed];

	return entries.filter((entry) => {
		const at = toRemove.indexOf(entry);
		if (at < 0) {
			return true;
		}
		toRemove.splice(at, 1);

		return false;
	});
};

const compareWithAllowList = (found: string[], allowed: string[]) => ({
	newcomers: without(found, allowed),
	stale: without(allowed, found),
});

const describeDrift = (drift: ReturnType<typeof compareWithAllowList>) =>
	[
		`New leaks (fix them, do not list them): ${drift.newcomers.join("; ") || "none"}`,
		"To fix one, import from the module's index.ts (a test may also use testing.ts or the API port file). A file named alone sits in no layer of .fallowrc.json.",
		`Listed but gone (delete these entries): ${drift.stale.join("; ") || "none"}`,
	].join("\n");

const trees: string[] = [];

const temporaryFolder = (): string => {
	const folder = mkdtempSync(join(tmpdir(), "layer-boundaries-"));
	trees.push(folder);

	return folder;
};

/** Writes a small project to a throwaway folder, removed after each test. */
const projectWith = (files: Record<string, string>): string => {
	const root = temporaryFolder();
	// The configuration is refused for a project that has no module at all.
	const withAModule = { "src/modules/any/index.ts": "export {};\n", ...files };

	for (const [path, content] of Object.entries(withAModule)) {
		mkdirSync(dirname(join(root, path)), { recursive: true });
		writeFileSync(join(root, path), content);
	}

	return root;
};

const specifierFrom = (importer: string, target: string): string => {
	const path = posix
		.relative(posix.dirname(importer), target)
		.replace(/\.(ts|tsx)$/, "");

	return path.startsWith(".") ? path : `./${path}`;
};

const importStatement = (importer: string, target: string, name = "value") =>
	`import { ${name} } from "${specifierFrom(importer, target)}";\n`;

const importFiles = (importer: string, target: string) => ({
	[importer]: `${importStatement(importer, target)}export const used = value;\n`,
	[target]: "export const value = 1;\n",
});

/** A project whose one file reaches into another, plus the target it reaches. */
const importing = (importer: string, target: string): string =>
	projectWith(importFiles(importer, target));

/**
 * A component reaching into a page, kept next to a scenario's own files. A scenario that
 * expects nothing else to be reported still sees this one, so a run that applied no rule fails.
 */
const control = {
	importer: "src/components/Control.tsx",
	target: "src/pages/ControlPage.tsx",
	entry: "src/components/Control.tsx → src/pages/ControlPage.tsx",
};

const importingAlongsideControl = (importer: string, target: string): string =>
	projectWith({
		...importFiles(importer, target),
		...importFiles(control.importer, control.target),
	});

const projectImporting = (pairs: [importer: string, target: string][]) =>
	projectWith(
		Object.assign(
			{},
			...pairs.map(([importer, target]) => importFiles(importer, target)),
		),
	);

const entries = (pairs: [importer: string, target: string][]): string[] =>
	pairs
		.map(([importer, target]) => `${importer} → ${target}`)
		.sort(bySortOrder);

const leaksUnder = (layer: string, entries: string[]): string[] =>
	entries.filter((entry) => entry.startsWith(`src/${layer}/`));

describe("the frontend layers", () => {
	afterEach(() => {
		for (const root of trees.splice(0)) {
			rmSync(root, { recursive: true, force: true });
		}
	});

	describe("today's leaks", () => {
		let leaksToday: string[] = [];
		let deepTestImportsToday: string[] = [];

		beforeAll(() => {
			leaksToday = findLeaks(frontendRoot);
			deepTestImportsToday = findDeepTestImports(frontendRoot);
		});

		it("lets tests and kits reach past a module's entries only in the listed places, and in all of them", () => {
			const drift = compareWithAllowList(
				deepTestImportsToday,
				[...ALLOWED_DEEP_TEST_IMPORTS].sort(bySortOrder),
			);

			expect(drift, describeDrift(drift)).toEqual({
				newcomers: [],
				stale: [],
			});
		});

		it("lets components reach into pages and modules only in the nine listed places, and in all of them", () => {
			const drift = compareWithAllowList(
				leaksUnder("components", leaksToday),
				leaksUnder("components", ALLOWED_LEAKS),
			);

			expect(drift, describeDrift(drift)).toEqual({
				newcomers: [],
				stale: [],
			});
		});

		it("lets the frontend cross its layers only in the sixteen listed places, and in all of them", () => {
			const drift = compareWithAllowList(
				leaksToday,
				[...ALLOWED_LEAKS].sort(bySortOrder),
			);

			expect(drift, describeDrift(drift)).toEqual({
				newcomers: [],
				stale: [],
			});
		});
	});

	describe("a component reaching into a page", () => {
		const importer = "src/components/Widget.tsx";
		const target = "src/pages/Page.tsx";

		it("is refused as a new leak, naming the component and the page", () => {
			const drift = compareWithAllowList(
				findLeaks(importing(importer, target)),
				[],
			);

			expect(drift).toEqual({
				newcomers: [`${importer} → ${target}`],
				stale: [],
			});
		});

		it("is refused as a new leak even in a file nothing imports", () => {
			const orphan = "src/components/Orphan.tsx";
			const root = projectWith({
				"package.json": '{ "name": "fixture", "private": true }\n',
				"src/main.tsx": 'import "./App";\n',
				"src/App.tsx": "export const App = 1;\n",
				...importFiles(orphan, target),
			});

			const drift = compareWithAllowList(findLeaks(root), []);

			expect(drift).toEqual({
				newcomers: [`${orphan} → ${target}`],
				stale: [],
			});
		});

		it("is refused as a new leak when the page is imported lazily", () => {
			const lazy = "src/components/Lazy.tsx";
			const lazyTarget = "src/pages/Other.tsx";
			const root = projectWith({
				[lazy]: `import { lazy } from "react";\nexport const Other = lazy(() => import("${specifierFrom(lazy, lazyTarget)}"));\n`,
				[lazyTarget]: "export default 1;\n",
			});

			const drift = compareWithAllowList(findLeaks(root), []);

			expect(drift).toEqual({
				newcomers: [`${lazy} → ${lazyTarget}`],
				stale: [],
			});
		});

		it.each([".test.ts", ".test.tsx"])(
			"is not reported when it is only a %s file that does so",
			(suffix) => {
				const root = importingAlongsideControl(
					`src/components/Widget${suffix}`,
					target,
				);

				expect(findLeaks(root)).toEqual([control.entry]);
			},
		);

		it("is reported once, however many times the component imports that page", () => {
			const root = projectWith({
				...importFiles(control.importer, control.target),
				[importer]: [
					importStatement(importer, target, "value"),
					importStatement(importer, target, "other"),
					`export { value as again } from "${specifierFrom(importer, target)}";\n`,
					"export const used = value + other;\n",
				].join(""),
				[target]: "export const value = 1;\nexport const other = 2;\n",
			});

			expect(findLeaks(root)).toEqual(
				[control.entry, `${importer} → ${target}`].sort(bySortOrder),
			);
		});
	});

	describe("a leak that is listed once", () => {
		const entry = "src/components/Widget.tsx → src/pages/Page.tsx";

		it("is refused as a new leak when the same entry turns up a second time", () => {
			expect(compareWithAllowList([entry, entry], [entry])).toEqual({
				newcomers: [entry],
				stale: [],
			});
		});

		it("is refused as stale when it is listed twice but found only once", () => {
			expect(compareWithAllowList([entry], [entry, entry])).toEqual({
				newcomers: [],
				stale: [entry],
			});
		});
	});

	describe("a listed leak that has been fixed", () => {
		it("is refused as stale until its entry is deleted, naming the entry", () => {
			const fixed = "src/components/Widget.tsx → src/pages/Page.tsx";
			const root = projectWith({
				"src/components/Widget.tsx": "export const used = 1;\n",
				"src/pages/Page.tsx": "export const value = 1;\n",
				...importFiles(control.importer, control.target),
			});

			const drift = compareWithAllowList(findLeaks(root), [
				fixed,
				control.entry,
			]);

			expect(drift).toEqual({ newcomers: [], stale: [fixed] });
		});
	});

	describe("directions the layers allow", () => {
		it.each([
			{
				direction: "a component using a hook",
				importer: "src/components/Widget.tsx",
				target: "src/hooks/useThing.ts",
			},
			{
				direction: "a page using a component",
				importer: "src/pages/Page.tsx",
				target: "src/components/Widget.tsx",
			},
		])("report nothing for $direction", ({ importer, target }) => {
			const root = importingAlongsideControl(importer, target);

			expect(findLeaks(root)).toEqual([control.entry]);
		});
	});

	describe("each remaining layer rule is in force", () => {
		it.each([
			{
				rule: "a hook reaching into a page",
				importer: "src/hooks/useThing.ts",
				target: "src/pages/Page.tsx",
			},
			{
				rule: "a hook reaching into a component",
				importer: "src/hooks/useThing.ts",
				target: "src/components/Widget.tsx",
			},
			{
				rule: "a service reaching into a hook",
				importer: "src/services/Reporter.ts",
				target: "src/hooks/useThing.ts",
			},
			{
				rule: "a hook reaching into a module",
				importer: "src/hooks/useThing.ts",
				target: "src/modules/thing/index.ts",
			},
			{
				rule: "a model reaching into a module",
				importer: "src/models/Shape.ts",
				target: "src/modules/thing/index.ts",
			},
			{
				rule: "a utility reaching into a module",
				importer: "src/utils/refusal.ts",
				target: "src/modules/thing/index.ts",
			},
			{
				rule: "a model reaching into a page",
				importer: "src/models/Shape.ts",
				target: "src/pages/Page.tsx",
			},
			{
				rule: "a utility reaching into a service",
				importer: "src/utils/refusal.ts",
				target: "src/services/Api.ts",
			},
		])("refuses $rule, naming both ends", ({ importer, target }) => {
			const drift = compareWithAllowList(
				findLeaks(importing(importer, target)),
				[],
			);

			expect(drift).toEqual({
				newcomers: [`${importer} → ${target}`],
				stale: [],
			});
		});
	});

	describe("a module used past its index.ts", () => {
		const inner = "src/modules/billing/inner.ts";

		it("is refused from a page, another module, a file directly in src, a type-only import and for testing.ts, and not through the index", () => {
			const refused: [string, string][] = [
				["src/pages/Page.tsx", inner],
				["src/modules/shipping/Neighbour.ts", "src/modules/billing/other.ts"],
				["src/App.tsx", "src/modules/billing/forApp.ts"],
				["src/pages/Nested.tsx", "src/modules/billing/nested/index.ts"],
				["src/pages/Sample.tsx", "src/modules/billing/testing.ts"],
			];
			const typeOnly = "src/pages/Typed.ts";
			const typed = "src/modules/billing/types.ts";
			const root = projectImporting([
				...refused,
				["src/modules/shipping/User.ts", "src/modules/billing/index.ts"],
				["src/pages/Proper.tsx", "src/modules/billing/index.ts"],
			]);
			writeFileSync(
				join(root, typeOnly),
				`import type { Shape } from "${specifierFrom(typeOnly, typed)}";\nexport const used: Shape = 1;\n`,
			);
			writeFileSync(join(root, typed), "export type Shape = number;\n");

			expect(findLeaks(root)).toEqual(entries([...refused, [typeOnly, typed]]));
		});

		it("lets the file that creates the API ports name a module's port, and nothing else", () => {
			const wiring = "src/services/Api/ApiServiceContext.ts";
			const port = "src/modules/billing/BillingApi.ts";
			const refused: [string, string][] = [
				[wiring, inner],
				[wiring, "src/modules/billing/nested/NestedApi.ts"],
				["src/services/Other.ts", port],
			];
			const root = projectWith({
				...importFiles("src/services/Other.ts", port),
				...importFiles(refused[1][0], refused[1][1]),
				[inner]: "export const value = 1;\n",
				[wiring]: [
					importStatement(wiring, port, "value"),
					importStatement(wiring, inner, "value as inside"),
					importStatement(wiring, refused[1][1], "value as nested"),
					"export const used = [value, inside, nested];\n",
				].join(""),
			});

			expect(findLeaks(root)).toEqual(entries(refused));
		});

		it("lets a test use the index, testing.ts and the API port, and its own module's tests anything", () => {
			const pageTest = "src/pages/Page.test.tsx";
			const refused: [string, string][] = [
				[pageTest, inner],
				["src/tests/Kit.ts", inner],
				["src/hooks/useThing.test.ts", inner],
			];
			const root = projectWith({
				...importFiles("src/modules/billing/own.test.ts", inner),
				...importFiles("src/tests/Kit.ts", inner),
				...importFiles("src/hooks/useThing.test.ts", inner),
				"src/modules/billing/index.ts": "export const value = 1;\n",
				"src/modules/billing/testing.ts": "export const value = 1;\n",
				"src/modules/billing/BillingApi.ts": "export const value = 1;\n",
				[pageTest]: [
					importStatement(pageTest, "src/modules/billing/index.ts", "value"),
					importStatement(
						pageTest,
						"src/modules/billing/testing.ts",
						"value as sample",
					),
					importStatement(
						pageTest,
						"src/modules/billing/BillingApi.ts",
						"value as port",
					),
					importStatement(pageTest, inner, "value as inside"),
					"export const used = [value, sample, port, inside];\n",
				].join(""),
			});

			expect(findDeepTestImports(root)).toEqual(entries(refused));
		});
	});

	describe("a file no layer holds", () => {
		it("is refused by name, in a new folder of src and directly in src/modules", () => {
			const root = projectWith({
				"src/workers/sync.ts": "export const value = 1;\n",
				"src/modules/loose.ts": "export const value = 1;\n",
				"src/pages/Page.tsx": "export const value = 1;\n",
				"public/serviceWorker.js": "export const value = 1;\n",
				"tooling.config.ts": "export default 1;\n",
			});

			expect(findLeaks(root)).toEqual([
				"src/modules/loose.ts",
				"src/workers/sync.ts",
			]);
		});
	});

	describe("a boundary check that cannot run", () => {
		it("fails the test, quoting what it printed, instead of reporting no leaks", () => {
			const root = importing("src/components/Widget.tsx", "src/pages/Page.tsx");
			const missingConfig = join(root, "missing.fallowrc.json");

			expect(() => findLeaks(root, missingConfig)).toThrow(
				/status 2[\s\S]*missing\.fallowrc\.json/,
			);
		});
	});
});
