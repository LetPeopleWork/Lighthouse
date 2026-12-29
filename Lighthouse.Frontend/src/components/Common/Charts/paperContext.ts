import { createContext, useContext } from "react";

/**
 * Paper cannot be scrolled, so a chart drawn for it stays within the height it is given, and puts a list that may be longer than
 * that into a room of its own.
 */
export interface Paper {
	/** Stands beside the chart and grows over as many pages as the list needs; null until it is on the page. */
	readonly roomForTheList: HTMLElement | null;
}

export const PaperContext = createContext<Paper | null>(null);

/** The paper the chart is drawn for, or null on the screen. */
export const usePaper = (): Paper | null => useContext(PaperContext);
