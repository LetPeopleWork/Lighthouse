export type SettingsAreaSlug = "organization" | "access" | "system";

export interface SettingsArea {
	readonly slug: SettingsAreaSlug;
	readonly label: string;
	/** One line saying whose area it is, shown beside the entry in the header menu. */
	readonly description: string;
	readonly menuTestId: string;
}
