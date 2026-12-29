import { createContext } from "react";

/**
 * What a chart draws as its title. The Metrics tab gives a chart its heading; in a report it draws the name it was picked by, so
 * a section never has two titles.
 */
export const ChartNaming = createContext<"heading" | "name">("heading");
