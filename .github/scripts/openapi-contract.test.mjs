import { strict as assert } from 'node:assert';
import { spawnSync } from 'node:child_process';
import { chmod, existsSync, readFileSync } from 'node:fs';
import { mkdir, mkdtemp, readFile, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { afterEach, describe, test } from 'node:test';

const SCRIPT = resolve(import.meta.dirname, 'openapi-contract.mjs');
const SEVERITY_LEVELS = resolve(import.meta.dirname, '..', 'openapi-severity-levels.txt');
const DOCUMENT_PATH = 'Lighthouse.Backend/openapi/v1.json';
const TRAILER_KEY = 'API-Breaking-Change';
const ZERO_SHA = '0'.repeat(40);

const NAME_PROPERTY = { name: { type: 'string' } };
const ID_PROPERTY = { id: { type: 'integer' } };

// A document of one response type; the properties given are the ones the server writes.
const documentWith = (properties) =>
	`${JSON.stringify(
		{
			openapi: '3.0.1',
			info: { title: 'Lighthouse', version: 'v1' },
			paths: {},
			components: { schemas: { Thing: { type: 'object', properties } } },
		},
		null,
		2,
	)}\n`;

const WITH_NAME = documentWith({ ...ID_PROPERTY, ...NAME_PROPERTY });
const WITHOUT_NAME = documentWith({ ...ID_PROPERTY });
const WITH_EXTRA_PROPERTY = documentWith({
	...ID_PROPERTY,
	...NAME_PROPERTY,
	colour: { type: 'string' },
});

const REMOVED_PROPERTY_LINE = "removed the response property 'name' of Thing";

// Stands in for oasdiff: classifying a break is oasdiff's job, so the stub only reports an
// error when the new document lacks a property the old one has, and records what it was given.
const STUB_SOURCE = `#!/usr/bin/env node
import { appendFileSync, readFileSync } from 'node:fs';

const args = process.argv.slice(2);
const [, oldPath, newPath] = args;
const oldDocument = readFileSync(oldPath, 'utf8');
const newDocument = readFileSync(newPath, 'utf8');
appendFileSync(process.env.OASDIFF_STUB_LOG, \`\${JSON.stringify({ args, oldDocument, newDocument })}\\n\`);

const propertiesOf = (text) => Object.keys(JSON.parse(text).components.schemas.Thing.properties);
const removed = propertiesOf(oldDocument).filter((name) => !propertiesOf(newDocument).includes(name));
for (const name of removed) {
	console.log(\`error\\t[response-property-removed] removed the response property '\${name}' of Thing\`);
}
process.exit(removed.length > 0 ? 1 : 0);
`;

const roots = [];
afterEach(async () => {
	await Promise.all(roots.splice(0).map((root) => rm(root, { recursive: true, force: true })));
});

const git = (cwd, ...args) => {
	const result = spawnSync('git', args, {
		cwd,
		encoding: 'utf8',
		env: {
			...process.env,
			GIT_AUTHOR_NAME: 'Test',
			GIT_AUTHOR_EMAIL: 'test@example.com',
			GIT_COMMITTER_NAME: 'Test',
			GIT_COMMITTER_EMAIL: 'test@example.com',
		},
	});
	assert.equal(result.status, 0, `git ${args.join(' ')} failed: ${result.stderr}`);
	return result.stdout.trim();
};

// A temporary repository whose history is told in plain steps; each commit returns its SHA.
class PushedHistory {
	constructor(root) {
		this.root = root;
	}

	static async create() {
		const root = await mkdtemp(join(tmpdir(), 'openapi-contract-'));
		roots.push(root);
		git(root, 'init', '--quiet', '--initial-branch=main');
		const stubPath = join(root, '..', `${root.split('/').pop()}-oasdiff-stub.mjs`);
		await writeFile(stubPath, STUB_SOURCE);
		await new Promise((done, fail) => chmod(stubPath, 0o755, (err) => (err ? fail(err) : done())));
		roots.push(stubPath);
		const history = new PushedHistory(root);
		history.stubPath = stubPath;
		history.stubLog = `${stubPath}.log`;
		roots.push(history.stubLog);
		return history;
	}

	async commit(message, { document, otherFile } = {}) {
		if (document !== undefined) {
			const target = join(this.root, DOCUMENT_PATH);
			await mkdir(dirname(target), { recursive: true });
			await writeFile(target, document);
			git(this.root, 'add', DOCUMENT_PATH);
		}
		if (otherFile !== undefined) {
			await writeFile(join(this.root, otherFile), `${message}\n`);
			git(this.root, 'add', otherFile);
		}
		git(this.root, 'commit', '--quiet', '--allow-empty', ...message.flatMap((paragraph) => ['-m', paragraph]));
		return git(this.root, 'rev-parse', 'HEAD');
	}

	markAsRemoteMain(sha) {
		git(this.root, 'update-ref', 'refs/remotes/origin/main', sha);
	}

	// The script as the pre-push hook and CI call it: in the repository, with oasdiff injected.
	runContract({ before, head, inCi = false, oasdiffPath = this.stubPath }) {
		assert.ok(
			existsSync(SCRIPT),
			'WHAT: the contract script does not exist. WHY: a pushed contract break would reach main unseen. HOW: create .github/scripts/openapi-contract.mjs.',
		);
		// The made-up breaks stay off the summary page of the CI run, where they would look like real ones.
		const { CI, GITHUB_ACTIONS, GITHUB_STEP_SUMMARY, ...env } = process.env;
		const result = spawnSync(process.execPath, [SCRIPT, '--before', before, '--head', head], {
			cwd: this.root,
			encoding: 'utf8',
			env: {
				...env,
				...(inCi ? { CI: 'true', GITHUB_ACTIONS: 'true' } : {}),
				OASDIFF_BIN: oasdiffPath,
				OASDIFF_STUB_LOG: this.stubLog,
			},
		});
		return { status: result.status, output: `${result.stdout}${result.stderr}` };
	}

	async oasdiffCalls() {
		if (!existsSync(this.stubLog)) {
			return [];
		}
		const text = await readFile(this.stubLog, 'utf8');
		return text
			.split('\n')
			.filter((line) => line.length > 0)
			.map((line) => JSON.parse(line));
	}
}

// A history of two pushed states: the previous copy of the document, then the pushed copy.
const pushOf = async ({ previous, pushed, pushedMessage = ['change the document'] }) => {
	const history = await PushedHistory.create();
	const before = await history.commit(['previous main'], { document: previous });
	const head = await history.commit(pushedMessage, { document: pushed });
	return { history, before, head };
};

// Lines the script wrote itself: not oasdiff's report lines (the stub's lines start with "error")
// and not the line that names the trailer to add.
const reasonLines = (output) =>
	output
		.split('\n')
		.map((line) => line.trim())
		.filter((line) => line.length > 0 && !line.startsWith('error') && !line.includes(TRAILER_KEY));

const assertRefused = (outcome, expectation) => {
	assert.equal(
		outcome.status,
		1,
		`WHAT: ${expectation} exited ${outcome.status}, not 1. WHY: the push would be let through. HOW: exit 1. Output: ${outcome.output}`,
	);
};

const assertAccepted = (outcome, expectation) => {
	assert.equal(
		outcome.status,
		0,
		`WHAT: ${expectation} exited ${outcome.status}, not 0. WHY: a valid push would be blocked. HOW: exit 0. Output: ${outcome.output}`,
	);
};

describe('A pushed change to the API document', () => {
	test('is refused with the break, the reason and the way out when it removes a response property and carries no trailer', async () => {
		const { history, before, head } = await pushOf({ previous: WITH_NAME, pushed: WITHOUT_NAME });

		const outcome = history.runContract({ before, head });

		assertRefused(outcome, 'a removed response property without a trailer');
		assert.ok(outcome.output.includes(REMOVED_PROPERTY_LINE), `WHAT: the break is not named. Output: ${outcome.output}`);
		assert.ok(outcome.output.includes(TRAILER_KEY), `HOW: the trailer to add is not named. Output: ${outcome.output}`);
		assert.ok(
			reasonLines(outcome.output).length > 0,
			`WHY: the script prints no line of its own giving the reason, only oasdiff output and the trailer name. Output: ${outcome.output}`,
		);
	});

	test('compares the previous copy of the document with the pushed copy using oasdiff breaking with fail-on ERR', async () => {
		const { history, before, head } = await pushOf({ previous: WITH_NAME, pushed: WITH_EXTRA_PROPERTY });

		history.runContract({ before, head });

		const calls = await history.oasdiffCalls();
		assert.equal(calls.length, 1, 'WHAT: oasdiff must run once for one pushed range');
		const [{ args, oldDocument, newDocument }] = calls;
		assert.equal(args[0], 'breaking', 'WHAT: oasdiff must be asked for breaking changes');
		assert.deepEqual(
			args.slice(3),
			['--fail-on', 'ERR', '--severity-levels', SEVERITY_LEVELS],
			'WHAT: oasdiff must fail on ERR only, with the committed severity levels',
		);
		assert.equal(oldDocument, WITH_NAME, 'WHAT: the old side must be the document at the before commit');
		assert.equal(newDocument, WITH_EXTRA_PROPERTY, 'WHAT: the new side must be the document at the head commit');
	});

	test('is let through with the break printed when one pushed commit carries the trailer with a reason', async () => {
		const history = await PushedHistory.create();
		const before = await history.commit(['previous main'], { document: WITH_NAME });
		await history.commit(['reshape the response', `${TRAILER_KEY}: the name moved into the title`], {
			document: WITHOUT_NAME,
		});
		const head = await history.commit(['tidy up'], { otherFile: 'notes.txt' });

		const outcome = history.runContract({ before, head });

		assertAccepted(outcome, 'a break with the trailer on a pushed commit');
		assert.ok(outcome.output.includes(REMOVED_PROPERTY_LINE), `WHAT: the let-through break is not printed. Output: ${outcome.output}`);
		assert.ok(
			outcome.output.includes('the name moved into the title'),
			`WHAT: the reason of the trailer is not printed. Output: ${outcome.output}`,
		);
	});

	test('is refused when the trailer sits on the commit already on main before the push', async () => {
		const history = await PushedHistory.create();
		const before = await history.commit(['previous main', `${TRAILER_KEY}: an earlier, already accepted break`], {
			document: WITH_NAME,
		});
		const head = await history.commit(['remove the name'], { document: WITHOUT_NAME });

		const outcome = history.runContract({ before, head });

		assertRefused(outcome, 'a break whose only trailer belongs to the before commit');
	});

	test('is refused when the trailer is present with an empty value', async () => {
		const { history, before, head } = await pushOf({
			previous: WITH_NAME,
			pushed: WITHOUT_NAME,
			pushedMessage: ['remove the name', `${TRAILER_KEY}:`],
		});

		const outcome = history.runContract({ before, head });

		assertRefused(outcome, 'a break with an empty trailer value');
		assert.ok(outcome.output.includes(REMOVED_PROPERTY_LINE), `WHAT: the break is not named. Output: ${outcome.output}`);
	});

	test('passes without a break when it only adds a property', async () => {
		const { history, before, head } = await pushOf({ previous: WITH_NAME, pushed: WITH_EXTRA_PROPERTY });

		const outcome = history.runContract({ before, head });

		assertAccepted(outcome, 'an additive change');
		assert.ok(!outcome.output.includes(REMOVED_PROPERTY_LINE), `WHAT: an additive change is reported as a break. Output: ${outcome.output}`);
	});

	test('is not compared when the before commit has no document yet and the skip is stated', async () => {
		const { history, before, head } = await pushOf({ previous: undefined, pushed: WITH_NAME });

		const outcome = history.runContract({ before, head });

		assertAccepted(outcome, 'the first push of the document');
		assert.match(outcome.output, /skip/i, `WHAT: the skipped comparison is not stated. Output: ${outcome.output}`);
		assert.equal((await history.oasdiffCalls()).length, 0, 'WHAT: nothing may be compared when there is no previous copy');
	});

	for (const [name, beforeSha] of [
		['an all-zero before commit of a new branch', ZERO_SHA],
		['a before commit that cannot be fetched', 'f'.repeat(40)],
	]) {
		test(`is compared with main and says so when the push has ${name}`, async () => {
			const history = await PushedHistory.create();
			const main = await history.commit(['previous main'], { document: WITH_NAME });
			history.markAsRemoteMain(main);
			const head = await history.commit(['remove the name'], { document: WITHOUT_NAME });

			const outcome = history.runContract({ before: beforeSha, head });

			assertRefused(outcome, `a break against main for ${name}`);
			assert.ok(outcome.output.includes('origin/main'), `WHAT: the comparison with origin/main is not stated. Output: ${outcome.output}`);
			assert.ok(outcome.output.includes(REMOVED_PROPERTY_LINE), `WHAT: the break against main is not named. Output: ${outcome.output}`);
		});
	}

	test('is refused in CI when oasdiff is not installed, even for an additive change', async () => {
		const { history, before, head } = await pushOf({ previous: WITH_NAME, pushed: WITH_EXTRA_PROPERTY });

		const outcome = history.runContract({
			before,
			head,
			inCi: true,
			oasdiffPath: join(history.root, 'no-such-oasdiff'),
		});

		assertRefused(outcome, 'a run in CI without oasdiff');
		assert.match(outcome.output, /oasdiff/i, `WHAT: the missing tool is not named. Output: ${outcome.output}`);
	});
});

const WORKFLOWS = resolve(import.meta.dirname, '../workflows');
const CHECKS_WORKFLOW = 'ci_checks.yml';

const workflowLines = (name) => {
	const path = join(WORKFLOWS, name);
	assert.ok(
		existsSync(path),
		`WHAT: .github/workflows/${name} does not exist. WHY: the contract check and the audits have no parallel home. HOW: create it.`,
	);
	return readFileSync(path, 'utf8')
		.split('\n')
		.filter((line) => !line.trimStart().startsWith('#'));
};

// The jobs of the top-level workflow: for each, the workflow it calls and the jobs it needs.
// Only these two keys are read; the conditions of a job are left alone.
const jobsOf = (lines) => {
	const jobs = new Map();
	let current;
	let inJobs = false;
	let collectingNeeds = false;
	for (const line of lines) {
		if (/^jobs:\s*$/.test(line)) {
			inJobs = true;
			continue;
		}
		if (!inJobs) {
			continue;
		}
		const header = /^ {2}([A-Za-z0-9_-]+):\s*$/.exec(line);
		if (header) {
			current = { uses: undefined, needs: [] };
			jobs.set(header[1], current);
			collectingNeeds = false;
			continue;
		}
		if (!current) {
			continue;
		}
		const uses = /^ {4}uses:\s*(\S+)/.exec(line);
		if (uses) {
			current.uses = uses[1];
		}
		const needs = /^ {4}needs:\s*(.*)$/.exec(line);
		if (needs) {
			current.needs = needs[1].replace(/[[\]]/g, '').split(',').map((name) => name.trim()).filter(Boolean);
			collectingNeeds = needs[1].trim() === '';
			continue;
		}
		const item = /^ {6}-\s*(\S+)/.exec(line);
		if (collectingNeeds && item) {
			current.needs.push(item[1]);
			continue;
		}
		if (/^ {4}\S/.test(line)) {
			collectingNeeds = false;
		}
	}
	return jobs;
};

const checksJobOf = (jobs) => {
	const found = [...jobs].find(([, job]) => job.uses === `./.github/workflows/${CHECKS_WORKFLOW}`);
	assert.ok(
		found,
		`WHAT: ci.yml has no job calling ${CHECKS_WORKFLOW}. WHY: the checks would never run on a push. HOW: add the job to ci.yml.`,
	);
	return found;
};

describe('The contract check and the dependency audits run in a workflow beside the backend build', () => {
	test('start in parallel with the builds, needing only the change detection', () => {
		const [, job] = checksJobOf(jobsOf(workflowLines('ci.yml')));

		assert.deepEqual(job.needs, ['changes'], 'WHAT: the checks job must need exactly the changes job, so it does not wait behind Sonar');
	});

	test('hold the contract script and both dependency audits', () => {
		const text = workflowLines(CHECKS_WORKFLOW).join('\n');

		assert.ok(text.includes('openapi-contract.mjs'), 'WHAT: the checks workflow does not run the contract script');
		assert.ok(text.includes('pnpm audit --audit-level=low --prod'), 'WHAT: the checks workflow does not run the frontend audit');
		assert.match(
			text,
			/dotnet list .*package --vulnerable --include-transitive/,
			'WHAT: the checks workflow does not run the backend audit',
		);
	});

	test('are no longer run by the backend build', () => {
		const text = workflowLines('ci_backend.yml').join('\n');

		assert.ok(!text.includes('openapi-contract.mjs'), 'WHAT: the backend build still runs the contract script. HOW: remove the step; the checks workflow owns it');
	});

	test('are no longer run by the Sonar gates', () => {
		const text = workflowLines('ci_sonar_gates.yml').join('\n');

		assert.ok(!text.includes('pnpm audit'), 'WHAT: the Sonar gates still run the frontend audit');
		assert.ok(!/package --vulnerable/.test(text), 'WHAT: the Sonar gates still run the backend audit');
	});

	test('hold back every packaging job that waits for the Sonar gates', () => {
		const jobs = jobsOf(workflowLines('ci.yml'));
		const [checksName] = checksJobOf(jobs);
		const waitingForSonar = [...jobs].filter(([, job]) => job.needs.includes('sonar-gates'));

		assert.ok(waitingForSonar.length > 0, 'WHAT: no job in ci.yml waits for the Sonar gates, so the rule has nothing to check');
		const without = waitingForSonar.filter(([, job]) => !job.needs.includes(checksName)).map(([name]) => name);
		assert.deepEqual(without, [], `WHAT: jobs that wait for Sonar but not for the checks: ${without.join(', ')}. WHY: a refused contract would still be packaged and released. HOW: add the checks job to their needs.`);
	});

	test('leave every packaging job that waits for the Sonar gates waiting for the tests too', () => {
		const jobs = jobsOf(workflowLines('ci.yml'));
		const verifyJobs = ['frontend', 'backend'];
		const without = [...jobs]
			.filter(([, job]) => job.needs.includes('sonar-gates'))
			.filter(([, job]) => !verifyJobs.every((name) => job.needs.includes(name)))
			.map(([name]) => name);

		assert.deepEqual(without, [], `WHAT: jobs that wait for Sonar but not for the frontend and backend tests: ${without.join(', ')}. WHY: Sonar runs beside the tests, so it can be green while they fail. HOW: add frontend and backend to their needs.`);
	});
});

// Swashbuckle closes almost every answer object (additionalProperties: false), so oasdiff would
// count each new answer field as breaking; Lighthouse adds answer fields in minor releases.
test('the committed severity levels count a new answer field as info, and nothing else', () => {
	const lines = readFileSync(SEVERITY_LEVELS, 'utf8').trim().split('\n');
	assert.deepEqual(
		lines,
		['response-optional-property-added INFO', 'response-required-property-added INFO'],
		'WHAT: only the two "answer field added" checks may be lowered; any other line would let a real break through',
	);
});


describe('The standalone packages wait for every verification of the build', () => {
	// The packaging jobs park at the release-approval gate. A verification they do not need can fail after them and
	// then cannot be re-run, because GitHub re-runs a failed job only while a job after it is still waiting.
	test('need the Docker image and the authentication check, like the SQLite and Postgres checks', () => {
		const jobs = jobsOf(workflowLines('ci.yml'));
		const standalone = [...jobs].filter(([name]) => /^package-.*-standalone$/.test(name));

		assert.equal(standalone.length, 3, 'WHAT: ci.yml should have the Linux, Windows and macOS standalone packaging jobs');
		const missing = standalone
			.flatMap(([name, job]) => ['verifysqlite', 'verifypostgres', 'verifyauth', 'docker'].filter((need) => !job.needs.includes(need)).map((need) => `${name} lacks ${need}`));
		assert.deepEqual(missing, [], `WHAT: ${missing.join('; ')}. WHY: a failed verification could not be re-run once the packages wait at the release gate. HOW: add it to the job's needs.`);
	});
});

test('the pre-push hook blocks a push that changes the document when oasdiff is not installed', async () => {
	const { history, before, head } = await pushOf({ previous: WITH_NAME, pushed: WITH_EXTRA_PROPERTY });
	const { OASDIFF_BIN, ...env } = process.env;

	const push = spawnSync('bash', [resolve(import.meta.dirname, '..', '..', '.githooks', 'pre-push')], {
		cwd: history.root,
		encoding: 'utf8',
		input: `refs/heads/main ${head} refs/heads/main ${before}\n`,
		env: { ...env, HOME: history.root, PATH: '/usr/bin:/bin' },
	});

	assert.equal(push.status, 1, `WHAT: the hook let the push through. WHY: the break then shows only in CI, on main. HOW: block it. Output: ${push.stderr}`);
	assert.match(push.stderr, /Push blocked: it changes .*oasdiff.*not installed/);
});
