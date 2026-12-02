# Proposal

## Why

A document is a file, often a scan, and a table of titles and file names does not let the user recognise one by its look. A grid of tiles with room for a thumbnail does, and it gives later additions such as tags and further actions a place to go.

## What Changes

- The inbox page and the archive pages show their documents as a grid of tiles instead of a table. The number of columns follows the available width.
- Each tile shows a thumbnail area with a placeholder, the title, the file name and size, and the date the document was added.
- Each tile has a download button and a "more" menu with rename, "File into..." and delete. "File into..." opens the list of targets as a second step. What the actions do, and their confirmations and refusals, stay as they are.
- The documents are listed newest first, by when they were added. The specs say "by title" today, which no code does: the lists come in the order the store returns them.
- **BREAKING** (behaviour): clicking a column header to sort by title or file is gone with the table. A sort control is postponed.

Not in this change: real thumbnails, a sort control, tags, anything that happens on clicking a tile, the search dialog and its result order, paging, and any change to the API or the contract.

Guideline docs whose conventions this change sets or changes:

- `docs/ui.md`: the document list is a tile grid with a scoped stylesheet of its own, an exception to "the document pages have no stylesheet"; the lists are ordered by the UI; the test-id example "table row".
- `docs/testing.md`: the page object finds a document tile by its title instead of a row by its title cell.
- `docs/api.md`, `docs/architecture.md`, `docs/desktop.md`, `docs/observability.md`: none.

## Capabilities

### New Capabilities

- `document-tiles`: how the documents of the inbox and of an archive are presented: the grid, what a tile shows, and how its actions are reached.

### Modified Capabilities

- `inbox-page`: the inbox lists its documents newest first instead of by title.
- `archive-page`: an archive lists its documents newest first instead of by title.

`document-actions` is not modified: each listed document still offers the same actions with the same results.

## Impact

- `src/OfficeRkyv.UI`: `Components/Shared/DocumentList` (markup, code-behind, a new scoped stylesheet), a new thumbnail component beside it, a small ordering helper in `Shared/`, and the `DocumentList` resources in English and German.
- `tests/OfficeRkyv.UnitTests`: the ordering rule.
- `tests/OfficeRkyv.FunctionalTests`: `DocumentListPage` and the tests that find a row or press a row's button.
- `docs/ui.md`, `docs/testing.md`, `TODOS.md`.
- The desktop host shows the same component and has no code change; it is checked by hand.
- No change to the API, the contract, stored data or dependencies.
