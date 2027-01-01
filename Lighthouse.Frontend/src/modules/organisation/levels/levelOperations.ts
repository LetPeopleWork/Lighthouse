import { graphql } from "../../../generated";
import type { ILevel } from "../../../models/Levels/Level";
import type { ILevelMappedOn } from "../../../models/Levels/LevelMappedOn";
import type { ILevelNames } from "../../../models/Levels/LevelNames";
import { askGraphQl } from "../../../services/Api/askGraphQl";
import { failWhenRefused } from "../refusedChange";

const levelsQuery = graphql(`
	query Levels {
		levels {
			level
			ordinal
			unitSingular
			unitPlural
			itemSingular
			itemPlural
			unitCount
		}
	}
`);

const levelsMappedOnQuery = graphql(`
	query LevelsMappedOn {
		levels {
			level
			mappedOn
		}
	}
`);

const addLevelMutation = graphql(`
	mutation AddLevel($unitSingular: String!, $unitPlural: String!, $itemSingular: String!, $itemPlural: String!) {
		addLevel(unitSingular: $unitSingular, unitPlural: $unitPlural, itemSingular: $itemSingular, itemPlural: $itemPlural) {
			refusal {
				reason
				message
			}
		}
	}
`);

const renameLevelMutation = graphql(`
	mutation RenameLevel($level: Int!, $unitSingular: String!, $unitPlural: String!, $itemSingular: String!, $itemPlural: String!) {
		renameLevel(level: $level, unitSingular: $unitSingular, unitPlural: $unitPlural, itemSingular: $itemSingular, itemPlural: $itemPlural) {
			refusal {
				reason
				message
			}
		}
	}
`);

const removeLevelMutation = graphql(`
	mutation RemoveLevel($level: Int!) {
		removeLevel(level: $level) {
			refusal {
				reason
				message
			}
		}
	}
`);

export const readLevels = async (): Promise<ILevel[]> =>
	(await askGraphQl(levelsQuery, {})).levels.map((level) => ({ ...level }));

export const readLevelsMappedOn = async (): Promise<ILevelMappedOn[]> =>
	(await askGraphQl(levelsMappedOnQuery, {})).levels.map(
		({ level, mappedOn }) => ({ level, mappedOn: [...mappedOn] }),
	);

// A caller may hand in a whole level as its names, and the server takes the four names only.
const namesOnly = ({
	unitSingular,
	unitPlural,
	itemSingular,
	itemPlural,
}: ILevelNames): ILevelNames => ({
	unitSingular,
	unitPlural,
	itemSingular,
	itemPlural,
});

export const addLevel = async (names: ILevelNames): Promise<void> => {
	const answered = await askGraphQl(addLevelMutation, namesOnly(names));
	failWhenRefused(answered.addLevel.refusal);
};

export const renameLevel = async (
	level: number,
	names: ILevelNames,
): Promise<void> => {
	const answered = await askGraphQl(renameLevelMutation, {
		level,
		...namesOnly(names),
	});
	failWhenRefused(answered.renameLevel.refusal);
};

export const removeLevel = async (level: number): Promise<void> => {
	const answered = await askGraphQl(removeLevelMutation, { level });
	failWhenRefused(answered.removeLevel.refusal);
};
