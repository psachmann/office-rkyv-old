using Grpc.Core;
using OfficeRkyv.Api.Shared.Errors;

namespace OfficeRkyv.Api.Shared.Auth;

/// <summary>Reported with the same text whatever the reason, so a caller cannot tell a missing token from a gone user.</summary>
internal sealed class UnauthenticatedErrorHandler : ApiErrorHandler<UnauthenticatedException>
{
    protected override ApiError? Handle(UnauthenticatedException exception, ServerCallContext context) =>
        ApiError.Unauthenticated;
}
