import Stack from "@mui/material/Stack";
import Typography from "@mui/material/Typography";
import type React from "react";
import { useContext, useEffect, useState } from "react";
import LoadingAnimation from "../../../components/Common/LoadingAnimation/LoadingAnimation";
import { useWords } from "../../../hooks/useWords";
import type { ILevelDataFreshness } from "../../../models/AppSettings/DataFreshness";
import { UNNAMED_UNIT_WORDS } from "../../../models/Levels/wordsOfLevel";
import { ApiServiceContext } from "../../../services/Api/ApiServiceContext";
import LevelFreshnessRow from "./LevelFreshnessRow";

const RefreshSettingUpdater: React.FC = () => {
	const [levels, setLevels] = useState<ILevelDataFreshness[]>([]);
	const [isLoading, setIsLoading] = useState<boolean>(true);
	const [hasError, setHasError] = useState<boolean>(false);

	const { settingsService } = useContext(ApiServiceContext);
	const { unit } = useWords();
	const wordsOf = (level: number) => unit(level) ?? UNNAMED_UNIT_WORDS;

	useEffect(() => {
		const fetchData = async () => {
			setIsLoading(true);
			setHasError(false);

			try {
				setLevels(await settingsService.getDataFreshness());
			} catch {
				setHasError(true);
			} finally {
				setIsLoading(false);
			}
		};

		fetchData().catch((error) => {
			console.error("Error fetching the data freshness:", error);
		});
	}, [settingsService]);

	const save = async (levelId: number, maxAgeMinutes: number) => {
		try {
			await settingsService.updateDataFreshness({ levelId, maxAgeMinutes });
			setLevels((current) =>
				current.map((level) =>
					level.levelId === levelId ? { levelId, maxAgeMinutes } : level,
				),
			);
			return true;
		} catch {
			return false;
		}
	};

	const nameOf = (levelId: number) => wordsOf(levelId).unitPlural;

	return (
		<LoadingAnimation isLoading={isLoading} hasError={hasError}>
			<Stack spacing={2}>
				{levels.map((level) => (
					<LevelFreshnessRow
						key={`${level.levelId}-${level.maxAgeMinutes}`}
						levelId={level.levelId}
						levelName={nameOf(level.levelId)}
						savedMinutes={level.maxAgeMinutes}
						onSave={save}
					/>
				))}
				<Typography variant="body2" color="text.secondary">
					Each is refreshed before its data gets older than this.
				</Typography>
			</Stack>
		</LoadingAnimation>
	);
};

export default RefreshSettingUpdater;
