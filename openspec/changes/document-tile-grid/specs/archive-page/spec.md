# Spec Delta

## MODIFIED Requirements

### Requirement: The archive page lists one archive's documents
The UI SHALL provide the archive page at `/archives/{id}`, headed with the archive's name, listing the documents filed in that archive newest first by when each was added, not by when it was filed, and by title among those added at the same time. It SHALL show only the signed-in user's archives and documents. A signed-out visitor who opens an archive address SHALL be shown the landing page (see the `sign-in` capability).

#### Scenario: Opening an archive
- **WHEN** Alice is signed in and opens the address of her archive `Taxes 2026`
- **THEN** the page is headed `Taxes 2026` and lists the documents filed in it

#### Scenario: Filing order does not matter
- **WHEN** Alice uploads `lease.pdf` and later `invoice.pdf`, files `invoice` into an archive and then files `lease` into it
- **THEN** the archive lists `invoice` before `lease`
