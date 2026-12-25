/**
 * The files a test command leaves out with --exclude. Vitest applies that switch to the top level only, so a config
 * with several projects has to hand it to each of them.
 */
export function excludedByCaller(argv: readonly string[]): string[] {
	return argv.flatMap((argument, index) => {
		if (argument === "--exclude") {
			return argv.slice(index + 1, index + 2);
		}
		return argument.startsWith("--exclude=")
			? [argument.slice("--exclude=".length)]
			: [];
	});
}
