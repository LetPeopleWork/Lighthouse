import { strict as assert } from 'node:assert';
import { spawnSync } from 'node:child_process';
import { chmod, existsSync } from 'node:fs';
import { mkdir, mkdtemp, readFile, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { afterEach, describe, test } from 'node:test';

const SCRIPT = resolve(import.meta.dirname, 'openapi-contract.mjs');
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
		const { CI, GITHUB_ACTIONS, ...env } = process.env;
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
		assert.deepEqual(args.slice(3), ['--fail-on', 'ERR'], 'WHAT: oasdiff must fail on ERR only');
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
