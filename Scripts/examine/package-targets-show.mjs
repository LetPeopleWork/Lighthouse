// Shows which targets each job asks build-backend for, which it uses, and the recorded comparison of the published files.
// Usage: node Scripts/examine/package-targets-show.mjs
import { spawnSync } from 'node:child_process';
import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';

import { checkScannedYamlFiles } from '../../.github/scripts/scanned-yaml-files.mjs';

const root = resolve(import.meta.dirname, '../..');
const read = (path) => readFileSync(resolve(root, path), 'utf8');
const listed = (values) => values.join(' ') || 'none';

const action = read('.github/actions/build-backend/action.yml');
const choice = /id: choice\n[\s\S]*?run: \|\n([\s\S]*?)\n\n/.exec(action)[1];

// The action's own first step answers, so this cannot tell a different story than CI.
function builds(targets) {
	const env = { PATH: process.env.PATH, TARGETS: targets, GITHUB_OUTPUT: '/dev/stdout' };
	// The step appends to /dev/stdout, which can be opened again as a pipe but not as the socket Node hands over.
	const { stdout, stderr } = spawnSync('bash', ['-c', `{ ${choice}\n} | cat`], { env, encoding: 'utf8' });
	if (stdout === '') throw new Error(`The first step of build-backend gave no answer for "${targets}": ${stderr}`);
	return stdout.trim();
}

console.log('What each job asks build-backend for');
await checkScannedYamlFiles(root, (file, content) => {
	const call = /uses: \.\/\.github\/actions\/build-backend *\n((?: +(?:with:|[\w-]+: .*)\n)*)/.exec(content);
	if (call === null) return [];
	const asked = /publish: '(.*)'/.exec(call[1])?.[1] ?? '';
	const used = [...new Set([...content.matchAll(/artifacts\/publish\/([\w-]+)/g)].map((match) => match[1]))];
	console.log(`\n  ${file}`);
	console.log(`    asks for: ${asked || 'none'}`);
	console.log(`    uses:     ${listed(used)}`);
	console.log(`    builds:   ${builds(asked).replace('solution=', '')}`);
	return [];
});

console.log('\nLighthouse.Backend/Lighthouse.Shipped.slnf names');
for (const project of JSON.parse(read('Lighthouse.Backend/Lighthouse.Shipped.slnf')).solution.projects) {
	console.log(`  ${project}`);
}

const evidence = 'docs/feature/story-6993-run-the-tests-of-what-changed/evidence/s4-published-files.json';
const record = JSON.parse(read(evidence));
console.log(`\nPublished the old and the new way on ${record.machine}, recorded ${record.recorded}`);
console.log(`  Frontend: ${record.frontend}`);
for (const [target, { files, only_old, only_new, changed }] of Object.entries(record.targets)) {
	console.log(`  ${target}: ${files.old} files old, ${files.new} files new`);
	console.log(`    only old: ${listed(only_old)}; only new: ${listed(only_new)}; different content: ${changed.length}`);
	if (changed.length > 0) console.log(JSON.stringify(changed, null, 2));
}
console.log('\nOnly a real CI run shows that the macOS package works.');
