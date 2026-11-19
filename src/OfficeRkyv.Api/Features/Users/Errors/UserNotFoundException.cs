namespace OfficeRkyv.Api.Features.Users.Errors;

/// <summary>A user named by a write or required for one does not exist. Reaches clients as <c>NOT_FOUND</c>.</summary>
public sealed class UserNotFoundException(Guid userId) : Exception($"User '{userId}' does not exist.");
