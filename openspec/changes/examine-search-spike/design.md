# Design

## Context

See `proposal.md` for the motivation. What the spike has to work with:

- **Today's search.** Two trigram FTS5 indexes kept by Fisher, on `Document.Title` and `Document.FileName` and on `ContentText.Text`, queried by two raw SQL statements in `SearchDocumentsHandler`. Both indexes change in the transaction that writes their row. See [docs/api.md](../../../docs/api.md#search).
- **Fisher 1.29.0** offers the tokenizers `Porter` (English), `Unicode` and `Trigram`. None stems German.
- **Examine 4.0.1** targets .NET 10. It indexes asynchronously by default; `WithThreadingMode(Synchronous)` is documented as mostly for testing, and `LuceneIndex.WaitForChanges()` waits at most 5 seconds and returns normally when that runs out. `LuceneSearchQueryBase.LuceneQuery` and `NativeQuery` allow queries beyond its fluent API.
- **Not documented by Examine**, as far as the pages read show: what happens to queued or uncommitted items when the process dies, and how to rebuild an index.
- **Lucene.NET** `Analysis.Common`, a transitive dependency, has `GermanAnalyzer`, `GermanNormalizationFilter`, the Snowball German and German2 stemmers, and an n-gram tokenizer.
- **Languages.** OCR reads `deu+eng`, and no document records its language.
- **Processes.** One API process writes. The desktop app already refuses a second instance, which matters because a Lucene directory has one writer.

## Goals / Non-Goals

**Goals:**

- An answer to each of the seven questions, with the evidence for it.
- A decision, and the facts a follow-up change needs: analyzers, field layout, how the index is kept current and rebuilt.

**Non-Goals:**

- Anything reusable. The code is deleted; the findings stay.
- Fuzzy matching, highlighting, paging, UI, and any change under `src/` or `tests/`.

## Decisions

### D1. The spike lives in `spikes/search/`, isolated from the repo's build

It has its own `Directory.Build.props` and `Directory.Packages.props`, and is not added to `OfficeRkyv.slnx`, so `mise run build`, `mise run test` and the pre-push hook never see it. This is how the desktop spike was done.

*Alternative:* a test class in `tests/OfficeRkyv.UnitTests`. Rejected: it would put Examine into the root package versions before the decision is made.

### D2. A console harness that prints its evidence

One console project, with a command per question that prints each case and `PASS`, `FAIL` or the measured value. No assertions library and no test project: the output is the record. None of the levels of `docs/testing.md` applies, since no product code changes.

The harness uses its own small records for documents and texts, shaped like `Document` and `ContentText`, in a temporary Fisher store. It does not reference `OfficeRkyv.Api`.

*Alternative:* hook Examine into the real handlers. Rejected: it needs changes in `src/` and decides the write path before question 3 has answered it.

### D3. One Lucene document per document, several fields per source

For title, file name and text: a German-analyzed field, an English-analyzed field and an n-gram field. Owner id and status are stored raw and used as filters. A query asks all three kinds of field, so no language detection is needed. The n-gram field normalises umlauts before it splits, because `ä` and `ae` differ in length.

The text is copied into every document that has the content. That is acceptable for a derived index: no events and no versions move.

Question 1 tries the German stemmers (`GermanAnalyzer`'s light stemmer, Snowball German2) and picks one by the word list.

*Alternative:* one Lucene document per content, joined at query time like today. Rejected: Examine's query API has no join, and a score across title and text is one of the gains being tested.

*Alternative:* a German compound dictionary in place of n-grams. Rejected: it needs a dictionary and hyphenation file to ship, and still misses what is not in them.

### D4. Write visibility is measured both ways

Synchronous threading mode, and asynchronous with `WaitForChanges()`. For each: write, then immediately search with a fresh search, many times in a row and with parallel writers; record misses and the added time per write, for a short title and for a long text.

### D5. The crash test kills a real process

A child process writes to Fisher and then to the index, and is killed with `SIGKILL` at varying points. Afterwards record: whether the index opens, whether a lock is left (and whether `UnlockIndex` is needed), which documents are missing or stale compared with the store, and whether clearing the index and filling it from the store restores the same results.

### D6. The control stems in front of FTS5

A spike record carries a stemmed copy of title, file name and text, made with Lucene.NET's stemmer, indexed by Fisher with the `Unicode` tokenizer, next to today's trigram index. The query is stemmed the same way. It runs the word list of questions 1 and 2. Fisher keeps the index in the writing transaction, so questions 3 and 4 hold by construction and are only confirmed.

*Alternative:* an FTS5 table of our own made with raw SQL. Rejected: the product would not want one outside Fisher's schema management.

### D7. Pass criteria and the decision rule

| # | Question | Passes when |
|---|---|---|
| 1 | Stemming | Each pair finds the other: `Rechnung`/`Rechnungen`, `Vertrag`/`Verträge`, `Haus`/`Häuser`, `Kündigung`/`Kündigungen`, `invoice`/`invoices`, `payment`/`payments`. |
| 2 | Substring and umlauts | `rechnung` finds `Stromrechnung`; `Maerz` finds `März`; every matching scenario of the `document-search` spec still holds (case, every word, any order, words in different places, search syntax taken literally). |
| 3 | Found when answered | No miss in either test of D4 with at least one of the two approaches, and the time it adds per write is recorded. |
| 4 | Killed process | The index opens after every kill, without manual repair, and a rebuild from the store gives the same results as an index that was never interrupted. |
| 5 | Ranking, size, time | Recorded, not pass or fail: a word in a title against the same word once in a long text; index size and rebuild time for 1,000 and 10,000 synthetic documents. |
| 6 | Privacy | A distinctive word, indexed and searched, appears in no log message at `Trace` level and in no span, or a log filter that achieves this is recorded. |
| 7 | Control | Recorded: the results for 1 and 2, the index size, and what the product would have to add and maintain. |

Also recorded for both engines, without deciding pass or fail: whether `Rechnungen` finds `Stromrechnung` (a stem matched inside a word), and which false matches that brings.

**Decision rule:**

- **Examine** if 1 to 4 and 6 pass, and it is clearly better than the control: it passes a case the control fails and that matters to a user, or needs clearly less to maintain.
- **Stemming on FTS5** otherwise, if the control passes 1 and 2. A tie goes here, because the index stays in the transaction.
- **Neither** if both fail. The results say why.

### D8. The spike is deleted; its findings stay

The results go into a "Spike results" section of this document, with the snippets a follow-up needs, and `spikes/` is removed.

## Telemetry and logs

None in the product. Question 6 observes what Examine would emit if it were adopted.

## Guideline docs to update

None. No decision departs from a guideline doc, since nothing in the product changes.

## Risks / Trade-offs

- [Synthetic text says little about real OCR output] → The developer may supply non-sensitive scans; the results state which data each answer rests on.
- [A killed process is not a power failure] → The results say that only process death was tested.
- [A word list chosen by hand can flatter one stemmer] → It is fixed in D7 before anything runs; further words are reported separately.
- [The spike grows into the feature] → The non-goals and the deletion task; the final `git status` shows changes only under `openspec/` and in `TODOS.md`.
