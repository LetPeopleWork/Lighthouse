import type { PrintEffectPort } from "./usePrintOnce";

/** What the printed report asks of the browser of the window it is drawn in: its fonts, its pictures and its title. */
export type PrintContentEffects = Pick<
	PrintEffectPort,
	"loadFonts" | "loadPicture" | "setTitle"
>;
