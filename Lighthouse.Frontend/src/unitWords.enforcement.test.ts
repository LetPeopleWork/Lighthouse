import { resolve } from "node:path";
import { beforeAll, describe, expect, it } from "vitest";
import {
	type AllowedText,
	findUnitWordDrift,
	type UnitWordDrift,
} from "./tests/unitWordsRule";
import { UNIT_WORD_OFFENDERS } from "./unitWords.offenders";

const ALLOWED: readonly (AllowedText & { readonly reason: string })[] = [
	{
		path: "src/components/App/Header/FeedbackDialog.tsx",
		text: "Lighthouse is free to use and its source is public. If you find it valuable for your team and would like to support its continued development, consider making a donation:",
		reason:
			"a figure of speech about the reader's own people, not a unit of a level",
	},
	{
		path: "src/components/App/Header/FeedbackDialog.tsx",
		text: "Looking for a specific feature that would make Lighthouse perfect for your team? We'd love to help bring your vision to life!",
		reason:
			"a figure of speech about the reader's own people, not a unit of a level",
	},
	{
		path: "src/components/App/SplashScreen/SplashScreenNews.ts",
		text: "Grasshopper Club Zurich is the most successful football club in Switzerland as well as the oldest team in Zuirich, founded in 1886.",
		reason: "news about a football club, not a unit of a level",
	},
	{
		path: "src/components/Common/LicenseStatus/LicenseStatusContent.tsx",
		text: "Hello Lighthouse Support Team, I need assistance with the following issue: --- License Information --- Name:",
		reason: "the team that supports Lighthouse, not a unit of a level",
	},
	{
		path: "src/components/DataRetrievalWizards/DataRetrievalWizardRegistry.ts",
		text: "Select Linear Team",
		reason: "Linear's own thing",
	},
	{
		path: "src/models/Common/DataRetrievalSchemaDefaults.ts",
		text: "Linear Team",
		reason: "Linear's own thing",
	},
	{
		path: "src/models/WorkTracking/WorkTrackingSystemConnection.ts",
		text: "Linear Team",
		reason: "Linear's own thing",
	},
	{
		path: "src/pages/Settings/ApiKeys/ScopeChip.tsx",
		text: "Team Admin",
		reason: "the name of an API key scope",
	},
	{
		path: "src/pages/Settings/ApiKeys/ScopeChip.tsx",
		text: "Portfolio Admin",
		reason: "the name of an API key scope",
	},
];

describe("the words of a unit", () => {
	let drift: UnitWordDrift;

	// Reading the whole tree is set-up, and takes several times longer on a busy machine.
	beforeAll(() => {
		drift = findUnitWordDrift(
			resolve(__dirname, ".."),
			UNIT_WORD_OFFENDERS,
			ALLOWED,
		);
	}, 60_000);

	it("are read and typed only through the words of a level, outside a list that only shrinks", () => {
		expect(
			drift,
			"A newcomer takes its words from useWords. A stale entry is deleted and the number below lowered.",
		).toEqual({ newcomers: [], stale: [], staleAllowed: [] });
		// Adding a file to the list means raising this number, which a reviewer sees.
		expect(UNIT_WORD_OFFENDERS).toHaveLength(70);
	});
});
