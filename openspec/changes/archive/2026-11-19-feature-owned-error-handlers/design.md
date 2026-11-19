# Design

## Context

See proposal.md for why. What the design starts from:

- `UseApiErrorMapping` (in `AddOfficeRkyvApi`) registers Wolverine's FluentValidation middleware, the validation adapter, and `ErrorStatusProvider` as the last of Wolverine's `IGrpcStatusDetailsProvider`s. Wolverine's gRPC interceptor offers an exception to each provider in registration order and uses the first status that is not `null`; that covers unary and streaming calls alike, which the `api-error-mapping` spec requires.
- `ErrorStatusProvider` is one `switch`: `ValidationException` left to the adapter; an `RpcException` passed through; the client's cancellation; `DuplicateNaturalKeyException`; `InvariantViolationException`; `EventStreamUnexpectedMaxEventIdException`; `NotFoundException`; `UnauthenticatedException`; `PermissionDeniedException`; anything else logged at Error and `INTERNAL`. Every message is fixed text that depends only on the status code.
- The four exception classes we own are in `Shared/Exceptions`. `NotFoundException` is thrown by `ArchiveExistence`, `DocumentExistence`, `UserExistence`, `FileDocumentHandler` and `DocumentsServiceImpl`; `InvariantViolationException(code)` by six handlers and the download; `PermissionDeniedException` only by `UsersServiceImpl`; `UnauthenticatedException` only by `CallerAccessor`. `InvariantCodes.ArchiveOwnerMismatch` is no longer produced.
- About 25 assertions in the pipeline tests name `NotFoundException` or `InvariantViolationException`; the status-level assertions go through `GrpcFailure` and do not name an exception.
- The word "handler" already means a Wolverine message handler in this code base (`Features/*/Handlers`, static `Handle`).

## Goals / Non-Goals

**Goals:**

- A feature (later a plugin) adds a failure and its mapping with code of its own, in its own folder, and registers it with one call. No shared file is edited.
- What a mapping can express is narrow, so the guarantees of `api-error-mapping` (fixed text, no exception message, no language-dependent text) hold by construction rather than by review.
- Nothing a client sees changes.

**Non-Goals:**

- No change to `OfficeRkyv.Contracts`, the `.proto` files or the UI. The codes stay in `ErrorCodes.cs`, and the UI keeps keying its text off them.
- No assembly or package for plugins to reference, no plugin loading, and no way for a plugin to replace a core mapping. The mechanism is shaped so that these can follow.
- Validation keeps Wolverine's adapter path (`ValidationFailureAdapter`). Its `BadRequest` details are not a status code plus a reason.
- No change to what is logged, except that the one existing Error message now sits in the dispatcher's fallback.

## Decisions

### D1: A handler maps one exception type to an `ApiError`, and `ApiError` is narrow

```csharp
public interface IApiErrorHandler
{
    Type ExceptionType { get; }
    ApiError? Handle(Exception exception, ServerCallContext context);   // null: not mine
}

public abstract class ApiErrorHandler<TException> : IApiErrorHandler where TException : Exception
{
    public Type ExceptionType => typeof(TException);
    protected abstract ApiError? Handle(TException exception, ServerCallContext context);
    // IApiErrorHandler.Handle casts and calls the typed one
}

public readonly struct ApiError   // private constructor
{
    public static ApiError NotFound { get; }
    public static ApiError AlreadyExists { get; }
    public static ApiError Aborted { get; }
    public static ApiError Unauthenticated { get; }
    public static ApiError PermissionDenied { get; }
    public static ApiError Cancelled { get; }
    public static ApiError FailedPrecondition(string reason);
}
```

An `ApiError` can only be made through these members, so a handler cannot pick `INTERNAL` (that is the fallback's), cannot set a message and cannot attach details of its own. `FailedPrecondition(reason)` is the only one with a reason, matching the spec (`ErrorInfo` with `ErrorDomain.Value`). A status that a plugin needs and the set lacks is added to the core, with its fixed text, which is the intended place for that decision. Returning `null` declines; it is how the cancellation handler says "the client did not ask for this".

The generic base class gives the typed `Handle`, so a handler is usually three lines (`protected override ApiError? Handle(ArchiveDeletedException e, ServerCallContext c) => ApiError.FailedPrecondition(InvariantCodes.ArchiveDeleted);`).

Alternatives considered:

- **Return a `Google.Rpc.Status`** (what `ErrorStatusProvider` builds today). Flexible, but a handler could put `exception.Message` in it, which `docs/observability.md` forbids and nothing would enforce. Rejected for that reason.
- **One handler per feature or per category (`NotFound`, `Invariant`) that matches several exception types.** Fewer classes, but then a feature's exceptions would derive from a core base class and the core would own the category, which is what the change moves away from. With `ApiError` fixing the text, the repeated one-liners cannot drift, so the cost of one handler per type is only lines.
- **Typed exceptions carrying their own status** (`exception.ToApiError()`). The mapping would then live in the exception and bring a gRPC type into code that is meant to know nothing about gRPC ([api.md](../../../docs/api.md#handlers)).

### D2: `ErrorStatusProvider` is the dispatcher, over a catalog built from the injected handlers

`ErrorStatusProvider` keeps its place and its name. It takes `IEnumerable<IApiErrorHandler>` (through a singleton `ApiErrorCatalog`) and `ILogger`, and `BuildStatus` runs these steps, first match wins:

1. `ValidationException` returns `null`, left to Wolverine's validation provider as now.
2. `RpcException` keeps its status as it is. It is a ready-made status, which `ApiError` cannot express, and nothing in the API throws one today, so this stays in the dispatcher and not in a handler.
3. The catalog looks up the exception's exact type, then each base type up to but excluding `Exception`. At each type a handler may return `null` and the walk continues. A returned `ApiError` becomes the status: code from the error, message from one table keyed by the status code (the texts that exist today, unchanged), and for a reason an `ErrorInfo` with `ErrorDomain.Value`.
4. No handler claimed it: log at Error with the exception and the method, return `INTERNAL` with the generic text.

The catalog is a singleton that builds a dictionary from the handlers once. It refuses (throws, naming the type) two handlers for one exception type, and a handler for `Exception` itself, which would make the fallback unreachable. A small hosted service that depends on the catalog makes it be built at start, so a bad registration stops the host instead of failing on the first failed call (the same pattern as `OcrProgramsStartCheck`, but it does stop the host).

The base-type walk is what lets a handler for the JasperFx `DuplicateNaturalKeyException` also cover Fisher's subclass, as the `switch` does today.

Alternatives considered:

- **A new interceptor of our own.** Streaming calls have a different path in Wolverine's interceptor, and the spec requires the same mapping there; reusing Wolverine's provider chain keeps that for free.
- **Several `IGrpcStatusDetailsProvider`s, one per feature, each returning `null` if not theirs.** No new abstraction, but each provider repeats the status building and the message text, and the "first non-null wins" order becomes the contract between features.
- **Resolve the handler per exception from `IServiceProvider` (`IApiErrorHandler<T>`).** Needs no catalog but gives no startup check for duplicates and no injected collection.

### D3: Each feature owns its exceptions and handlers, in `Features/<Feature>/Errors/`

| Feature | Exceptions (all sealed, message is for developers and logs only) |
|---|---|
| Archives | `ArchiveNotFoundException`, `ArchiveDeletedException` |
| Documents | `DocumentNotFoundException`, `DocumentDeletedException` |
| Users | `UserNotFoundException`, `UserDeletedException`, `UserChangeDeniedException` (a caller who asked to change another user; was `PermissionDeniedException`) |

Each has a handler next to it (`ArchiveDeletedErrorHandler`) and the feature has one extension, `AddArchiveErrorHandlers(this IServiceCollection)`, that calls `AddApiErrorHandler<TException, THandler>()` for each pair. `AddOfficeRkyvApi` calls the three, and a plugin would call its own the same way. The name `ErrorHandler`, and a folder `Errors/` not `Handlers/`, keeps them apart from Wolverine's message handlers; docs say "error handler" throughout.

The owner of an exception is the feature the failure is about, so `FileDocumentHandler` (Documents) throws `ArchiveNotFoundException` and `ArchiveDeletedException` (Archives) for the target archive, and `DocumentsServiceImpl` throws `DocumentNotFoundException`. `InvariantCodes.ArchiveOwnerMismatch` has no exception and stays defined and unproduced, as the spec requires.

What belongs to no feature stays in `Shared`, as handlers on the same mechanism, registered by `UseApiErrorMapping`:

| Where | Exception | Status |
|---|---|---|
| `Shared/Auth` | `UnauthenticatedException` (moved here from `Shared/Exceptions`, with its handler) | `UNAUTHENTICATED` |
| `Shared/Errors` | `EventStreamUnexpectedMaxEventIdException` (every aggregate's stale version) | `ABORTED` |
| `Shared/Errors` | `DuplicateNaturalKeyException` (the store claims a unique value; today only users) | `ALREADY_EXISTS` |
| `Shared/Errors` | `OperationCanceledException`: `Cancelled` when the call's token is cancelled, otherwise declines | `CANCELLED` or the fallback |

`Shared/Exceptions` ceases to exist. A failure that nothing in the API owns, such as the missing blob content (`InvalidOperationException`), still reaches the fallback.

### D4: Naming a handler is the whole of a registration, and a duplicate is an error

`AddApiErrorHandler<TException, THandler>()` registers `THandler` as a singleton `IApiErrorHandler`; it is a plain add, so the same pair twice, or two handlers for one type, fail the catalog at start. There is no override mechanism: a plugin that wants to change a core mapping needs a design of its own (listed in the proposal's non-goals).

### D5: Tests

- **Unit:** the dispatcher with hand-written handlers and the existing `FakeServerCallContext` and `CapturingLogger`: exact type before base type, base type, decline then fallback, fallback logs at Error and returns the generic text, `RpcException` pass-through, validation returns `null`, the message of a handled exception never appears in the status, and the catalog's refusal of a duplicate and of a handler for `Exception`. Each real handler gets a data-driven test (exception type to code and reason). The startup check is tested by starting the hosted service with a duplicate. `ErrorStatusProviderTests` is the starting point for all of it.
- **Unit, a guard against forgetting a handler:** one test lists the exception types declared in the Api assembly and requires a registered handler for each, after composing the registrations the way `AddOfficeRkyvApi` does. A new exception without a handler would otherwise be an `INTERNAL` that only shows in production logs.
- **Pipeline:** the existing assertions through `GrpcFailure` (`NOT_FOUND`, `FAILED_PRECONDITION` with reason, `ALREADY_EXISTS`, `ABORTED`, `UNAUTHENTICATED`, `PERMISSION_DENIED`, and the streaming download and upload cases) pass unchanged and are the regression guard for "nothing a client sees changes". The Bus-level assertions that name an exception type are edited to the feature's type.

### D6: Telemetry, metrics and logs

No new source, meter or span. Handlers do not log, and expected refusals are still not logged: the single `[LoggerMessage]` method (`LogUnhandledException`, Error, with the exception and the method) stays on the dispatcher, and `UseApiErrorMapping` still raises the filter on Wolverine's interceptor to Error. A start-up failure for a bad registration is the host's exception, not a log line of ours. The exception's message still never reaches a status; the pipeline test that checks this for the invariant and not-found cases keeps passing.

### D7: Guideline docs that must be updated

- `docs/api.md`: "A feature is one folder" (the `Errors/` folder; `Shared` no longer holds the exceptions), the handler rule "A refused business rule is `InvariantViolationException` with a code; a missing resource is `NotFoundException`", "The caller" (`UnauthenticatedException`, `PermissionDeniedException` names), the Failures section (the dispatcher, the error handlers, the table by exception owner, `ApiError`), "Adding an RPC" step 6 (a new refusal is an exception, a handler and a registration, plus the code in `InvariantCodes`), and Decided in.
- `docs/architecture.md`: the sentence that failures become statuses "in one place (`ErrorStatusProvider`…)" gains where the mappings are registered.
- `docs/observability.md`: the "Writing a log message" sample quotes `ErrorStatusProvider.Unexpected`; update it to the new method, and keep the "expected refusals are not logged" paragraph accurate.
- `docs/testing.md`: none.

Departures from a guideline: `api.md` says handlers throw `InvariantViolationException` and `NotFoundException`, and this change replaces both, so the doc changes in the same change.

## Risks / Trade-offs

- [A new exception is thrown without a handler and shows up as `INTERNAL`] → the guard test in D5 fails the build; the fallback still logs it at Error with the exception.
- [A handler for a base type hides a mistake in a derived one] → the most specific type is looked up first; the dispatcher tests pin the order.
- [About 25 test assertions and a dozen throw sites change] → mechanical and caught by the compiler; the status-level pipeline tests do not change and prove behaviour is kept.
- [One class per exception type is more files] → accepted: it is the pattern that plugins will copy, and the text table keeps the one-liners from drifting.
- [The mechanism lives in `OfficeRkyv.Api`, so a plugin would reference the whole API] → acceptable until plugins exist; moving the interface and `ApiError` out is a rename of namespace and assembly, not a redesign.
- [A plugin's own reason codes are not in `InvariantCodes`, and the UI has no text for them] → `FailedPrecondition(reason)` takes any string, so the API side works; how the UI learns plugin texts is added to `TODOS.md`.
- [The startup check stops the host for a registration mistake] → intended, and it happens on every start, in tests too, so a mistake never reaches a running server.

## Migration Plan

No data, wire or configuration change; the change is deployed by building and starting. Rollback is a revert.

## Open Questions

- Whether the handler interface and `ApiError` move into their own assembly when plugins arrive. It can wait: it changes namespaces, not the approach or the tasks.
