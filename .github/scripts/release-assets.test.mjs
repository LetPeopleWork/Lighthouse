import { strict as assert } from 'node:assert';
import { existsSync } from 'node:fs';
import { readFile } from 'node:fs/promises';
import { join, resolve } from 'node:path';
import test from 'node:test';

const REPO_ROOT = resolve(import.meta.dirname, '../..');
const RELEASE_WORKFLOW = '.github/workflows/ci_release.yml';
const API_DOCUMENT = 'Lighthouse.Backend/openapi/v1.json';
const RELEASE_ASSET = 'openapi.json';

// A step starts at a line of the form `      - ` (six spaces and a dash) inside the release job.
function releaseSteps(workflowText) {
	const steps = [];
	for (const line of workflowText.split(/\r?\n/)) {
		if (/^ {6}- /.test(line)) {
			steps.push([]);
		}
		steps.at(-1)?.push(line);
	}
	return steps.map((lines, index) => ({ index, lines }));
}

// `cp [-flags] source destination` on any line of the step; the destination is read by file name.
function copiesOf(step) {
	const copies = [];
	for (const line of step.lines) {
		const match = /\bcp\s+(?:-\S+\s+)*(\S+)\s+(\S+)/.exec(line.replace(/\s+#.*$/, ''));
		if (match) {
			copies.push({ source: match[1], destination: match[2] });
		}
	}
	return copies;
}

function copyThatProduces(steps, assetName) {
	for (const step of steps) {
		const copy = copiesOf(step).find(
			(candidate) => candidate.destination.split('/').at(-1) === assetName,
		);
		if (copy) {
			return { step, ...copy };
		}
	}
	return undefined;
}

function releaseActionStep(steps) {
	return steps.find((step) => step.lines.some((line) => /uses:\s*ncipollo\/release-action@/.test(line)));
}

function assetsOf(step) {
	const line = step.lines.find((candidate) => /^\s+artifacts:/.test(candidate));
	if (!line) {
		return [];
	}
	const value = line.replace(/^\s+artifacts:\s*/, '').replace(/\s+#.*$/, '').replace(/^["']|["']$/g, '');
	return value.split(',').map((name) => name.trim());
}

async function readReleaseSteps() {
	return releaseSteps(await readFile(join(REPO_ROOT, RELEASE_WORKFLOW), 'utf8'));
}

test('a release copies the committed API document into the release folder as openapi.json', async () => {
	const steps = await readReleaseSteps();

	const copy = copyThatProduces(steps, RELEASE_ASSET);

	assert.ok(
		copy,
		`WHAT: no step of ${RELEASE_WORKFLOW} copies a file to ${RELEASE_ASSET}. WHY: the release page cannot carry a file nobody puts in place. HOW: add a step that copies ${API_DOCUMENT} to ${RELEASE_ASSET}.`,
	);
	assert.equal(
		copy.source,
		API_DOCUMENT,
		`WHAT: ${RELEASE_ASSET} is copied from ${copy.source}, expected ${API_DOCUMENT}. WHY: the release must carry the committed baseline CI checks. HOW: copy the committed document.`,
	);
	assert.ok(
		existsSync(join(REPO_ROOT, copy.source)),
		`WHAT: ${copy.source} is not in the repository. WHY: the copy step would fail and the release would stop. HOW: commit the document at that path.`,
	);
});

test('a release lists openapi.json among the files attached to the release page', async () => {
	const steps = await readReleaseSteps();
	const release = releaseActionStep(steps);
	assert.ok(release, `WHAT: ${RELEASE_WORKFLOW} has no release action step. WHY: nothing would be published. HOW: restore the release step.`);

	const assets = assetsOf(release);

	assert.ok(
		assets.includes(RELEASE_ASSET),
		`WHAT: the attached files [${assets.join(', ')}] lack ${RELEASE_ASSET}. WHY: the release page would not carry the API document. HOW: append ${RELEASE_ASSET} to the artifacts list.`,
	);
});

test('a release puts openapi.json in place before the release page is published', async () => {
	const steps = await readReleaseSteps();
	const release = releaseActionStep(steps);
	assert.ok(release, `WHAT: ${RELEASE_WORKFLOW} has no release action step. WHY: nothing would be published. HOW: restore the release step.`);

	const copy = copyThatProduces(steps, RELEASE_ASSET);

	assert.ok(
		copy && copy.step.index < release.index,
		`WHAT: no copy of ${RELEASE_ASSET} runs before the release step (copy at ${copy ? copy.step.index : 'none'}, release at ${release.index}). WHY: the release step would look for a file that does not exist yet. HOW: place the copy step before the release step.`,
	);
});
