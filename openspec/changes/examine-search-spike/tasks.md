# Tasks

No task adds or changes tests at any level of `docs/testing.md`: the evidence is the spike harness's own output (design D2). No guideline doc needs updating.

## 1. Isolated spike project (design D1, D2)

- [ ] 1.1 Create `spikes/search/` with its own `Directory.Build.props` (net10.0, no warnings-as-errors) and `Directory.Packages.props` (`Examine` 4.0.1, `Fisher` 1.29.0), and a console project with one command per question. Verify it builds inside the directory, and that `mise run build` at the repo root builds nothing from `spikes/`.
- [ ] 1.2 Add the spike records, a temporary Fisher store and the synthetic corpus (German and English titles, file names and texts, two owners, a deleted document). Verify a command prints the counts per owner and language. Ask the developer whether they want to supply non-sensitive real scans; record the answer.

## 2. Matching (questions 1 and 2, design D3)

- [ ] 2.1 Index with a German, an English and an n-gram field per source in Examine, with owner and status filters. Run the stemming pairs of D7 with both German stemmers. Verify the output shows PASS or FAIL for each pair and stemmer, and name the stemmer chosen.
- [ ] 2.2 Run the substring and umlaut cases and each matching scenario of the `document-search` spec, including another owner's and a deleted document staying out. Verify the output shows PASS or FAIL for each, and records `Rechnungen` against `Stromrechnung` with any false matches.

## 3. Keeping the index true (questions 3 and 4, design D4, D5)

- [ ] 3.1 Measure write visibility with synchronous mode and with `WaitForChanges()`, sequential and parallel, short and long text. Verify the output gives the number of misses and the added time per write for each combination.
- [ ] 3.2 Kill the writing child process at varying points, reopen, compare with the store, and rebuild. Verify the output states, per kill, whether the index opened, whether a lock was left, what was missing or stale, and whether the rebuild matched.

## 4. Quality, cost and privacy (questions 5 and 6)

- [ ] 4.1 Compare the ranking of a title match with a match in long text, and measure index size and rebuild time for 1,000 and 10,000 documents. Verify the output lists the result order and the numbers.
- [ ] 4.2 Capture every log message at `Trace` level and every span while indexing and searching a distinctive word. Verify the output states whether the word appears, and if it does, which filter removes it.

## 5. Control (question 7, design D6)

- [ ] 5.1 Add the stemmed copies and the `Unicode` index in Fisher, and run the cases of tasks 2.1 and 2.2 with the chosen stemmer. Verify the output shows the same table for the control, with its index size, and that a rename is found at once.

## 6. Record and clean up (design D7, D8)

- [ ] 6.1 Write the "Spike results" section in `design.md`: per question the result and its evidence, the data it rests on, the versions, the snippets a follow-up needs, the decision under D7 and the recommended follow-up change. Verify all seven questions are covered and the decision is stated.
- [ ] 6.2 Update the "Evaluate Lucene.NET" item in `TODOS.md` with the outcome, linking the results. Remove the item if the engine is decided against or a follow-up change takes it up, and fix the other items that refer to it. Verify no item in `TODOS.md` refers to a missing one.
- [ ] 6.3 Delete `spikes/` and any scratch data. Verify `git status` shows changes only under `openspec/` and in `TODOS.md`, and `mise run build` succeeds.
- [ ] 6.4 Run `openspec validate examine-search-spike --strict`. Verify it passes.
