export interface FailureLook {
	readonly message?: string;
	readonly retry?: () => void;
}
