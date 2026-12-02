# Proposal

## Why

The search matches inside words but does not stem: `Rechnungen` does not find `Rechnung`. Real stemming is wanted, and the candidate is the package Examine, a wrapper around Lucene.NET. Adopting it would move the search index out of the SQLite transaction and onto a beta library, on assumptions nobody has checked. A short, throwaway spike checks them first, and compares Examine with stemming kept inside the current FTS5 search.

## What Changes

- **A throwaway spike** under `spikes/search/`, outside the solution file, with its own build props, so the repo's build, tests and pre-push hook are unaffected.
- **Seven questions answered with evidence**, each with a pass criterion stated in the design:
  1. Does stemming work on German and English documents?
  2. Can substring and umlaut matching sit beside it, with the current matching behaviour intact?
  3. Is a document found as soon as the write is answered, and what does that cost per write?
  4. What survives a killed process, and does a rebuild from the stored data restore the rest?
  5. Are ranking, index size and rebuild time acceptable?
  6. Do search words or document text reach logs or spans?
  7. Control: how far does stemming on FTS5 get, and at what effort compared with Examine?
- **A decision, recorded in `design.md`**: Examine, stemming on FTS5, or neither, with the facts a follow-up change needs.
- **Cleanup**: once the results are recorded, the spike code is deleted.

No product behaviour changes, so this change declares `skip_specs: true` and has no spec deltas.

## Capabilities

### New Capabilities

None. The spike changes no behaviour; its output is knowledge.

### Modified Capabilities

None. A follow-up change would modify `document-search`, and possibly `document-content-index`.

## Impact

- New, temporary: `spikes/search/`. Deleted at the end.
- NuGet packages, pinned in the spike only: `Examine` 4.0.1 (which depends on Lucene.NET `4.8.0-beta00018`) and `Fisher` 1.29.0, the version the product uses.
- Test data is synthetic. Real scans are optional, supplied by the developer, and never committed or quoted in the results.
- Out of scope: any product code, the specs, the guideline docs, fuzzy matching for OCR misreadings, highlighting and snippets, paging, and the search UI.
- Guideline docs under `docs/`: none are set or changed.
- `TODOS.md`: the "Evaluate Lucene.NET" item points here while the spike runs, and records the outcome at the end.
