import { strict as assert } from 'node:assert';
import test from 'node:test';
import { buildUpdateFeed } from './update-feed.mjs';

const LINUX = 'Lighthouse-standalone.AppImage';
const WINDOWS = 'Lighthouse-standalone-installer.exe';
const MACOS = 'Lighthouse-standalone-osx.app.tar.gz';

const signed = (...names) => Object.fromEntries(names.map((name) => [name, `signature of ${name}\n`]));

const feedFor = ({ archives, signatures }) =>
	buildUpdateFeed({
		tag: 'v26.12.23.4',
		notes: 'What is new',
		publishedAt: '2026-12-23T10:00:00Z',
		downloadUrl: 'https://example.test/v26.12.23.4',
		assetNames: archives,
		signatures,
	});

test('a release with all three platforms offers the update to each of them', () => {
	const feed = feedFor({ archives: [LINUX, WINDOWS, MACOS], signatures: signed(LINUX, WINDOWS, MACOS) });

	assert.deepEqual(feed, {
		version: '26.12.234',
		notes: 'What is new',
		pub_date: '2026-12-23T10:00:00Z',
		platforms: {
			'linux-x86_64': { url: `https://example.test/v26.12.23.4/${LINUX}`, signature: `signature of ${LINUX}` },
			'windows-x86_64': { url: `https://example.test/v26.12.23.4/${WINDOWS}`, signature: `signature of ${WINDOWS}` },
			'darwin-aarch64': { url: `https://example.test/v26.12.23.4/${MACOS}`, signature: `signature of ${MACOS}` },
		},
	});
});

// An entry that cannot be installed is worse than none: the app would offer the update and then fail on it.
for (const [missing, archives, signatures] of [
	['macOS files', [LINUX, WINDOWS], signed(LINUX, WINDOWS)],
	['macOS signature', [LINUX, WINDOWS, MACOS], signed(LINUX, WINDOWS)],
	['macOS archive', [LINUX, WINDOWS], signed(LINUX, WINDOWS, MACOS)],
	['content in the macOS signature', [LINUX, WINDOWS, MACOS], { ...signed(LINUX, WINDOWS), [MACOS]: '\n' }],
]) {
	test(`a release without the ${missing} offers the update to Linux and Windows only`, () => {
		const feed = feedFor({ archives, signatures });

		assert.deepEqual(Object.keys(feed.platforms), ['linux-x86_64', 'windows-x86_64']);
	});
}

for (const [platform, present] of [
	['linux-x86_64', WINDOWS],
	['windows-x86_64', LINUX],
]) {
	test(`a release without ${platform} gets no feed at all`, () => {
		assert.throws(
			() => feedFor({ archives: [present, MACOS], signatures: signed(present, MACOS) }),
			new RegExp(`no signed update for ${platform}`),
		);
	});
}
