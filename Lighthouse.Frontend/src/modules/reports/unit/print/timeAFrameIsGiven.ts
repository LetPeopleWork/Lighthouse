// The frame cannot be seen, so a read, a font or a picture that never arrives would leave the spinner turning with no
// word; this leaves room for a slow connection's retried reads while still ending. Each further report adds its own
// reads, fonts and charts to draw.
const THE_TIME_A_FRAME_IS_GIVEN_MS = 30_000;
const THE_TIME_EACH_FURTHER_REPORT_ADDS_MS = 2_000;

/** How long a frame printing this many reports is given, from its mount to asking for the dialog. */
export const timeAFrameIsGivenMs = (reportCount: number): number =>
	THE_TIME_A_FRAME_IS_GIVEN_MS +
	THE_TIME_EACH_FURTHER_REPORT_ADDS_MS * Math.max(0, reportCount - 1);
