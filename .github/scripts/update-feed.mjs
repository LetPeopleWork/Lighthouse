// macOS runs on Apple Silicon only, so there is deliberately no darwin-x86_64 entry.
const PLATFORMS = [
	{ target: 'linux-x86_64', archive: 'Lighthouse-standalone.AppImage', required: true },
	{ target: 'windows-x86_64', archive: 'Lighthouse-standalone-installer.exe', required: true },
	{ target: 'darwin-aarch64', archive: 'Lighthouse-standalone-osx.app.tar.gz', required: false },
];

export const UPDATE_ARCHIVES = PLATFORMS.map(({ archive }) => archive);

/**
 * Builds the feed the installed standalone apps read to find an update.
 *
 * A platform the release has no signed archive for is left out: the app then stays on its
 * version without a word, while an entry without a signature would offer an update that fails.
 *
 * @param {object} args
 * @param {string} args.tag release tag, `v<YY>.<M>.<D>.<build>`
 * @param {string} args.notes
 * @param {string} args.publishedAt
 * @param {string} args.downloadUrl address the release files are downloaded from
 * @param {string[]} args.assetNames names of the files attached to the release
 * @param {Record<string, string>} args.signatures signature text by archive name
 */
export function buildUpdateFeed({ tag, notes, publishedAt, downloadUrl, assetNames, signatures }) {
	const platforms = {};

	for (const { target, archive, required } of PLATFORMS) {
		const signature = signatures[archive]?.trim();

		if (assetNames.includes(archive) && signature) {
			platforms[target] = { url: `${downloadUrl}/${archive}`, signature };
		} else if (required) {
			throw new Error(`Release ${tag} has no signed update for ${target}: it needs both ${archive} and ${archive}.sig.`);
		}
	}

	// Tauri accepts three version parts only, so the day and the build number are joined.
	const [year, month, day, build = ''] = tag.replace(/^v/, '').split('.');

	return { version: `${year}.${month}.${day}${build}`, notes, pub_date: publishedAt, platforms };
}
