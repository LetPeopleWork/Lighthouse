import type { ChartSettings } from "../../../../components/Common/Charts/chartSettings";

/** The settings of a section as the server answers and takes them, under its names and values. */
export type StoredChartSettings = Readonly<Record<string, unknown>>;

/** The settings each chart has in a report; a chart without an entry has a title only. */
export const settingsOfEachChart: Readonly<Record<string, readonly string[]>> =
	{};

/** What a chart is told to show, from the stored settings of its section. */
export const chartSettingsOf = (
	_stored: StoredChartSettings | null | undefined,
): ChartSettings => ({});

/** The settings as they are stored, from what a chart is told to show. */
export const storedSettingsOf = (
	_settings: ChartSettings,
): StoredChartSettings => ({});
