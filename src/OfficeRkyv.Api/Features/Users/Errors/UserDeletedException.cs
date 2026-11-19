namespace OfficeRkyv.Api.Features.Users.Errors;

/// <summary>An operation the user's deleted state refuses, such as creating something they own. Reaches clients as <c>user_deleted</c>.</summary>
public sealed class UserDeletedException(Guid userId) : Exception($"User '{userId}' is deleted.");
