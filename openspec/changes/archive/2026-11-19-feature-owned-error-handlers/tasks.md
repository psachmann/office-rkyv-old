# Tasks

The migration is incremental: the dispatcher consults the registered handlers first and keeps the old `switch` arms for the exceptions that have not moved yet, so the build and the pipeline tests stay green after every group. Group 5 removes the old arms. Read [docs/api.md](../../../docs/api.md) before touching `src/OfficeRkyv.Api`, and [docs/testing.md](../../../docs/testing.md) before touching tests.

## 1. The mechanism, and the handlers that belong to no feature

- [x] 1.1 In `Shared/Errors`, add `ApiError` (private constructor, the static members and `FailedPrecondition(reason)` from design D1), `IApiErrorHandler`, `ApiErrorHandler<TException>`, the one table of fixed messages by status code (the texts `ErrorStatusProvider` uses today, unchanged), and `AddApiErrorHandler<TException, THandler>()`. Verify with unit tests (unit level) that an `ApiError` becomes the right `Google.Rpc.Status`: code, fixed message, no details, and `ErrorInfo` with `ErrorDomain.Value` for a reason.
- [x] 1.2 Add `ApiErrorCatalog` (singleton, built from `IEnumerable<IApiErrorHandler>`) that refuses two handlers for one type and a handler for `Exception`, and a hosted service that depends on it so the host fails at start. Verify with unit tests (unit level): the duplicate and the root-type registrations throw with the type's name, and starting the hosted service with a duplicate throws.
- [x] 1.3 Rewrite `ErrorStatusProvider` as the dispatcher of design D2 (validation `null`, `RpcException` pass-through, exact type then base types with decline, fallback logged at Error through its `[LoggerMessage]` method), keeping the old arms for `InvariantViolationException`, `NotFoundException` and `PermissionDeniedException` after the handler lookup as a temporary step. Verify with unit tests (unit level) derived from `ErrorStatusProviderTests`: exact type before base type, base type, decline then fallback, fallback logs once at Error and says nothing of the exception's text, the message of a handled exception never reaches the status, and the existing cancellation, validation and `RpcException` cases still pass.
- [x] 1.4 Add the core handlers and register them from `UseApiErrorMapping`: the stale version (`EventStreamUnexpectedMaxEventIdException`, `ABORTED`), the claimed unique value (`DuplicateNaturalKeyException`, `ALREADY_EXISTS`) and the cancelled call (`OperationCanceledException`, `CANCELLED` when the call's token is cancelled, otherwise declines). Move `UnauthenticatedException` from `Shared/Exceptions` to `Shared/Auth` with its handler (`UNAUTHENTICATED`). Verify with unit tests (unit level): one case per handler, including a Fisher-subclass-shaped exception reaching the `DuplicateNaturalKeyException` handler through its base type, a cancellation the client did not ask for ending as `INTERNAL` and logged, and an unauthenticated call not logged.
- [x] 1.5 Run the pipeline tests (pipeline level, `dotnet test --project tests/OfficeRkyv.UnitTests`) and verify they all pass unchanged: the status-level assertions through `GrpcFailure` are the regression guard for this change.
- [x] 1.6 Update the guideline docs for what exists now: `docs/api.md` "Failures" (the dispatcher, error handlers, `ApiError`, registration, the owner column of the table) and "Adding an RPC" step 6; `docs/architecture.md` (where the mappings are registered, next to the sentence naming `ErrorStatusProvider`); `docs/observability.md` ("Writing a log message" sample quotes the dispatcher's real method). Verify by reading each against the code.

## 2. Archives own their errors

- [x] 2.1 Add `ArchiveNotFoundException` and `ArchiveDeletedException` with their error handlers (`NOT_FOUND`, and `FAILED_PRECONDITION` with `InvariantCodes.ArchiveDeleted`) in `Features/Archives/Errors/`, and `AddArchiveErrorHandlers`, called from `AddOfficeRkyvApi`. Verify with unit tests (unit level): each handler's code and reason.
- [x] 2.2 Throw them from `ArchiveExistence`, `RenameArchiveHandler` and the archive checks in `FileDocumentHandler`, and change the Bus-level assertions that name the old types in `ArchivePipelineTests`, `DeleteArchiveTests` and `ArchiveDeletionRaceTests` (the race test matches on the archive-deleted exception, no longer on `Code`). Verify that the Archives and Documents pipeline tests pass (pipeline level), including `NOT_FOUND` for another user's archive and `archive_deleted` on filing.

## 3. Documents own their errors

- [x] 3.1 Add `DocumentNotFoundException` and `DocumentDeletedException` with their error handlers (`NOT_FOUND`, and `FAILED_PRECONDITION` with `InvariantCodes.DocumentDeleted`) in `Features/Documents/Errors/`, and `AddDocumentErrorHandlers`, called from `AddOfficeRkyvApi`. Verify with unit tests (unit level): each handler's code and reason.
- [x] 3.2 Throw them from `DocumentExistence`, `RenameDocumentHandler`, `UnfileDocumentHandler`, the document check in `FileDocumentHandler` and the download in `DocumentsServiceImpl`, and change the assertions that name the old types in `DocumentPipelineTests`. Verify that the document pipeline tests pass (pipeline level), including the streaming cases: a download of an unknown document ends as `NOT_FOUND` with no content, and a refused upload still carries its field violations.

## 4. Users own their errors

- [x] 4.1 Add `UserNotFoundException`, `UserDeletedException` and `UserChangeDeniedException` with their error handlers (`NOT_FOUND`, `FAILED_PRECONDITION` with `InvariantCodes.UserDeleted`, `PERMISSION_DENIED`) in `Features/Users/Errors/`, and `AddUserErrorHandlers`, called from `AddOfficeRkyvApi`. Verify with unit tests (unit level): each handler's code and reason, and that the permission-denied status has no details and is not logged.
- [x] 4.2 Throw them from `UserExistence`, `UpdateUserHandler` and `UsersServiceImpl`, and change the assertions in `UserPipelineTests`. Verify that the user pipeline tests and the sign-in tests pass (pipeline level): an update of an unknown user is `PERMISSION_DENIED`, a deleted caller is `UNAUTHENTICATED`, a duplicate email is `ALREADY_EXISTS`.

## 5. Remove the old mechanism

- [x] 5.1 Delete the legacy arms from `ErrorStatusProvider`, `InvariantViolationException`, `NotFoundException`, `PermissionDeniedException` and the empty `Shared/Exceptions` folder, and the global using for it. Verify that `mise run build` succeeds with warnings as errors and that nothing refers to the removed types (search the repository).
- [x] 5.2 Add the guard test (unit level): compose the registrations as `AddOfficeRkyvApi` does and require that every `Exception` subclass declared in the Api assembly has a registered handler. Verify that it fails when a handler registration is removed temporarily, and passes with them restored.
- [x] 5.3 Update `docs/api.md` for what this group removes: "A feature is one folder" (the `Errors/` folder, and what `Shared` holds now), "The caller" (the exception names), the handler rule about `InvariantViolationException` and `NotFoundException`, and "Decided in" (this change's design D1 to D7). Verify by searching `docs/` for the removed type names and finding none. In `TODOS.md`, add the item "Reason codes of plugins reach the UI" (what: a plugin's own reason codes need localized UI text; why postponed: there is no plugin loading yet; decided in this change's design), and check that `cspell` accepts the new words (`mise run format`).

## 6. Whole-system check

- [x] 6.1 Run `mise run test` and verify both test projects pass, including the functional tests that show a refusal on a page, which prove that the UI still receives the same status codes and reasons.
- [x] 6.2 Run `mise run test Release` as the pre-push hook does, and verify it passes with warnings as errors.
- [x] 6.3 Desktop: the API runs in the desktop's process with the same composition, and no desktop behaviour changes, so no by-hand check is needed; verify with `mise run desktop` only that the app starts and the stdout has no error line from the new start check.

## Workflow follow-up

- Archive the change once the guideline docs listed in the design are confirmed updated.
