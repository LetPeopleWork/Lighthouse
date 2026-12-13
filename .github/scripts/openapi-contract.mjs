// Refuses a push that makes the API document stale for its consumers: compares the committed
// document at the previous main with the pushed one using oasdiff, and lets a deliberate break
// through only when a pushed commit carries the trailer with a reason.
import { spawnSync } from 'node:child_process';
import { appendFileSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';

const DOCUMENT_PATH = 'Lighthouse.Backend/openapi/v1.json';
const TRAILER_KEY = 'API-Breaking-Change';
const MAIN_REF = 'origin/main';
const ALL_ZERO = /^0+$/;
// Swashbuckle closes almost every answer object, so oasdiff would count a new answer field as
// breaking; these levels count it as info, because Lighthouse adds answer fields in minor releases.
const SEVERITY_LEVELS = resolve(import.meta.dirname, '..', 'openapi-severity-levels.txt');

const argumentValue = (name) => {
	const index = process.argv.indexOf(name);
	return index >= 0 ? process.argv[index + 1] : undefined;
};

const git = (...args) => spawnSync('git', args, { encoding: 'utf8', maxBuffer: 256 * 1024 * 1024 });

const commitExists = (sha) => git('cat-file', '-e', `${sha}^{commit}`).status === 0;

const documentAt = (sha) => {
	const shown = git('show', `${sha}:${DOCUMENT_PATH}`);
	return shown.status === 0 ? shown.stdout : undefined;
};

const trailerReasonsBetween = (base, head) =>
	git('log', `${base}..${head}`, `--format=%(trailers:key=${TRAILER_KEY},valueonly,unfold)`)
		.stdout.split('\n')
		.map((line) => line.trim())
		.filter((line) => line.length > 0);

// The job summary of the CI run names a break, so it is not only in the log; a missing or
// unwritable summary file never changes the verdict.
const writeJobSummary = (heading, breakReport, reasons) => {
	const summaryPath = process.env.GITHUB_STEP_SUMMARY;
	if (!summaryPath) {
		return;
	}
	const reasonLines = reasons.map((reason) => `- ${TRAILER_KEY}: ${reason}`);
	const text = [`### ${heading}`, '', '```', breakReport.trimEnd(), '```', '', ...reasonLines, ''].join('\n');
	try {
		appendFileSync(summaryPath, `${text}\n`);
	} catch {
		// ignored on purpose: see above
	}
};

const refuse = (lines) => {
	console.error(lines.join('\n'));
	process.exit(1);
};

const head = argumentValue('--head');
const requestedBefore = argumentValue('--before');
if (!head || !requestedBefore) {
	refuse([
		'WHAT: openapi-contract.mjs needs --before and --head.',
		'WHY: without both commits there is no previous copy of the document to compare.',
		'HOW: node .github/scripts/openapi-contract.mjs --before <sha> --head <sha>',
	]);
}

let before = requestedBefore;
if (ALL_ZERO.test(before) || !commitExists(before)) {
	console.log(`The before commit ${before} is new or not available here: comparing with ${MAIN_REF} instead.`);
	before = MAIN_REF;
	if (!commitExists(before)) {
		refuse([
			`WHAT: ${MAIN_REF} is not available to compare with.`,
			'WHY: the push has no usable before commit, so there is no previous copy of the document.',
			`HOW: git fetch origin main, then push again.`,
		]);
	}
}

const previous = documentAt(before);
if (previous === undefined) {
	console.log(`Skip: ${DOCUMENT_PATH} does not exist at ${before} yet, so there is nothing to compare.`);
	process.exit(0);
}
const pushed = documentAt(head);
if (pushed === undefined) {
	refuse([
		`WHAT: ${DOCUMENT_PATH} is missing at ${head}.`,
		'WHY: the committed document is the contract; deleting it hides every change from consumers.',
		`HOW: restore the file, or regenerate it with the backend's document generation.`,
	]);
}

const oasdiff = process.env.OASDIFF_BIN || 'oasdiff';
const work = mkdtempSync(join(tmpdir(), 'openapi-contract-'));
let comparison;
try {
	const oldPath = join(work, 'old.json');
	const newPath = join(work, 'new.json');
	writeFileSync(oldPath, previous);
	writeFileSync(newPath, pushed);
	comparison = spawnSync(oasdiff, ['breaking', oldPath, newPath, '--fail-on', 'ERR', '--severity-levels', SEVERITY_LEVELS], { encoding: 'utf8' });
} finally {
	rmSync(work, { recursive: true, force: true });
}

if (comparison.error) {
	const inCi = process.env.CI === 'true';
	const lines = [
		`WHAT: oasdiff could not be run (${oasdiff}): ${comparison.error.message}`,
		'WHY: without it the contract between the previous and the pushed document is not checked.',
		'HOW: install oasdiff (https://github.com/oasdiff/oasdiff#install) or point OASDIFF_BIN at it.',
	];
	if (inCi) {
		refuse(lines);
	}
	console.error(`WARNING: the API contract was NOT checked. ${lines.join(' ')}`);
	process.exit(0);
}

process.stdout.write(comparison.stdout);
process.stderr.write(comparison.stderr);

if (comparison.status === 0) {
	console.log(`The API document at ${head} has no breaking change against ${before}.`);
	process.exit(0);
}
if (comparison.status !== 1) {
	refuse([
		`WHAT: oasdiff failed with exit ${comparison.status}.`,
		'WHY: a failed comparison is not a pass; the contract stays unchecked.',
		'HOW: read its output above, fix the document or the oasdiff installation, and push again.',
	]);
}

const reasons = trailerReasonsBetween(before, head);
if (reasons.length > 0) {
	writeJobSummary('API contract: breaking change let through by trailer', comparison.stdout, reasons);
	console.log('The pushed document breaks the API against the previous one, and a pushed commit says why:');
	for (const reason of reasons) {
		console.log(`  ${TRAILER_KEY}: ${reason}`);
	}
	process.exit(0);
}

writeJobSummary('API contract: breaking change refused', comparison.stdout, []);
refuse([
	`WHAT: the pushed document breaks the API of ${before}, see the changes above.`,
	'WHY: clients built on the previous document would stop working, and no pushed commit says the break is deliberate.',
	`HOW: undo the break, or, if it is deliberate, add the trailer "${TRAILER_KEY}: <reason>" to a commit of this push.`,
]);
