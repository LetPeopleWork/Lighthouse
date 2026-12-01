/** The three facts about a person's access that decide what Settings shows them. */
export interface SettingsAccess {
	readonly isLoading: boolean;
	readonly isSystemAdmin: boolean;
	readonly isRbacEnabled: boolean;
}
