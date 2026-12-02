# Spec Delta

## Purpose

Defines how the documents of the inbox and of an archive are presented to a signed-in user: the grid of tiles, what each tile shows, and how the actions on a document are reached.

## ADDED Requirements

### Requirement: Documents are shown as a grid of tiles
The inbox page and each archive page SHALL show their documents as a grid with one tile per document, and not as a table. The tiles SHALL fill rows from left to right in the order of the list, and the number of tiles in a row SHALL follow the width available to the grid. The page SHALL NOT scroll sideways because of the grid.

#### Scenario: Documents in the inbox
- **WHEN** Alice has two unfiled documents and opens `/inbox`
- **THEN** the page shows two tiles and no table

#### Scenario: A narrow window
- **WHEN** the same page is viewed in a window too narrow for two tiles side by side
- **THEN** the tiles are stacked one below the other and the page does not scroll sideways

### Requirement: A tile identifies its document
Each tile SHALL show a thumbnail area, the document's title, its file name and size, and the date the document was added, written in the format of the UI's language. The thumbnail area SHALL hold a placeholder, the same for every kind of file. A long title or file name SHALL NOT widen its tile or spill out of it, and its full text SHALL stay available to the user.

#### Scenario: What a tile shows
- **WHEN** Alice uploads `invoice.pdf` and looks at its tile in the inbox
- **THEN** the tile shows a placeholder thumbnail, the title `invoice`, the file name `invoice.pdf` with its size, and the date of the upload

#### Scenario: The date follows the language
- **WHEN** Alice uses the UI in German and looks at a tile
- **THEN** the date is written in the German format

#### Scenario: A very long title
- **WHEN** a document's title is longer than a tile can show
- **THEN** the tile is as wide as the other tiles, the shown title is cut off, and the full title is available on hover

### Requirement: A tile offers download directly and the other actions in a menu
Each tile SHALL show a download button and one button that opens a menu with the entries rename, "File into..." and delete, in that order. Choosing "File into..." SHALL show the targets that document can be filed into. The menu button SHALL have an accessible name that includes the document's title. The tile itself SHALL do nothing when clicked.

#### Scenario: Opening the menu
- **WHEN** a visitor opens the menu of the tile `invoice`
- **THEN** it offers rename, "File into..." and delete

#### Scenario: Filing through the menu
- **WHEN** a visitor opens the menu of a tile in the inbox, chooses "File into..." and then `Taxes 2026`
- **THEN** the document leaves the inbox and is listed on the page of `Taxes 2026`

#### Scenario: Telling the menu buttons apart
- **WHEN** the inbox shows the documents `invoice` and `lease`
- **THEN** each menu button's accessible name includes the title of its own document

#### Scenario: Clicking the tile
- **WHEN** a visitor clicks a tile outside its buttons
- **THEN** nothing is opened and the page does not change

### Requirement: The actions of a tile work with the keyboard
A user SHALL be able to reach a tile's download button and menu button with the keyboard, and to open the menu and choose any of its entries and any filing target without a pointer.

#### Scenario: Renaming without a pointer
- **WHEN** a visitor moves the focus to a tile's menu button, opens it with the keyboard and chooses rename with the keyboard
- **THEN** the rename dialog of that document opens

#### Scenario: Filing without a pointer
- **WHEN** a visitor opens a tile's menu with the keyboard, chooses "File into..." and then an archive with the keyboard
- **THEN** the document is filed into that archive

#### Scenario: The archives replace the actions in the same menu
- **WHEN** a visitor chooses "File into..." in a tile's menu
- **THEN** the menu lists a "Back" entry and the archives in place of the actions, the keyboard focus stays in the menu, and "Back" returns to the actions

#### Scenario: A menu opened from the keyboard appears under its button
- **WHEN** a visitor opens a tile's menu with the keyboard
- **THEN** the menu appears just below the button that opened it, and its first entry has the focus

#### Scenario: Escape closes the menu
- **WHEN** a visitor presses Escape in an open tile menu
- **THEN** the menu closes and the focus returns to the button that opened it
