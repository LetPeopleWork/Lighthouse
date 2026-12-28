import { strict as assert } from 'node:assert';
import { resolve } from 'node:path';
import test from 'node:test';
import { checkScannedYamlFiles, indentOf, structuralLines } from './scanned-yaml-files.mjs';

const REPO_ROOT = resolve(import.meta.dirname, '../..');
const SWITCH = 'LIGHTHOUSE_TEST_TIMINGS';
const BUDGET = 'LIGHTHOUSE_TIME_BUDGET';
const BACKEND = '.github/workflows/ci_backend.yml';
const FRONTEND = '.github/workflows/ci_frontend.yml';
const CHECKS = '.github/workflows/ci_checks.yml';

// GitHub compares strings without regard to case. Only "off" switches the tracking off.
const OFF_VALUES = ['off', 'OFF', 'Off'];
const ON_VALUES = ['', 'on', 'false', 'of'];
const RUN_STATES = ['success', 'failure', 'cancelled'];

const TIMINGS_SCRIPT = /Scripts\/test-timings(?:\/\w|[ \t]*$)/m;
const TIMINGS_FILE = /test-timings[\w-]*\.csv/;
const TEST_COMMAND =
	/\bdotnet test\b|\b(?:pnpm|npm|yarn)(?: run)? test\b|\bplaywright test\b|\bnode --test\b|\bunittest\b/;
const HELPER_ACTION = /uses:\s*actions\/(?:checkout|download-artifact|setup-[\w-]+)@/;
const UPLOAD = /uses:\s*actions\/upload-artifact@/;
const RUN_RESULTS = /TestResults|test-results|playwright-report|failure\(\)/;
const ALWAYS = /\balways\s*\(/;

// --- GitHub expressions, as far as the tracking conditions and the limit per test use them ---

// Anything the reader does not know is refused: read as empty, it could hide a step that still runs.
class Unreadable extends Error {}

const TOKEN = /\s+|&&|\|\||==|!=|\(|\)|'[^']*'|[A-Za-z_][\w.-]*/y;

function tokensOf(expression) {
	const tokens = [];
	TOKEN.lastIndex = 0;
	while (TOKEN.lastIndex < expression.length) {
		const match = TOKEN.exec(expression);
		if (match === null) throw new Unreadable(`cannot read the expression "${expression}"`);
		if (match[0].trim() !== '') tokens.push(match[0]);
	}
	return tokens;
}

// `values` holds every context the expression may name, such as "vars.X".
function evaluate(expression, values) {
	const tokens = tokensOf(expression);
	let next = 0;
	const take = (token) => tokens[next] === token && ++next > 0;
	const same = (a, b) => String(a).toLowerCase() === String(b).toLowerCase();
	const refuse = (what) => {
		throw new Unreadable(`${what} in "${expression}"`);
	};

	const primary = () => {
		if (take('(')) {
			const value = or();
			if (!take(')')) refuse('a bracket that is not closed');
			return value;
		}
		const token = tokens[next++] ?? refuse('a missing value');
		if (token.startsWith("'")) return token.slice(1, -1);
		if (take('(')) {
			if (token !== 'always' || !take(')')) refuse(`the unknown function ${token}()`);
			return true;
		}
		return values.has(token) ? values.get(token) : refuse(`the unknown context ${token}`);
	};
	const equality = () => {
		const left = primary();
		if (take('==')) return same(left, primary());
		if (take('!=')) return !same(left, primary());
		return left;
	};
	const and = () => {
		let value = equality();
		while (take('&&')) {
			const right = equality();
			value = value && right;
		}
		return value;
	};
	const or = () => {
		let value = and();
		while (take('||')) {
			const right = and();
			value = value || right;
		}
		return value;
	};

	const result = or();
	if (next !== tokens.length) refuse('something left over');
	return result;
}

const unwrap = (value) => value.replace(/^\$\{\{(.*)\}\}$/s, '$1').trim();

// GitHub adds success() to a condition that names no status of its own.
function holds(condition, { timings, status = 'success', inputs }) {
	const expression = unwrap(condition);
	const gate = ALWAYS.test(expression) || status === 'success';
	if (expression === '') return gate;
	const values = new Map([
		[`vars.${SWITCH}`, timings],
		['inputs.backend', inputs.backend],
		['inputs.frontend', inputs.frontend],
	]);
	return gate && Boolean(evaluate(expression, values));
}

// --- Reading workflows and composite actions ---

const isContent = (text) => text.trim() !== '' && !text.trim().startsWith('#');

function blockEnd(lines, from, belongs) {
	let end = from + 1;
	while (end < lines.length && (!isContent(lines[end].text) || belongs(lines[end].text))) end++;
	return end;
}

function valueOf(block, raw, column, key) {
	const pattern = new RegExp(`^(?: {${column}}| {${Math.max(column - 2, 0)}}- )${key}:(.*)$`);
	for (const { text, line } of block) {
		const match = pattern.exec(text);
		if (match === null) continue;
		const value = match[1].replace(/\s+#.*$/, '').trim();
		if (!/^[|>][+-]?$/.test(value)) return value.replace(/^(["'])(.*)\1$/, '$2');
		const folded = [];
		for (let i = line; i < raw.length && (raw[i].trim() === '' || indentOf(raw[i]) > column); i++) {
			folded.push(raw[i].trim());
		}
		return folded.join(' ').trim();
	}
	return '';
}

// `after` is the line that follows the job: the text of a block scalar is not among the job's own lines.
function stepsOf(job, raw, column, after) {
	const header = job.findIndex(({ text }) => new RegExp(`^ {${column}}steps:\\s*(#.*)?$`).test(text));
	if (header === -1) return [];
	const body = job.slice(header + 1);
	const first = body.find(({ text }) => isContent(text));
	const indent = indentOf(first.text);
	const starts = [];
	for (let i = 0; i < body.length; i++) {
		const { text } = body[i];
		if (!isContent(text)) continue;
		if (indentOf(text) < indent || (indentOf(text) === indent && !text.trim().startsWith('-'))) break;
		if (indentOf(text) === indent) starts.push(i);
	}
	return starts.map((start) => {
		const end = blockEnd(body, start, (text) => indentOf(text) > indent);
		const block = body.slice(start, end);
		const text = raw
			.slice(block[0].line - 1, (body[end]?.line ?? after) - 1)
			.filter(isContent)
			.join('\n');
		const name = valueOf(block, raw, indent + 2, 'name') || valueOf(block, raw, indent + 2, 'uses');
		return { name, text, condition: valueOf(block, raw, indent + 2, 'if') };
	});
}

function jobsOf(content) {
	const raw = content.split(/\r?\n/);
	const lines = structuralLines(content);
	const section = lines.findIndex(({ text }) => /^(jobs|runs):\s*(#.*)?$/.test(text));
	if (section === -1) return [];
	const composite = lines[section].text.startsWith('runs');
	const end = blockEnd(lines, section, (text) => indentOf(text) > 0);
	const body = lines.slice(section + 1, end);
	const blocks = composite
		? [body]
		: body.flatMap(({ text }, i) =>
				/^ {2}[\w-]+:\s*(#.*)?$/.test(text)
					? [body.slice(i, blockEnd(body, i, (line) => indentOf(line) > 2))]
					: [],
			);
	const column = composite ? 2 : 4;
	return blocks.map((block) => ({
		name: valueOf(block, raw, column, 'name') || block[0].text.trim().replace(/:.*$/, ''),
		condition: composite ? '' : valueOf(block, raw, column, 'if'),
		steps: stepsOf(block, raw, column, lines[lines.indexOf(block.at(-1)) + 1]?.line ?? raw.length + 1),
	}));
}

// --- What tracks test times, and what runs tests ---

const runsTimingsScript = (step) => TIMINGS_SCRIPT.test(step.text);

function madeFiles(allSteps) {
	return allSteps
		.filter(runsTimingsScript)
		.flatMap((step) => [...step.text.matchAll(/--output[ =]+(\S+)/g)].map((match) => match[1]));
}

function survey(files) {
	const workflows = files.map(({ file, content }) => ({ file, jobs: jobsOf(content), content }));
	const allSteps = workflows.flatMap(({ jobs }) => jobs.flatMap((job) => job.steps));
	const made = madeFiles(allSteps);
	const uploadsTimings = (step) =>
		UPLOAD.test(step.text) &&
		(TIMINGS_FILE.test(step.text) || made.some((name) => step.text.includes(name)));
	const tracks = (step) => runsTimingsScript(step) || uploadsTimings(step);
	const testingActions = workflows
		.filter(({ jobs }) => jobs.some((job) => job.steps.some((step) => TEST_COMMAND.test(step.text))))
		.map(({ file }) => `./${file.replace(/\/action\.ya?ml$/, '')}`);
	const runsTests = (step) =>
		!tracks(step) &&
		(TEST_COMMAND.test(step.text) ||
			testingActions.some((action) => new RegExp(`uses:\\s*${action}\\s*$`, 'm').test(step.text)));

	const places = [];
	const mustNotDepend = [];
	const wronglySkippable = [];
	for (const { file, jobs } of workflows) {
		for (const job of jobs) {
			const onlyTracks =
				job.steps.some(tracks) &&
				job.steps.every((step) => tracks(step) || HELPER_ACTION.test(step.text));
			if (onlyTracks) {
				places.push({
					file,
					label: `${file}: job "${job.name}"`,
					kind: job.steps.some((step) => /unittest .*Scripts\/test-timings\/tests/.test(step.text))
						? 'script-job'
						: 'other-job',
					job,
				});
			} else if (job.condition.includes(SWITCH)) {
				wronglySkippable.push(`${file}: job "${job.name}"`);
			}
			for (const step of job.steps) {
				const label = `${file}: step "${step.name}"`;
				if (!onlyTracks && tracks(step)) {
					places.push({ file, label, kind: kindOf(step, uploadsTimings), job, step });
				}
				const keptResults = UPLOAD.test(step.text) && RUN_RESULTS.test(step.text) && !tracks(step);
				if (runsTests(step) || keptResults) {
					mustNotDepend.push({
						file,
						label,
						kind: keptResults ? 'results' : 'tests',
						depends: step.text.includes(SWITCH) || job.condition.includes(SWITCH),
					});
				}
			}
		}
	}
	const budgets = workflows.flatMap(({ file, content }) =>
		structuralLines(content).flatMap(({ text, line }) => {
			const match = new RegExp(`^\\s*(?:- )?${BUDGET}:\\s*(.*)$`).exec(text);
			return match === null ? [] : [{ file, line, value: match[1].trim() }];
		}),
	);
	return { places, mustNotDepend, wronglySkippable, budgets };
}

function kindOf(step, uploadsTimings) {
	if (/check_budget\.py/.test(step.text)) return 'check';
	if (/_to_csv\.py/.test(step.text)) return 'make';
	if (uploadsTimings(step)) return 'upload';
	return 'other-step';
}

// --- The rules ---

const RUNS_WHEN_ON = {
	check: ({ status }) => status === 'success',
	make: () => true,
	upload: () => true,
	'script-job': ({ inputs }) => inputs.backend === 'true' || inputs.frontend === 'true',
};

function situationsOf(place) {
	if (place.step) {
		return RUN_STATES.map((status) => ({ status, inputs: { backend: 'true', frontend: 'true' } }));
	}
	const flags = ['true', 'false'];
	return flags.flatMap((backend) =>
		flags.map((frontend) => ({ status: 'success', inputs: { backend, frontend } })),
	);
}

function runsIn(place, situation, timings) {
	const context = { ...situation, timings };
	if (!place.step) return holds(place.job.condition, context);
	return holds(place.job.condition, { ...context, status: 'success' }) && holds(place.step.condition, context);
}

// A condition or value the reader refuses is a problem of the place that holds it.
function reading(label, problems) {
	try {
		return problems();
	} catch (error) {
		if (!(error instanceof Unreadable)) throw error;
		return [`${label}: ${error.message}`];
	}
}

const problemsOf = (place) => reading(place.label, () => switchProblems(place));

function switchProblems(place) {
	const situations = situationsOf(place);
	const stillRuns = OFF_VALUES.filter((value) =>
		situations.some((situation) => runsIn(place, situation, value)),
	);
	const problems = stillRuns.map((value) => `still runs with ${SWITCH}=${value}`);
	const before = RUNS_WHEN_ON[place.kind];
	for (const value of ON_VALUES) {
		for (const situation of situations) {
			const succeeded = situation.status === 'success';
			const expected = before ? before(situation) : succeeded || undefined;
			if (expected !== undefined && runsIn(place, situation, value) !== expected) {
				const inputs = Object.entries(situation.inputs).map(([key, flag]) => ` ${key}=${flag}`);
				problems.push(
					`with ${SWITCH}="${value}", run state ${situation.status}${inputs.join('')}: ${expected ? 'must run but is skipped' : 'must be skipped but runs'}`,
				);
			}
		}
	}
	return problems;
}

const budgetProblems = (budget) =>
	reading(`${budget.file}:${budget.line}`, () => limitProblems(budget));

function limitProblems({ value }) {
	const expression = unwrap(value);
	const problems = [];
	for (const timings of [...OFF_VALUES, ...ON_VALUES]) {
		for (const budget of ['', 'warn', 'off']) {
			const actual =
				expression === value
					? value
					: String(
							evaluate(
								expression,
								new Map([
									[`vars.${SWITCH}`, timings],
									[`vars.${BUDGET}`, budget],
								]),
							),
						);
			const expected = OFF_VALUES.includes(timings) ? 'off' : budget;
			if (actual !== expected) {
				problems.push(`${SWITCH}="${timings}", ${BUDGET}="${budget}": limit is "${actual}", not "${expected}"`);
			}
		}
	}
	return problems;
}

function offenders(found) {
	return [
		...found.places.filter((place) => problemsOf(place).length > 0).map((place) => place.label),
		...found.mustNotDepend.filter((step) => step.depends).map((step) => step.label),
		...found.wronglySkippable,
		...found.budgets
			.filter((budget) => budgetProblems(budget).length > 0)
			.map((budget) => `${budget.file}: ${BUDGET}`),
	].sort();
}

// --- The repository's workflows ---

const repository = survey(await checkScannedYamlFiles(REPO_ROOT, (file, content) => [{ file, content }]));

test('the search finds the timing steps, the timing script job and the test steps of this repository', () => {
	const found = (entries) => new Set(entries.map((entry) => `${entry.file} ${entry.kind}`));
	const places = found(repository.places);
	const untouched = found(repository.mustNotDepend);

	const missing = [
		...[BACKEND, FRONTEND].flatMap((file) => ['make', 'upload', 'check'].map((kind) => `${file} ${kind}`)),
		`${CHECKS} script-job`,
	].filter((entry) => !places.has(entry));
	missing.push(
		...[`${BACKEND} tests`, `${FRONTEND} tests`, `${BACKEND} results`].filter((entry) => !untouched.has(entry)),
	);

	assert.deepEqual(
		missing,
		[],
		'WHAT: the search no longer finds these. WHY: a search that finds nothing passes every rule. HOW: teach the search the new shape of the workflows.',
	);
});

for (const place of repository.places) {
	test(`${place.label} is skipped when the timing switch is off and otherwise runs as before`, () => {
		assert.deepEqual(
			problemsOf(place),
			[],
			`WHAT: ${place.label} does not follow the switch. WHY: ${SWITCH}=off must skip all tracking of test times and change nothing else. HOW: add vars.${SWITCH} != 'off' to its condition and keep the present condition, in brackets where it holds an "or".`,
		);
	});
}

test('the limit per frontend test is off with the timing switch and otherwise follows its own variable', () => {
	const frontend = repository.budgets.filter((budget) => budget.file === FRONTEND);
	assert.notEqual(frontend.length, 0, `WHAT: ${FRONTEND} no longer sets ${BUDGET}.`);

	assert.deepEqual(
		repository.budgets.flatMap((budget) =>
			budgetProblems(budget).map((problem) => `${budget.file}:${budget.line}: ${problem}`),
		),
		[],
		`WHAT: the limit per test ignores ${SWITCH}. WHY: a limit per test is tracking of test times too. HOW: set ${BUDGET} to 'off' when ${SWITCH} is 'off', else to vars.${BUDGET}.`,
	);
});

test('no test step, no upload of test results and no calling job depends on the timing switch', () => {
	assert.deepEqual(
		[
			...repository.mustNotDepend.filter((step) => step.depends).map((step) => step.label),
			...repository.wronglySkippable,
		],
		[],
		`WHAT: these depend on ${SWITCH}. WHY: the switch must never stop a test or lose the results of a failed run. HOW: remove it from their condition.`,
	);
});

// --- Made-up workflows: what the rules above catch ---

const OFF = `vars.${SWITCH} != 'off'`;

const madeUpSteps = `jobs:
  build:
    steps:
    - name: tests
      run: dotnet test
    - name: tests behind the switch
      if: ${OFF}
      run: pnpm test
    - name: frontend behind the switch
      if: ${OFF}
      uses: ./.github/actions/made-up
    - name: results behind the switch
      if: failure() && ${OFF}
      uses: actions/upload-artifact@abc
      with:
        path: TestResults/**
    - name: make
      if: \${{ always() && ${OFF} }}
      run: |
        python3 Scripts/test-timings/new_to_csv.py \\
          --output durations.csv
    - name: make without the switch
      if: always()
      run: python3 Scripts/test-timings/vitest_to_csv.py
    - name: upload of a made file without the switch
      if: always()
      uses: actions/upload-artifact@abc
      with:
        path: |
          durations.csv
    - name: upload turned round
      if: always() && vars.${SWITCH} == 'off'
      uses: actions/upload-artifact@abc
      with:
        path: test-timings-x.csv
    - name: upload that lost always
      if: ${OFF}
      uses: actions/upload-artifact@abc
      with:
        path: test-timings-y.csv
    # Scripts/test-timings/in_a_comment.py belongs to no step.
    - name: check
      if: ${OFF}
      run: python3 Scripts/test-timings/check_budget.py
    - name: check that runs after failed tests
      if: always() && ${OFF}
      run: python3 Scripts/test-timings/check_budget.py
    - name: switch or an event
      if: always() && (${OFF} || github.event_name == 'push')
      run: python3 Scripts/test-timings/trx_to_csv.py
    - name: added later
      run: bash Scripts/test-timings/added-later.sh
`;

const scriptJob = (name, condition) => `  ${name}:
    if: ${condition}
    steps:
      - uses: actions/checkout@abc
      - run: python3 -m unittest discover -s Scripts/test-timings/tests
`;

const BOTH = "inputs.backend == 'true' || inputs.frontend == 'true'";

const madeUpJobs = `jobs:
${scriptJob('switched', `(${BOTH}) && ${OFF}`)}${scriptJob('unswitched', BOTH)}${scriptJob('without-brackets', `${BOTH} && ${OFF}`)}${scriptJob('present-condition-lost', OFF)}  caller:
    if: ${OFF}
    uses: ./.github/workflows/tests.yml
`;

const madeUpBudgets = `env:
  ${BUDGET}: \${{ vars.${SWITCH} == 'off' && 'off' || vars.${BUDGET} }}
jobs:
  build:
    env:
      ${BUDGET}: \${{ vars.${BUDGET} }}
    steps:
      - run: pnpm test
`;

const madeUpBudgetByEvent = `env:
  ${BUDGET}: \${{ vars.${SWITCH} == 'off' && 'off' || github.event_name == 'push' && 'warn' || vars.${BUDGET} }}
`;

test('a made-up step or job that breaks the switch is named by file and step', () => {
	const found = survey([
		{ file: '.github/actions/made-up/action.yml', content: 'runs:\n  steps:\n    - run: pnpm test\n' },
		{ file: 'steps.yml', content: madeUpSteps },
		{ file: 'jobs.yml', content: madeUpJobs },
		{ file: 'budgets.yml', content: madeUpBudgets },
		{ file: 'budget-by-event.yml', content: madeUpBudgetByEvent },
	]);

	assert.deepEqual(offenders(found), [
		`budget-by-event.yml: ${BUDGET}`,
		`budgets.yml: ${BUDGET}`,
		'jobs.yml: job "caller"',
		'jobs.yml: job "present-condition-lost"',
		'jobs.yml: job "unswitched"',
		'jobs.yml: job "without-brackets"',
		'steps.yml: step "added later"',
		'steps.yml: step "check that runs after failed tests"',
		'steps.yml: step "frontend behind the switch"',
		'steps.yml: step "make without the switch"',
		'steps.yml: step "results behind the switch"',
		'steps.yml: step "switch or an event"',
		'steps.yml: step "tests behind the switch"',
		'steps.yml: step "upload of a made file without the switch"',
		'steps.yml: step "upload that lost always"',
		'steps.yml: step "upload turned round"',
	]);
	const byEvent = found.places.find((place) => place.label === 'steps.yml: step "switch or an event"');
	assert.match(problemsOf(byEvent).join(), /^steps\.yml: step "switch or an event": .*context github\.event_name/);
});
