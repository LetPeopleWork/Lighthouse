import { strict as assert } from 'node:assert';
import { spawnSync } from 'node:child_process';
import { chmodSync, existsSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';
import test from 'node:test';
import { checkScannedYamlFiles, indentOf } from './scanned-yaml-files.mjs';

const REPO_ROOT = resolve(import.meta.dirname, '../..');
const ACTION = '.github/actions/build-backend/action.yml';
const WHOLE_SOLUTION = './Lighthouse.Backend';
const SHIPPED_ONLY = './Lighthouse.Backend/Lighthouse.Shipped.slnf';

const isContent = (line) => line.trim() !== '' && !line.trim().startsWith('#');

// The value of a key in a step: the rest of its line, or the indented lines below it.
function valueOf(step, key) {
	const lines = step.split('\n');
	const at = lines.findIndex((line) => new RegExp(`^[ -]*${key}:`).test(line));
	if (at === -1) return '';
	const inline = lines[at].replace(/^[^:]*:\s*/, '');
	if (inline !== '' && inline !== '|') return inline.replace(/^(["'])(.*)\1$/, '$2');
	const end = lines.findIndex((line, i) => i > at && line.trim() !== '' && indentOf(line) <= indentOf(lines[at]));
	return lines.slice(at + 1, end === -1 ? undefined : end).join('\n');
}

const stepsOf = (content) => content.split(/^(?= *- (?:name|uses):)/m).slice(1);

function fill(text, values) {
	return text.replace(/\$\{\{\s*(.*?)\s*\}\}/g, (_, name) => {
		if (!values.has(name)) throw new Error(`${ACTION} uses \${{ ${name} }}, which this check cannot fill in.`);
		return values.get(name);
	});
}

function runs(condition, publish) {
	if (condition === '') return true;
	const match = /^(?:\$\{\{ *)?inputs\.publish (==|!=) '([^']*)'(?: *\}\})?$/.exec(condition);
	if (match === null) throw new Error(`${ACTION} has the condition "${condition}", which this check cannot read.`);
	return (publish === match[2]) === (match[1] === '==');
}

// Runs the action's own shell steps with a dotnet that only writes down how it was called.
function buildBackend(publish) {
	const folder = mkdtempSync(join(tmpdir(), 'build-backend-'));
	const calls = join(folder, 'calls');
	const output = join(folder, 'output');
	try {
		writeFileSync(calls, '');
		writeFileSync(output, '');
		writeFileSync(join(folder, 'dotnet'), `#!/bin/sh\necho "$*" >> '${calls}'\n`);
		chmodSync(join(folder, 'dotnet'), 0o755);

		const outputs = [];
		let failure = '';
		for (const step of stepsOf(readFileSync(join(REPO_ROOT, ACTION), 'utf8'))) {
			const script = valueOf(step, 'run');
			if (script === '' || !runs(valueOf(step, 'if'), publish)) continue;
			const values = new Map([
				['inputs.publish', publish],
				['inputs.fileversion', '1.2.3.4'],
				...outputs,
			]);
			const env = [...valueOf(step, 'env').matchAll(/^\s*(\w+): (.*)$/gm)];
			const result = spawnSync('bash', ['-eo', 'pipefail', '-c', fill(script, values)], {
				cwd: folder,
				encoding: 'utf8',
				env: {
					PATH: `${folder}:${process.env.PATH}`,
					GITHUB_OUTPUT: output,
					...Object.fromEntries(env.map(([, name, value]) => [name, fill(value, values)])),
				},
			});
			if (result.status !== 0) {
				failure = result.stdout + result.stderr;
				break;
			}
			for (const [, name, value] of readFileSync(output, 'utf8').matchAll(/^(\w+)=(.*)$/gm)) {
				outputs.push([`steps.${valueOf(step, 'id')}.outputs.${name}`, value]);
			}
			writeFileSync(output, '');
		}

		const commands = readFileSync(calls, 'utf8').split('\n').filter(Boolean);
		const named = (verb) => commands.filter((command) => command.startsWith(`${verb} `));
		return {
			commands,
			failure,
			built: ['restore', 'build'].flatMap((verb) => named(verb).map((command) => `${verb} ${command.split(' ').at(-1)}`)),
			published: named('publish').map((command) => / -o \.\/artifacts\/publish\/(\S+)/.exec(command)[1]),
		};
	} finally {
		rmSync(folder, { recursive: true });
	}
}

const restoreAndBuild = (solution) => [`restore ${solution}`, `build ${solution}`];

const jobs = await checkScannedYamlFiles(REPO_ROOT, (file, content) => {
	if (file === ACTION) return [];
	const text = content.split(/\r?\n/).filter(isContent).join('\n');
	const call = stepsOf(text).find((step) => /uses: \.\/\.github\/actions\/build-backend\s*$/m.test(step));
	const used = [...new Set([...text.matchAll(/artifacts\/publish\/([\w-]+)/g)].map((match) => match[1]))];
	if (call === undefined && used.length === 0) return [];
	return [{ file, used, ...(call ? buildBackend(valueOf(call, 'publish')) : { built: [], published: [] }) }];
});

test('each job publishes exactly the targets it uses', () => {
	const targets = (key) => Object.fromEntries(jobs.map((job) => [job.file, job[key].toSorted()]));

	assert.deepEqual(
		targets('published'),
		targets('used'),
		`WHAT: a job publishes other targets than it uses. WHY: an unused one costs build time, a missing one breaks the package. HOW: name in "publish" exactly the targets the job takes from artifacts/publish.`,
	);
});

test('jobs that ship the app build the shipped projects only, the others the whole solution', () => {
	assert.deepEqual(
		Object.fromEntries(jobs.map((job) => [job.file, job.failure || job.built])),
		{
			'.github/actions/package-app/action.yml': restoreAndBuild(SHIPPED_ONLY),
			'.github/workflows/ci_backend.yml': restoreAndBuild(WHOLE_SOLUTION),
			'.github/workflows/ci_package-macos-standalone.yml': restoreAndBuild(SHIPPED_ONLY),
			'.github/workflows/ci_sonar_gates.yml': restoreAndBuild(WHOLE_SOLUTION),
		},
		'WHAT: a job builds the wrong projects. WHY: packaging needs no test project, but the tests and the Sonar analysis do. The app takes its migrations from the build. HOW: only a job that ships the app passes "publish".',
	);
});

test('the shipped projects are the app and its migrations, without the tests', () => {
	const path = join(REPO_ROOT, SHIPPED_ONLY);
	assert.ok(existsSync(path), `WHAT: ${SHIPPED_ONLY} is missing. WHY: packaging builds it. HOW: restore it with the app and its migrations.`);

	const { solution } = JSON.parse(readFileSync(path, 'utf8'));

	assert.deepEqual(solution.projects.toSorted(), [
		'Lighthouse.Backend\\Lighthouse.Backend.csproj',
		'Lighthouse.Migrations.Postgres\\Lighthouse.Migrations.Postgres.csproj',
		'Lighthouse.Migrations.Sqlite\\Lighthouse.Migrations.Sqlite.csproj',
	]);
});

test('an unknown target is named and stops the action before anything is built', () => {
	const { commands, failure } = buildBackend('win-x64 linux-x46');

	assert.deepEqual(commands, []);
	assert.match(failure, /linux-x46/);
});
