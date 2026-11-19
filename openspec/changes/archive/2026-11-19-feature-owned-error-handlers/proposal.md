# Proposal

## Why

Every failure becomes a gRPC status in one `switch` (`ErrorStatusProvider`), over exception types that live in `Shared/Exceptions` and that no feature owns: `NotFoundException` is thrown by three features, and `InvariantViolationException(code)` stands for every business rule. A feature that adds a refusal has to edit shared code, and a plugin could not add one at all. The API is meant to take plugins later, so the way an error gets its status should be a pattern a feature or a plugin follows by adding code of its own, not by editing the core.

## What Changes

- Add a small mechanism: an `IApiErrorHandler<TException>` per exception type, registered through DI by the feature (or plugin) that owns the exception, and returning a narrow `ApiError(StatusCode, Reason?)` that holds no message text.
- `ErrorStatusProvider` stays the one `IGrpcStatusDetailsProvider` for non-validation failures, but stops being a `switch`: it takes the registered handlers through its constructor, finds the handler for an exception's type (the exact type first, then its base types), and builds the `Google.Rpc.Status` itself. The fixed message of each status code, the `ErrorInfo` packing and the `INTERNAL` fallback (logged at Error) are the dispatcher's, so a handler cannot put an exception's message or a translated text on the wire.
- Two handlers registered for the same exception type fail the start of the host.
- Each feature owns its exceptions and their handlers in `Features/<Feature>/Errors/`: `ArchiveNotFoundException`, `ArchiveDeletedException`, `DocumentNotFoundException`, `DocumentDeletedException`, `UserNotFoundException`, `UserDeletedException`, and a refused change of another user. Each feature has one `Add<Feature>ErrorHandlers` extension that `AddOfficeRkyvApi` calls, which is also the call a plugin makes.
- What belongs to no feature stays in `Shared`, as handlers on the same mechanism: the missing caller (`UnauthenticatedException`, `Shared/Auth`), the stale version, the claimed unique value, and the client's cancellation.
- **BREAKING (internal only):** `InvariantViolationException`, `NotFoundException`, `PermissionDeniedException` and the `Shared/Exceptions` folder are removed; the pipeline tests that assert on them assert on the feature's exception instead. Nothing observable by a client changes: statuses, reason codes and messages stay as they are.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `api-error-mapping`: adds a requirement that failures are mapped by handlers that the owning feature registers (an unregistered failure is `INTERNAL`, a duplicate registration refuses to start, a handler cannot set the message). The existing requirements, and so every status and code a client sees, are unchanged.

## Impact

- **Code:** `src/OfficeRkyv.Api` (`Shared/Errors`, `Shared/Exceptions`, `Shared/Auth`, the `Handlers/` and service classes of Archives, Documents and Users that throw, `OfficeRkyvApiExtensions`). `OfficeRkyv.Contracts` and the UI are untouched: the codes stay in `ErrorCodes.cs`.
- **Tests:** `ErrorStatusProviderTests` is split into dispatcher tests and per-handler tests; the pipeline tests that use `Throws<NotFoundException>` and `Throws<InvariantViolationException>` name the feature exceptions.
- **Guideline docs:** `docs/api.md` (the Failures section, the handler rules, "A feature is one folder", "Adding an RPC", Decided in), `docs/architecture.md` (the one-place sentence), and `docs/observability.md` (the logging sample refers to the dispatcher's code). `docs/testing.md` is not affected.
- **Postponed:** a plugin's own reason codes need a way to reach the UI's localized text; that goes to `TODOS.md`.
