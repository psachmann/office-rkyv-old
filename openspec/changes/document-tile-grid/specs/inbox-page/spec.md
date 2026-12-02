# Spec Delta

## MODIFIED Requirements

### Requirement: The inbox page lists the signed-in user's unfiled documents
The UI SHALL provide the inbox page at `/inbox`, headed `Inbox`, listing the signed-in user's documents that are in no archive, newest first by when each was added, and by title among those added at the same time. It SHALL show only the signed-in user's documents. A user's id SHALL NOT be part of the address. A signed-out visitor who opens `/inbox` SHALL be shown the landing page (see the `sign-in` capability).

#### Scenario: Opening the inbox
- **WHEN** Alice is signed in and opens `/inbox`
- **THEN** the page is headed `Inbox` and lists Alice's unfiled documents, and her display name is shown in the sidebar

#### Scenario: Another user's documents
- **WHEN** Alice and Bob each have an unfiled document and Bob is signed in and opens `/inbox`
- **THEN** the page lists Bob's document and not Alice's

#### Scenario: The newest document comes first
- **WHEN** Alice uploads `lease.pdf` and later `invoice.pdf`
- **THEN** the inbox lists `invoice` before `lease`

#### Scenario: Renaming does not move a document
- **WHEN** Alice renames the older of two unfiled documents
- **THEN** it stays listed after the newer one

#### Scenario: Added at the same time
- **WHEN** two documents were added at the same instant
- **THEN** they are listed by title, ignoring case
