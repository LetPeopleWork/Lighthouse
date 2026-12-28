// Shows which jobs and steps of the verify workflows run for one value of LIGHTHOUSE_TEST_TIMINGS.
// Usage: node Scripts/examine/ci-test-timings-switch-show.mjs <value|unset>
import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { runInNewContext } from 'node:vm';

import { structuralLines } from '../../.github/scripts/scanned-yaml-files.mjs';

const value = process.argv[2];
if (value === undefined) {
	console.error('No value given, so there is nothing to show. Name the value the variable has, for example off, or unset.');
	process.exit(2);
}

// GitHub compares strings without regard to case, and reads an unset variable as empty.
const context = {
	vars: {
		LIGHTHOUSE_TEST_TIMINGS: value === 'unset' ? '' : value.toLowerCase(),
		LIGHTHOUSE_TIME_BUDGET: '',
	},
	inputs: { backend: 'true', frontend: 'true' },
	github: { ref: 'refs/heads/main' },
	always: () => true,
	failure: () => false,
	cancelled: () => false,
};
const evaluate = (expression) =>
	runInNewContext(expression.replace(/^\$\{\{(.*)\}\}$/, '$1'), context);
const verdict = (condition) => (condition === '' || evaluate(condition) ? 'runs   ' : 'skipped');

// The value of a key that stands at exactly this column, a leading "- " counted as part of it.
function valueAt(block, column, key) {
	const pattern = new RegExp(`^(?=[ -]{${column}}\\w)[ -]+${key}:(.*)$`);
	const found = block.map((text) => pattern.exec(text)).find((match) => match !== null);
	return found ? found[1].replace(/\s+#.*$/, '').trim() : '';
}

console.log(`LIGHTHOUSE_TEST_TIMINGS: ${value}`);
console.log('Assumed: a green push to main that changed backend and frontend.');
console.log('Only a real run asks GitHub itself.');

for (const name of ['ci_backend.yml', 'ci_frontend.yml', 'ci_checks.yml']) {
	const content = readFileSync(resolve(import.meta.dirname, '../../.github/workflows', name), 'utf8');
	const lines = structuralLines(content).map((line) => line.text);
	const body = lines.slice(lines.indexOf('jobs:') + 1).filter((text) => !text.trim().startsWith('#'));
	const starts = body.flatMap((text, i) =>
		/^( {2}[\w-]+:\s*$| {4}(?: {2})?- (?:name|uses|run):)/.test(text) ? [i] : [],
	);

	console.log(`\n${name}`);
	let jobCondition = '';
	for (const [index, start] of starts.entries()) {
		const block = body.slice(start, starts[index + 1]);
		const isJob = !block[0].trim().startsWith('-');
		const column = isJob ? 4 : block[0].indexOf('-') + 2;
		const condition = valueAt(block, column, 'if');
		if (isJob) jobCondition = condition;
		const label = valueAt(block, column, 'name') || valueAt(block, column, 'uses') || block[0].trim().replace(/:$/, '');
		const runs = [jobCondition, condition].map(verdict).includes('skipped') ? 'skipped' : 'runs   ';
		console.log(`  ${runs}  ${isJob ? 'job ' : '  step'}  ${label}`);
	}
	for (const text of lines) {
		const limit = /^\s+LIGHTHOUSE_TIME_BUDGET:\s*(.+)$/.exec(text);
		if (limit) console.log(`  Limit per frontend test: ${evaluate(limit[1]) || 'on, a slow test fails'}`);
	}
}
