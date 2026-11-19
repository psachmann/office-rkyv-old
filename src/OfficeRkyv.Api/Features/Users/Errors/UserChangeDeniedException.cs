namespace OfficeRkyv.Api.Features.Users.Errors;

/// <summary>
/// The caller asked to change a user other than themselves. Raised whether or not that user exists, so the answer does
/// not reveal who exists. Reaches clients as <c>PERMISSION_DENIED</c>.
/// </summary>
public sealed class UserChangeDeniedException(Guid userId) : Exception($"The caller may not change user '{userId}'.");
