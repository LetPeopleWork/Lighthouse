import { Box } from "@mui/material";
import { useState } from "react";
import { visuallyHidden } from "../../panels/visuallyHidden";

/** A hidden line a screen reader reads aloud whenever something is said, also when it is the same words again. */
export const useSpokenLine = () => {
	const [spoken, setSpoken] = useState({ words: "", times: 0 });
	const say = (words: string) =>
		setSpoken(({ times }) => ({ words, times: times + 1 }));
	const spokenLine = (
		<Box role="status" sx={visuallyHidden}>
			<span key={spoken.times}>{spoken.words}</span>
		</Box>
	);
	return { say, spokenLine };
};
