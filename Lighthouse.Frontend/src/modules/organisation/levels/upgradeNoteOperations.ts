import { graphql } from "../../../generated";
import type { IUpgradeNotes } from "../../../models/Levels/UpgradeNotes";
import { askGraphQl } from "../../../services/Api/askGraphQl";
import { failWhenRefused } from "../refusedChange";

const upgradeNotesQuery = graphql(`
	query UpgradeNotes {
		upgradeNotes {
			needsItemTypes {
				level
				unitId
				unitName
				connectionName
			}
			typesOnBothLevels {
				connectionId
				connectionName
				type
			}
			movedItems {
				referenceId
				itemName
				lostByName
				holderName
				leftDeliveries
			}
		}
	}
`);

const dismissUpgradeNoteMutation = graphql(`
	mutation DismissUpgradeNote($connectionId: Int!, $type: String!) {
		dismissUpgradeNote(connectionId: $connectionId, type: $type) {
			refusal {
				reason
				message
			}
		}
	}
`);

export const readUpgradeNotes = async (): Promise<IUpgradeNotes> => {
	const { upgradeNotes } = await askGraphQl(upgradeNotesQuery, {});
	return {
		needsItemTypes: upgradeNotes.needsItemTypes.map((note) => ({
			...note,
			connectionName: note.connectionName ?? null,
		})),
		typesOnBothLevels: upgradeNotes.typesOnBothLevels.map((note) => ({
			...note,
		})),
		movedItems: upgradeNotes.movedItems.map((note) => ({
			...note,
			leftDeliveries: [...note.leftDeliveries],
		})),
	};
};

export const dismissTypeOnBothLevels = async (
	connectionId: number,
	type: string,
): Promise<void> => {
	const answered = await askGraphQl(dismissUpgradeNoteMutation, {
		connectionId,
		type,
	});
	failWhenRefused(answered.dismissUpgradeNote.refusal);
};
