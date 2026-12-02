import type { SettingsAreaSlug } from "./SettingsArea";

export type SettingsTabSlug =
	| "terminology"
	| "connection-mapping"
	| "calendar"
	| "refresh-ordering"
	| "system-wide"
	| "api-keys"
	| "connections"
	| "demo-data"
	| "database"
	| "encryption"
	| "usage-data"
	| "system-info"
	| "logs"
	| "refresh-history"
	| "license";

type WhoMayOpen = "everyone" | "system-admin" | "system-admin-with-rbac";

export interface SettingsTab {
	readonly area: SettingsAreaSlug;
	readonly slug: SettingsTabSlug;
	readonly label: string;
	readonly testId: string;
	readonly panelTestId: string;
	readonly whoMayOpen: WhoMayOpen;
	/** Addresses this tab answered to before, which keep opening it. */
	readonly earlierSlugs: readonly string[];
}
