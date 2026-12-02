# Tasks

Test levels are the ones of docs/testing.md. Read docs/ui.md before changing `src/OfficeRkyv.UI` and docs/testing.md before changing `tests/`. Component C# goes in the `.razor.cs` code-behind, user-facing text in `.resx` with a German twin.

## 1. Order and date

- [x] 1.1 Add the ordering helper in `src/OfficeRkyv.UI/Shared` (design D4) and apply it in `DocumentList`. Add unit-level tests: newest first, title tie-break ignoring case, empty list. Verify: the new tests pass.
- [x] 1.2 Add a date formatting helper in `src/OfficeRkyv.UI/Shared` (design D5: local time, short date, current culture) with unit-level tests for `en` and `de`. Verify: the new tests pass.
- [x] 1.3 In docs/ui.md, say that the UI orders the document lists, newest first, and that search results keep the server's order. Verify: the helper the doc names exists.

## 2. Tiles and their actions

- [x] 2.1 Add `Components/Shared/DocumentThumbnail.razor` and `.razor.cs` (design D2): the placeholder icon in a box of fixed aspect ratio, `data-testid="document-thumbnail"`, hidden from screen readers. Verify: `mise run build` succeeds with no new warnings.
- [x] 2.2 Replace the `RadzenDataGrid` in `DocumentList.razor` with the tile grid and add `DocumentList.razor.css` (design D1, D5, D6): thumbnail, title, file name and size, date; long title and file name cut off with the full text in a `title` attribute; the empty state unchanged. Verify: `mise run build`, then `mise run dev` and look at the inbox with several documents, one with a very long title, in a wide and a narrow window, in light and dark.
- [x] 2.3 Add the download button and the menu (design D3): Rename, File into..., Delete, with "File into..." opening the existing file menu. Add `MoreActionsAria` to `DocumentList.resx` and `.de.resx` ("Weitere Aktionen für {0}") and remove `ColumnTitle` and `ColumnFile` from both. Verify: the unit-level `TranslationCompletenessTests` pass; under `mise run dev`, filing from the inbox and from an archive works with the pointer and with the keyboard only. If the second step does not work, take the fallback of D3; note where a keyboard-opened menu appears (design, Risks).
- [x] 2.4 Rework `DocumentListPage` for tiles (functional level): `DocumentRow` becomes `DocumentTile` found by its exact `document-title`; download, file, rename and delete go through the tile's button or menu. Update the tests that use `DocumentRow` or press a row's button (`DocumentActionsTests`, `ArchiveTests`, `InboxTests`, `SearchTests`, `SignInTests`). Verify: `mise run build` succeeds and those classes pass, apart from failures also seen on the unchanged tree.
- [x] 2.5 Add functional-level tests for the new behaviour: what a tile shows; a newer upload listed first; filing order not changing an archive's order; renaming not moving a document; the menu's entries and each menu button's name; rename and file with the keyboard only; clicking a tile doing nothing; tiles side by side in a wide viewport and stacked in a narrow one without sideways scrolling. Verify: the new tests pass.
- [x] 2.6 Update docs/ui.md (the scoped stylesheet of `DocumentList` as an exception under "Styling"; the tiles and `DocumentThumbnail` under `Components/Shared`; "table row" under "Test ids") and docs/testing.md (the "document row" note becomes how a tile is found). Verify: a search for `DocumentRow` and `document-row` in `docs/`, `src/` and `tests/` finds nothing, and every file and type the docs name exists.

## 3. Postponed work

- [x] 3.1 In TODOS.md add "Real thumbnails" (open: what generates them, for which formats, where they are kept, how each host loads them; `pdftoppm` is already used for text extraction; related to "In-app preview" and "Blob collector") and "Sort control for document lists", both decided in this change; reword the "marking a row" text of "Show which document was chosen" for tiles. Verify: the entries follow the file's format and name this change.

## 4. Integration checks

- [x] 4.1 Run `mise run format`, `mise run build` and `mise run test`. Verify: format and build succeed with no new warnings, and the only failing tests are ones that also fail on the unchanged tree.
- [ ] 4.2 By hand, desktop (`mise run desktop`): sign in, upload several files, resize the window and collapse the sidebar, open a tile's menu, file, rename and delete with the pointer and with the keyboard, and switch light and dark. Observe: the columns follow the width, each menu opens at its tile, stdout shows `Signed in as user …` and no unhandled exception through all of it.
