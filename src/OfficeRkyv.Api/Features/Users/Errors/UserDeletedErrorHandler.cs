using Grpc.Core;
using OfficeRkyv.Api.Shared.Errors;
using OfficeRkyv.Contracts;

namespace OfficeRkyv.Api.Features.Users.Errors;

internal sealed class UserDeletedErrorHandler : ApiErrorHandler<UserDeletedException>
{
    protected override ApiError? Handle(UserDeletedException exception, ServerCallContext context) =>
        ApiError.FailedPrecondition(InvariantCodes.UserDeleted);
}
