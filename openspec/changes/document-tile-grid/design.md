# Design

## Context

See proposal.md for the motivation. What shapes the approach:

- Both pages render `Components/Shared/DocumentList`, which holds the grid (`RadzenDataGrid`), the empty state, the four actions and their mutations. The pages only hand it the documents and the archives.
- `DocumentDto` already carries `created_at`, `file_name`, `size` and `content_type`.
- Neither the list handlers, the facade nor the component orders the documents.
- In Radzen 11.5.1 a `ContextMenuItem` cannot hold sub-items. Opening a context menu focuses it and remembers the element to give the focus back to. `ContextMenuService.Open` places the menu from the `MouseEventArgs` of a click, and the `MenuItemEventArgs` of a chosen entry has no position.
- The UI library is shown by Blazor Server and by a WebKitGTK `BlazorWebView`.

## Goals / Non-Goals

**Goals:**

- Change the presentation inside `DocumentList`, leaving its parameters, the pages, the facades and the mutations as they are.
- Make a real thumbnail later a change inside one component.

**Non-Goals:**

- Any image generation, storage or delivery.
- A reusable grid for other kinds of item.
- Virtualization or paging: the table rendered every document too.

## Decisions

### D1. A CSS grid in a scoped stylesheet

`DocumentList.razor.css` lays the tiles out with `grid-template-columns: repeat(auto-fill, minmax(min(14rem, 100%), 1fr))`. Each tile is a `RadzenCard` inside a plain list element, so the scoped rules apply without reaching into Radzen's markup.

Alternatives: `RadzenRow`/`RadzenColumn` choose the column count from the window's width, not from what is left beside the sidebar, which can be collapsed. `RadzenDataList` brings paging and templating we do not use and still needs rules for the item widths.

This departs from `docs/ui.md` ("The document pages have no stylesheet of their own"): Radzen's utility classes cannot express a column count that follows the container. The doc is updated to name the exception.

Verified at the functional level (tiles side by side and stacked, no sideways scrolling) and by hand on the desktop.

### D2. `DocumentThumbnail` is its own component

`Components/Shared/DocumentThumbnail` takes the `DocumentDto` and today renders one decorative icon in a box of fixed aspect ratio, hidden from screen readers. A real thumbnail replaces its inside; the tile's size does not change when it does. The tile itself stays in `DocumentList`, beside the handlers its buttons call.

Alternative: an icon per content type. Not asked for, and the type is only what the client declared.

### D3. A download button and one menu, whose archive list replaces its actions

The tile has a text button "Download" and an icon button `more_vert` named by "More actions for {title}". The icon button opens one menu, `DocumentMenu`, with Rename, File into... and Delete. Choosing "File into..." does not open a second menu: the menu's entries become a "Back" entry and the archives (the inbox first, when the document is filed), in the same popup. Nothing closes, so the keyboard focus stays in the menu. "Back" returns to the actions.

Why not a second menu: Radzen restores the focus to the element that opened a context menu 100 ms after the menu closes. A second menu reuses the same popup element, so that restore moved the focus from the archive list back to the "More actions" button, and a keyboard user lost the list. Found by the functional test of filing from the keyboard.

Alternatives: a nested `RadzenMenu` gives a real fly-out, but is more markup and worse with the keyboard. A dialog for the archives would trap focus well, but changes the step agreed for the menu. `RadzenSplitButton` makes download and menu one control, and its items give no position for the step.

The menu's keyboard is the page's own, in `wwwroot/js/document-menu.js`: the first entry takes the focus once the popup is shown (after a frame), the arrow keys, Home and End move it, and Tab and Enter work as for buttons. Escape closes the menu through a key handler on the menu, since Radzen's own Escape handling does not close a popup with custom content; Radzen then gives the focus back to the button.

A menu opened from the keyboard has no pointer position, and Radzen places a popup at the position it is given, so it appeared in the window's top-left corner. Every menu now opens at its button, not at the click: `OpenDocumentMenu` asks the script (`anchorOf`) for the left and bottom edges of the button, found by its id, and opens the menu there. With Radzen 11 a click's position worked; with Radzen 13 it put a pointer-opened menu away from its button, so the button is used for both. The placement is checked for the pointer and the keyboard by functional tests.

Verified at the functional level (filing from the keyboard and the pointer, Back, Escape, placement) and, for the look, in light and dark theme screenshots.

### D4. The UI orders the documents

A pure helper in `OfficeRkyv.UI.Shared` orders by `created_at` descending, then title with `StringComparer.CurrentCultureIgnoreCase`. `DocumentList` applies it, so both pages get it and search results, which `SearchDialog` renders itself, keep the server's order.

Alternative: order in the two query handlers. It would fix the order for every client, but the title tie-break follows the user's language, which SQLite does not, and there is only one client. If paging arrives, ordering has to move to the server with it.

Verified at the unit level (order and tie-break) and the functional level (upload order, rename, filing).

### D5. The date

The tile shows `created_at` in the host's local time as a short date (`"d"`) in the current culture. No resource string is needed: the date stands alone under the file name.

Verified at the functional level in English; the German format is covered by a unit test of the formatting helper.

### D6. Test ids

`document-row` becomes `document-tile`, with `document-title`, `document-thumbnail` and `document-date` inside it; `document-file` stays. These are parts with no accessible name of their own. The page object finds a tile by its exact title and goes through the menu for rename, file and delete.

### Observability

No effect on traces, metrics or logs: nothing new is called or logged.

### Docs to update

`docs/ui.md` (styling, `Components/Shared`, ordering, test ids) and `docs/testing.md` (finding a tile). No other guideline doc.

## Risks / Trade-offs

- [Rename, file and delete take one click more] → accepted with the choice of a menu; download stays one click.
- [No way to sort by title or file any more] → newest first, and a sort control is recorded in `TODOS.md`.
- [A menu opened from the keyboard has no pointer position, so Radzen opened it in the window's corner] → it opens under its button (D3); functional tests check the placement with the pointer and the keyboard.
- [On the web host "local time" is the server's, so a document added near midnight can show the neighbouring day] → only the date is shown, and the hosts run beside their user today.
- [WebKitGTK may lay out the grid or place the menu differently] → checked by hand on the desktop.
