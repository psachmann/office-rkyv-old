using FluentValidation;
using FluentValidation.Results;
using Google.Rpc;
using Grpc.Core;
using JasperFx.Events;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OfficeRkyv.Api.Features.Archives.Errors;
using OfficeRkyv.Api.Features.Documents.Errors;
using OfficeRkyv.Api.Features.Users.Errors;
using OfficeRkyv.Api.Shared.Auth;
using OfficeRkyv.Api.Shared.Errors;
using OfficeRkyv.Contracts;
using GrpcStatus = Grpc.Core.Status;
using RpcStatus = Google.Rpc.Status;

namespace OfficeRkyv.UnitTests.Shared.Errors;

public sealed class ErrorStatusProviderTests
{
    private readonly CapturingLogger logger = new();

    private RpcStatus? Map(Exception failure, CancellationToken cancellation = default, params IApiErrorHandler[] extra)
    {
        var services = new ServiceCollection()
            .AddCoreApiErrorHandlers()
            .AddArchiveErrorHandlers()
            .AddDocumentErrorHandlers()
            .AddUserErrorHandlers();
        var handlers = services.BuildServiceProvider().GetServices<IApiErrorHandler>();

        return new ErrorStatusProvider(new ApiErrorCatalog(handlers.Concat(extra)), logger).BuildStatus(
            failure,
            new FakeServerCallContext(cancellation)
        );
    }

    [Test]
    public async Task Validation_IsLeftToTheValidationProvider()
    {
        await Assert.That(Map(new ValidationException([new ValidationFailure("Email", "bad")]))).IsNull();
    }

    [Test]
    public async Task UserDeleted_IsFailedPrecondition_WithItsCodeAsErrorInfoReason()
    {
        var status = Map(new UserDeletedException(Guid.NewGuid()))!;

        await Assert.That(status.Code).IsEqualTo((int)Code.FailedPrecondition);

        var info = status.Details.Single().Unpack<ErrorInfo>();
        await Assert.That(info.Reason).IsEqualTo(InvariantCodes.UserDeleted);
        await Assert.That(info.Domain).IsEqualTo(ErrorDomain.Value);
        await Assert.That(status.Message).DoesNotContain(InvariantCodes.UserDeleted);
    }

    [Test]
    public async Task NotFound_IsNotFound_WithoutTheExceptionsText()
    {
        var id = Guid.NewGuid();

        var status = Map(new ArchiveNotFoundException(id))!;

        await Assert.That(status.Code).IsEqualTo((int)Code.NotFound);
        await Assert.That(status.Message).DoesNotContain(id.ToString());
    }

    [Test]
    public async Task Unauthenticated_IsUnauthenticated_WithFixedTextAndNoDetails_AndIsNotLogged()
    {
        var status = Map(new UnauthenticatedException("The caller 'abc' does not exist or was deleted."))!;

        await Assert.That(status.Code).IsEqualTo((int)Code.Unauthenticated);
        await Assert.That(status.Message).DoesNotContain("abc");
        await Assert.That(status.Details).IsEmpty();
        await Assert.That(logger.Entries).IsEmpty();
    }

    [Test]
    public async Task PermissionDenied_IsPermissionDenied_WithFixedTextAndNoDetails_AndIsNotLogged()
    {
        var id = Guid.NewGuid();

        var status = Map(new UserChangeDeniedException(id))!;

        await Assert.That(status.Code).IsEqualTo((int)Code.PermissionDenied);
        await Assert.That(status.Message).DoesNotContain(id.ToString());
        await Assert.That(status.Details).IsEmpty();
        await Assert.That(logger.Entries).IsEmpty();
    }

    [Test]
    public async Task DuplicateNaturalKey_IsAlreadyExists_AlsoForAStoreSubclass_AndIsNotLogged()
    {
        var status = Map(new StoreDuplicateKeyException())!;

        await Assert.That(status.Code).IsEqualTo((int)Code.AlreadyExists);
        await Assert.That(status.Details).IsEmpty();
        await Assert.That(logger.Entries).IsEmpty();
    }

    [Test]
    public async Task AnExistingRpcException_KeepsItsStatus()
    {
        var status = Map(new RpcException(new GrpcStatus(StatusCode.Unavailable, "backend down")))!;

        await Assert.That(status.Code).IsEqualTo((int)Code.Unavailable);
        await Assert.That(status.Message).IsEqualTo("backend down");
    }

    [Test]
    public async Task UnexpectedFailures_AreInternal_WithNoLeakedText_AndAreLogged()
    {
        var failure = new InvalidOperationException("SQLITE_BUSY at /var/data/secret.db");

        var status = Map(failure)!;

        await Assert.That(status.Code).IsEqualTo((int)Code.Internal);
        await Assert.That(status.Message).DoesNotContain("SQLITE");
        await Assert.That(status.Message).DoesNotContain("secret");
        await Assert.That(status.Details).IsEmpty();
        await Assert.That(logger.Entries.Single()).IsEqualTo((LogLevel.Error, (Exception?)failure));
    }

    [Test]
    public async Task ACancelledCall_IsCancelled_AndNotLogged()
    {
        using var source = new CancellationTokenSource();
        await source.CancelAsync();

        var status = Map(new TaskCanceledException(), source.Token)!;

        await Assert.That(status.Code).IsEqualTo((int)Code.Cancelled);
        await Assert.That(logger.Entries).IsEmpty();
    }

    [Test]
    public async Task ACancellationTheClientDidNotAskFor_IsAnUnexpectedFailure()
    {
        var status = Map(new TaskCanceledException())!;

        await Assert.That(status.Code).IsEqualTo((int)Code.Internal);
        await Assert.That(logger.Entries).Count().IsEqualTo(1);
    }

    [Test]
    public async Task AHandledFailure_NeverCarriesItsOwnText()
    {
        var failure = new TestFailureException("SQLITE_BUSY at /var/data/secret.db, document 'Steuer 2025'");

        var status = Map(failure, default, new TestFailureHandler(ApiError.NotFound))!;

        await Assert.That(status.Code).IsEqualTo((int)Code.NotFound);
        await Assert.That(status.Message).DoesNotContain("secret");
        await Assert.That(status.Message).DoesNotContain("Steuer");
        await Assert.That(status.Details).IsEmpty();
    }

    [Test]
    public async Task AHandledRefusal_CarriesItsReasonAsErrorInfo()
    {
        var status = Map(
            new TestFailureException("x"),
            default,
            new TestFailureHandler(ApiError.FailedPrecondition("test_rule"))
        )!;

        await Assert.That(status.Code).IsEqualTo((int)Code.FailedPrecondition);
        await Assert.That(status.Details.Single().Unpack<ErrorInfo>().Reason).IsEqualTo("test_rule");
    }

    [Test]
    public async Task AFailureNothingClaims_IsInternalAndLogged_EvenWithOtherHandlersRegistered()
    {
        var status = Map(new TestFailureException("x"), default, new OtherFailureHandler())!;

        await Assert.That(status.Code).IsEqualTo((int)Code.Internal);
        await Assert.That(logger.Entries).Count().IsEqualTo(1);
    }

    [Test]
    public async Task ValidationFailures_BecomeFieldViolations_WithTheCodeAsReason()
    {
        var failure = new ValidationException([
            new ValidationFailure("Email", "'Email' is not valid.") { ErrorCode = ViolationCodes.InvalidFormat },
            new ValidationFailure("DisplayName", "'Display Name' is empty.") { ErrorCode = ViolationCodes.Required },
        ]);

        var adapter = new ValidationFailureAdapter();

        await Assert.That(adapter.CanHandle(failure)).IsTrue();
        await Assert
            .That(adapter.ToFieldViolations(failure).Select(v => (v.Field, v.Reason)))
            .IsEquivalentTo([("email", ViolationCodes.InvalidFormat), ("display_name", ViolationCodes.Required)]);
    }

    [Test]
    [Arguments("Email", "email")]
    [Arguments("DisplayName", "display_name")]
    [Arguments("UserId", "user_id")]
    public async Task ToSnakeCase_MatchesTheProtoFieldNames(string property, string expected)
    {
        await Assert.That(ValidationFailureAdapter.ToSnakeCase(property)).IsEqualTo(expected);
    }

    /// <summary>Shaped like Fisher's store subclass: a derived type with its own message, reached through its base type.</summary>
    public sealed class StoreDuplicateKeyException()
        : DuplicateNaturalKeyException("store message", typeof(object), "key", "existing", "new");

    public sealed class TestFailureException(string message) : Exception(message);

    private sealed class TestFailureHandler(ApiError error) : ApiErrorHandler<TestFailureException>
    {
        protected override ApiError? Handle(TestFailureException exception, ServerCallContext context) => error;
    }

    public sealed class OtherFailureException : Exception;

    private sealed class OtherFailureHandler : ApiErrorHandler<OtherFailureException>
    {
        protected override ApiError? Handle(OtherFailureException exception, ServerCallContext context) =>
            ApiError.NotFound;
    }

    private sealed class CapturingLogger : ILogger<ErrorStatusProvider>
    {
        public List<(LogLevel Level, Exception? Exception)> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter
        ) => Entries.Add((logLevel, exception));
    }
}
