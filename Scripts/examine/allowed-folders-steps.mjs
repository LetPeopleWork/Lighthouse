// The steps about folders that hold cards: the list of allowed folders in the settings, and the fields of a connection
// that reads one. graphql-connections-screen.mjs takes them in beside its own steps and hands over its page objects.
import { mkdirSync } from "node:fs";
import { details, goTo, oneLine, say, settle } from "./report-screen.mjs";

const CONNECTIONS = "/settings/system/connections";
const yesOrNo = (shown) => (shown ? "yes" : "no");

export const folderSteps = ({ page, list, create, edit }) => {
	const showList = async (what) => {
		say(`  screen, the allowed folders, ${what}:`);
		if (!(await list.allowedFolders.count())) {
			say("    the section is not on the page");
			return;
		}
		const isLoading = (await list.allowedFoldersSpinner.count()) > 0;
		const canBeEntered = (await list.newAllowedFolder.count()) > 0;
		if (canBeEntered) {
			say(
				`    entries: ${JSON.stringify(await list.allowedFolderEntries.allInnerTexts())}; in the input: ${JSON.stringify(await list.newAllowedFolder.inputValue())}`,
			);
		} else {
			say(
				`    no list and no input; a spinner: ${yesOrNo(isLoading)}; text: ${oneLine(await list.allowedFolders.innerText())}`,
			);
		}
		const refusals = await list.allowedFolderRefusal.allInnerTexts();
		say(`    message: ${refusals.map(oneLine).join(" ") || "(none)"}`);
	};

	const untilChanged = async () => {
		await settle(page);
		// The input is greyed out until the server has answered. The whole section can go with the last entry.
		const isWaiting = async () =>
			(await list.newAllowedFolder.count()) > 0 &&
			(await list.newAllowedFolder.isDisabled());
		for (let asked = 0; asked < 140 && (await isWaiting()); asked++) {
			await page.waitForTimeout(500);
		}
	};

	const formOf = (form) => (form === "edit" ? edit : create);
	const showFields = async (form, what) => {
		const { folderFields: fields } = formOf(form);
		const goOn = form === "edit" ? edit.createButton : create.nextButton;
		const chosen = oneLine(await fields.allowedFolder.innerText());
		say(`  screen, the fields of the folder, ${what}:`);
		say(
			`    Allowed folder: ${JSON.stringify(chosen.replace("\u200B", ""))}, can be opened: ${yesOrNo(await fields.allowedFolder.isEnabled())}; below it: ${(await fields.note.allInnerTexts()).join(" ") || "(nothing)"}`,
		);
		say(
			`    Folder inside it: ${JSON.stringify(await fields.folderInside.inputValue())}, can be typed in: ${yesOrNo(await fields.folderInside.isEnabled())}`,
		);
		say(
			`    a spinner: ${yesOrNo(await fields.spinner.count())}; "Could not load the allowed folders.": ${yesOrNo(await fields.couldNotLoad.count())}; link "Manage allowed folders": ${yesOrNo(await fields.manageLink.count())}; "${form === "edit" ? "Save" : "Next"}" can be pressed: ${yesOrNo(await goOn.isEnabled())}`,
		);
	};

	return {
		openAllowedFolders: async ({ what }) => {
			await goTo(page, CONNECTIONS);
			await showList(what);
		},
		showAllowedFolders: async ({ what }) => showList(what),
		allowFolder: async ({ folder }) => {
			await list.allowFolder(folder);
			await untilChanged();
			await showList(`after entering ${JSON.stringify(folder)}`);
		},
		removeAllowedFolder: async ({ folder }) => {
			await list.removeAllowedFolder(folder);
			await untilChanged();
			say(`    a dialog asks something: ${yesOrNo(await page.getByRole("dialog").count())}`);
			await showList(`after removing ${JSON.stringify(folder)}`);
		},
		signIn: async ({ method }) => {
			await create.selectAuthenticationMethod(method);
			await settle(page);
		},
		folderFields: async ({ form, what }) => showFields(form, what),
		offeredFolders: async ({ form }) =>
			say(
				`  screen, the folders offered: ${JSON.stringify(await formOf(form).folderFields.offeredFolders())}`,
			),
		chooseFolder: async ({ form, folder }) =>
			formOf(form).folderFields.choose(folder),
		// Key by key, as a person types, and what stands in the choice after each key.
		typeInside: async ({ form, text }) => {
			const { folderFields: fields } = formOf(form);
			await fields.folderInside.click();
			say(`  screen, typing ${JSON.stringify(text)} into "Folder inside it", key by key:`);
			for (const letter of text) {
				await page.keyboard.type(letter);
				say(
					`    ${JSON.stringify(await fields.folderInside.inputValue())} inside ${JSON.stringify(oneLine(await fields.allowedFolder.innerText()))}`,
				);
			}
		},
		enterInside: async ({ form, text }) =>
			formOf(form).folderFields.enterFolderInside(text),
		followManageLink: async ({ form }) => {
			await formOf(form).folderFields.manageLink.click();
			await settle(page);
			say(`  screen, "Manage allowed folders" leads to ${new URL(page.url()).pathname}`);
			await showList("on that page");
		},
		picture: async ({ name }) => {
			mkdirSync(details.pictures, { recursive: true });
			const path = `${details.pictures}/${name}.png`;
			// A menu that was just used still fades out.
			await page.waitForTimeout(600);
			await page.screenshot({ path });
			say(`    picture: ${path}`);
		},
	};
};
