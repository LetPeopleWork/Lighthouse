import { existsSync, readFileSync, statSync } from "node:fs";
import { dirname, relative, resolve, sep } from "node:path";
import { fileURLToPath } from "node:url";

export const sourceRoot = resolve(
	dirname(fileURLToPath(import.meta.url)),
	"..",
);

/** A statement that is type-only as a whole is erased by the build, so it reaches nothing. */
const TYPE_ONLY_STATEMENT =
	/^(?:import|export) type (?:\{[^}]*\}|\*(?: as \w+)?|\w+) from "[^"]+";/gm;

/** Static imports and re-exports, and the `import("./…")` a lazily loaded page is reached through. */
const relativeImportsOf = (file: string): string[] => {
	const source = readFileSync(file, "utf8").replace(TYPE_ONLY_STATEMENT, "");
	return [
		...source.matchAll(/\bfrom "(\.{1,2}\/[^"]+)";/g),
		...source.matchAll(/\bimport\(\s*"(\.{1,2}\/[^"]+)"\s*\)/g),
	].map(([, specifier]) => specifier);
};

const fileOf = (from: string, specifier: string): string | undefined =>
	["", ".ts", ".tsx", "/index.ts", "/index.tsx"]
		.map((ending) => resolve(dirname(from), specifier + ending))
		.find((candidate) => existsSync(candidate) && statSync(candidate).isFile());

const filesImportedBy = (file: string): string[] =>
	relativeImportsOf(file).flatMap((specifier) => {
		const imported = fileOf(file, specifier);
		return imported === undefined ? [] : [imported];
	});

const inSource = (file: string): string =>
	relative(sourceRoot, file).replaceAll(sep, "/");

/** Every source file a module reaches through its imports, itself included, relative to src. */
export const sourcesReachedFrom = (from: string): string[] => {
	const reached = new Set<string>();
	const toVisit = [resolve(sourceRoot, from)];
	while (toVisit.length > 0) {
		const file = toVisit.pop() as string;
		if (reached.has(file)) continue;
		reached.add(file);
		toVisit.push(...filesImportedBy(file));
	}
	return [...reached].map(inSource);
};

/** Those of the files that import the target themselves, all relative to src. */
export const importersOf = (
	target: string,
	files: readonly string[],
): string[] =>
	files.filter((file) =>
		filesImportedBy(resolve(sourceRoot, file)).map(inSource).includes(target),
	);
