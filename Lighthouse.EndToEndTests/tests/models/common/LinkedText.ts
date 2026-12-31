import type { Locator } from "@playwright/test";

/** What a cell shows, and the address it leads to when it is a link. */
export type LinkedText = { text: string; address: string | null };

export async function readLinkedText(cell: Locator): Promise<LinkedText> {
	const text = (await cell.innerText()).replaceAll(/\s+/g, " ").trim();
	const link = cell.getByRole("link");
	return {
		text,
		address:
			(await link.count()) > 0 ? await link.first().getAttribute("href") : null,
	};
}

/** A table read row by row: under each column's heading, what the row shows there. */
export async function readTableRows(
	headings: Locator,
	rows: Locator,
): Promise<Record<string, LinkedText>[]> {
	const names = (await headings.allInnerTexts()).map((name) => name.trim());
	const read: Record<string, LinkedText>[] = [];
	for (const row of await rows.all()) {
		const cells = await row.locator('td, [role="gridcell"][data-field]').all();
		const shown: Record<string, LinkedText> = {};
		for (const [index, name] of names.entries()) {
			if (name !== "" && cells[index]) {
				shown[name] = await readLinkedText(cells[index]);
			}
		}
		read.push(shown);
	}
	return read;
}
