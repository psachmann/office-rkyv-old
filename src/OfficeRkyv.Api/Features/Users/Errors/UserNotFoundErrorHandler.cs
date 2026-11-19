using Grpc.Core;
using OfficeRkyv.Api.Shared.Errors;

namespace OfficeRkyv.Api.Features.Users.Errors;

internal sealed class UserNotFoundErrorHandler : ApiErrorHandler<UserNotFoundException>
{
    protected override ApiError? Handle(UserNotFoundException exception, ServerCallContext context) =>
        ApiError.NotFound;
}
